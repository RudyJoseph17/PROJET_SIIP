using Programmation.Application.Domain;

namespace Programmation.Application.Workflow;

/// <summary>Rôles Identity utilisés (les mêmes que les modules Identification projet et Banque de projets).</summary>
public static class RolesProgrammation
{
    public const string Uep = "UEP";
    public const string Dip = "DIP";
    public const string DipAnalyste = "DIP_ANALYSTE";
    public const string DipChefService = "DIP_CHEF_SERVICE";
    public const string DipDirecteur = "DIP_DIRECTEUR";
    public const string Admin = "Admin";
    public const string GestionnaireSysteme = "Gestionnaire systeme";
}

/// <summary>Utilisateur courant, tel que vu par les règles d'accès.</summary>
public sealed record ContexteUtilisateur(
    string UserId,
    string NomAffiche,
    string? Nom,
    string? Prenom,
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

/// <summary>Qui peut voir / modifier / examiner une programmation. Les statuts sont revérifiés par PKG_PR_PROGRAMMATION.</summary>
public static class ReglesProgrammation
{
    public static bool EstPromoteur(ProgrammationAnnuelle p, ContexteUtilisateur u) => p.PromoteurId == u.UserId;

    /// <summary>L'UEP examine les programmations de son ministère.</summary>
    public static bool EstUepCompetente(string? ministere, ContexteUtilisateur u) =>
        u.EstAdmin || (u.EstUep && MemeMinistere(ministere, u.Ministere));

    /// <summary>Le promoteur, le MPCE et l'UEP compétente (hors brouillon).</summary>
    public static bool PeutConsulter(ProgrammationAnnuelle p, ContexteUtilisateur u) =>
        EstPromoteur(p, u) || u.EstMpce
        || (EstUepCompetente(p.Ministere, u) && p.Statut != StatutProgrammation.Brouillon);

    public static bool PeutModifier(ProgrammationAnnuelle p, ContexteUtilisateur u) => EstPromoteur(p, u) && p.EstModifiable;

    public static bool PeutSupprimer(ProgrammationAnnuelle p, ContexteUtilisateur u) =>
        EstPromoteur(p, u) && p.Statut == StatutProgrammation.Brouillon;

    /// <summary>100 % et aucun contrôle bloquant ; la date limite de la campagne est vérifiée par la base.</summary>
    public static bool PeutSoumettre(ProgrammationAnnuelle p, ContexteUtilisateur u) => PeutModifier(p, u) && p.APourcentPlein;

    public static IReadOnlyList<string> ActionsExamen(ProgrammationAnnuelle p, ContexteUtilisateur u) =>
        p.Statut == StatutProgrammation.SoumiseUep && EstUepCompetente(p.Ministere, u)
            ? new[] { ActionCircuit.UepApprouver, ActionCircuit.UepComplement, ActionCircuit.UepRejeter }
            : Array.Empty<string>();

    public static bool PeutExecuter(ProgrammationAnnuelle p, ContexteUtilisateur u, string action) =>
        action == ActionCircuit.Soumettre ? PeutSoumettre(p, u) : ActionsExamen(p, u).Contains(action);

    /// <summary>Le promoteur et l'UEP ne voient pas les échanges internes du MPCE.</summary>
    public static bool VoitEtapesInternesMpce(ContexteUtilisateur u) => u.EstMpce;

    /// <summary>Condition commune aux nouvelles versions : version validée en vigueur, aucune autre version en cours,
    /// pas de demande de décaissement en cours d'examen.</summary>
    private static bool PeutCreerVersion(ProgrammationAnnuelle p, ContexteUtilisateur u) =>
        EstPromoteur(p, u) && p.Statut == StatutProgrammation.ApprouveeDip && p.NbVersionsEnCours == 0 && !p.DecaissementEnCircuit;

    /// <summary>Bouton « Ajuster » : montants votés en vigueur différents des montants programmés.</summary>
    public static bool PeutAjuster(ProgrammationAnnuelle p, ContexteUtilisateur u) => PeutCreerVersion(p, u) && p.DoitEtreAjustee;

    /// <summary>« Demander une modification » : pendant une campagne rectificative ouverte.</summary>
    public static bool PeutDemanderModification(ProgrammationAnnuelle p, ContexteUtilisateur u, bool campagneRectificativeOuverte) =>
        PeutCreerVersion(p, u) && campagneRectificativeOuverte;

    /// <summary>Contrôle bloquant : montants votés = montants programmés (programmation validée).</summary>
    public static bool PeutDemanderDecaissement(ProgrammationAnnuelle p, ContexteUtilisateur u) =>
        EstPromoteur(p, u) && p.Conforme && p.IdDecaissement is null && p.NbVersionsEnCours == 0;

    public static bool MemeMinistere(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b)
        && string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}

/// <summary>Demande de décaissement : même circuit que la programmation.</summary>
public static class ReglesDecaissement
{
    public static bool EstPromoteur(Decaissement d, ContexteUtilisateur u) => d.PromoteurId == u.UserId;

    public static bool PeutConsulter(Decaissement d, ContexteUtilisateur u) =>
        EstPromoteur(d, u) || u.EstMpce
        || (ReglesProgrammation.EstUepCompetente(d.Ministere, u) && d.Statut != StatutProgrammation.Brouillon);

    public static bool PeutModifier(Decaissement d, ContexteUtilisateur u) => EstPromoteur(d, u) && d.EstModifiable;

    public static bool PeutSupprimer(Decaissement d, ContexteUtilisateur u) => EstPromoteur(d, u) && d.Statut == StatutProgrammation.Brouillon;

    public static bool PeutSoumettre(Decaissement d, ContexteUtilisateur u) => PeutModifier(d, u) && d.ListeManques.Count == 0;

    public static IReadOnlyList<string> ActionsExamen(Decaissement d, ContexteUtilisateur u) =>
        d.Statut == StatutProgrammation.SoumiseUep && ReglesProgrammation.EstUepCompetente(d.Ministere, u)
            ? new[] { ActionCircuit.UepApprouver, ActionCircuit.UepComplement, ActionCircuit.UepRejeter }
            : Array.Empty<string>();

    public static bool PeutExecuter(Decaissement d, ContexteUtilisateur u, string action) =>
        action == ActionCircuit.Soumettre ? PeutSoumettre(d, u) : ActionsExamen(d, u).Contains(action);
}

/// <summary>Circuit de la grille : Analyste -> Chef de Service -> Directeur, avec séparation des tâches.</summary>
public static class ReglesGrille
{
    /// <summary>MPCE : toutes les grilles ; promoteur : les grilles approuvées de sa programmation / demande.</summary>
    public static bool PeutConsulter(GrilleAnalyse g, ContexteUtilisateur u) =>
        u.EstMpce || (g.PromoteurId == u.UserId && g.Statut == StatutGrille.Approuvee);

    public static bool PeutSaisir(GrilleAnalyse g, ContexteUtilisateur u) =>
        g.Statut == StatutGrille.EnAnalyse && (u.EstAnalyste || u.EstAdmin);

    /// <summary>On ne valide pas une grille qu'on a soi-même rédigée ou validée (sauf Admin).</summary>
    public static IReadOnlyList<string> Actions(GrilleAnalyse g, ContexteUtilisateur u)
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

/// <summary>Montants votés : saisie par le Chef de Service DIP, approbation par le Directeur DIP.</summary>
public static class ReglesVote
{
    public static bool PeutSaisir(ContexteUtilisateur u) => u.EstChefService || u.EstAdmin;

    public static bool PeutModifier(VoteBudget v, ContexteUtilisateur u) => PeutSaisir(u) && v.Statut == StatutVote.Brouillon;

    /// <summary>Le Directeur n'approuve pas une saisie qu'il a lui-même faite (sauf Admin).</summary>
    public static bool PeutApprouver(VoteBudget v, ContexteUtilisateur u) =>
        v.Statut == StatutVote.AApprouver && (u.EstAdmin || (u.EstDirecteur && v.SaisiParId != u.UserId));

    /// <summary>Le MPCE voit tous les votes ; l'UEP et le promoteur, les votes publiés (en vigueur ou archivés).</summary>
    public static bool PeutConsulter(VoteBudget v, ContexteUtilisateur u) => u.EstMpce || StatutVote.EstPublie(v.Statut);
}

/// <summary>Campagnes de programmation : ouvertes, prolongées et closes par le Directeur de la DIP.</summary>
public static class ReglesCampagne
{
    public static bool PeutGerer(ContexteUtilisateur u) => u.EstDirecteur || u.EstAdmin;
}
