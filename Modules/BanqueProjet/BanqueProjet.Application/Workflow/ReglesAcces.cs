using BanqueProjet.Application.Domain;

namespace BanqueProjet.Application.Workflow;

/// <summary>Rôles Identity utilisés (les mêmes que le module Identification projet).</summary>
public static class RolesBanque
{
    public const string Uep = "UEP";
    public const string Dip = "DIP";
    public const string DipAnalyste = "DIP_ANALYSTE";
    public const string DipChefService = "DIP_CHEF_SERVICE";
    public const string DipDirecteur = "DIP_DIRECTEUR";
    public const string Admin = "Admin";
    public const string GestionnaireSysteme = "Gestionnaire systeme";

    /// <summary>Administration des référentiels et des questions de la grille.</summary>
    public const string Administrateurs = Admin + "," + GestionnaireSysteme;
}

/// <summary>Utilisateur courant, tel que vu par les règles d'accès.</summary>
public sealed record ContexteUtilisateur(
    string UserId,
    string NomAffiche,
    string? Ministere,
    string? Courriel,
    string? Telephone,
    bool EstUep,
    bool EstAnalyste,
    bool EstChefService,
    bool EstDirecteur,
    bool EstConsultantDip,
    bool EstAdmin,
    bool EstAdministrateurReferentiels)
{
    public bool EstMpce => EstAnalyste || EstChefService || EstDirecteur || EstConsultantDip || EstAdmin;
}

/// <summary>Qui peut voir / modifier / examiner un dossier. Les statuts sont revérifiés par PKG_BP_DOSSIER.</summary>
public static class ReglesDossier
{
    public static bool EstPromoteur(DossierProjet d, ContexteUtilisateur u) => d.PromoteurId == u.UserId;

    /// <summary>L'UEP examine les dossiers de son ministère.</summary>
    public static bool EstUepCompetente(DossierProjet d, ContexteUtilisateur u) =>
        u.EstAdmin || (u.EstUep && MemeMinistere(d.Ministere, u.Ministere));

    /// <summary>
    /// Un projet inscrit à la Banque est consultable par tout utilisateur connecté ;
    /// sinon : le promoteur, le MPCE et l'UEP compétente (hors brouillon).
    /// </summary>
    public static bool PeutConsulter(DossierProjet d, ContexteUtilisateur u) =>
        d.Statut == StatutDossier.ApprouveeDip || EstPromoteur(d, u) || u.EstMpce
        || (EstUepCompetente(d, u) && d.Statut != StatutDossier.Brouillon);

    public static bool PeutModifier(DossierProjet d, ContexteUtilisateur u) => EstPromoteur(d, u) && d.EstModifiable;

    public static bool PeutSupprimer(DossierProjet d, ContexteUtilisateur u) =>
        EstPromoteur(d, u) && d.Statut == StatutDossier.Brouillon;

    public static bool PeutSoumettre(DossierProjet d, ContexteUtilisateur u) => PeutModifier(d, u) && d.Progression >= 100;

    public static IReadOnlyList<string> ActionsExamen(DossierProjet d, ContexteUtilisateur u) =>
        d.Statut == StatutDossier.SoumiseUep && EstUepCompetente(d, u)
            ? new[] { ActionDossier.UepApprouver, ActionDossier.UepComplement, ActionDossier.UepRejeter }
            : Array.Empty<string>();

    public static bool PeutExecuter(DossierProjet d, ContexteUtilisateur u, string action) =>
        action == ActionDossier.Soumettre ? PeutSoumettre(d, u) : ActionsExamen(d, u).Contains(action);

    /// <summary>Le promoteur et l'UEP ne voient pas les échanges internes du MPCE.</summary>
    public static bool VoitEtapesInternesMpce(ContexteUtilisateur u) => u.EstMpce;

    /// <summary>Ouverture d'un dossier : seul le promoteur du projet validé.</summary>
    public static bool PeutOuvrir(ProjetEligible p, ContexteUtilisateur u) => p.IdDossier is null && p.PromoteurId == u.UserId;

    public static bool MemeMinistere(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b)
        && string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}

/// <summary>Circuit de la grille : Analyste -> Chef de Service -> Directeur, avec séparation des tâches.</summary>
public static class ReglesGrille
{
    /// <summary>MPCE : toutes les grilles ; promoteur : les grilles approuvées de son dossier.</summary>
    public static bool PeutConsulter(GrilleDossier g, DossierProjet d, ContexteUtilisateur u) =>
        u.EstMpce || (ReglesDossier.EstPromoteur(d, u) && g.Statut == StatutGrille.Approuvee);

    public static bool PeutSaisir(GrilleDossier g, ContexteUtilisateur u) =>
        g.Statut == StatutGrille.EnAnalyse && (u.EstAnalyste || u.EstAdmin);

    /// <summary>On ne valide pas une grille qu'on a soi-même rédigée ou validée (sauf Admin).</summary>
    public static IReadOnlyList<string> Actions(GrilleDossier g, ContexteUtilisateur u)
    {
        switch (g.Statut)
        {
            case StatutGrille.EnAnalyse when u.EstAnalyste || u.EstAdmin:
                return new[] { ActionGrille.AnalysteTransmettre };
            case StatutGrille.AuChefService when u.EstAdmin || (u.EstChefService && g.AnalysteId != u.UserId):
                return new[] { ActionGrille.ChefValider, ActionGrille.ChefRenvoyer };
            case StatutGrille.AuDirecteur when u.EstAdmin
                || (u.EstDirecteur && g.AnalysteId != u.UserId && g.ChefId != u.UserId):
                return new[] { ActionGrille.DirecteurApprouver, ActionGrille.DirecteurRenvoyer };
            default:
                return Array.Empty<string>();
        }
    }
}
