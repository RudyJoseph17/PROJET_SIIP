using SuiviEvaluation.Application.Domain;

namespace SuiviEvaluation.Application.Workflow;

/// <summary>Rôles Identity du module. Les trois rôles DSEIP sont créés par l'IdentitySeeder du Starter.</summary>
public static class RolesSuivi
{
    public const string Uep = "UEP";
    public const string Dip = "DIP";
    public const string DseipAnalyste = "DSEIP_ANALYSTE";
    public const string SespipChefService = "SESPIP_CHEF_SERVICE";
    public const string DseipDirecteur = "DSEIP_DIRECTEUR";
    public const string Admin = "Admin";

    public static readonly string[] Dseip = { DseipAnalyste, SespipChefService, DseipDirecteur };
}

/// <summary>Utilisateur courant, tel que vu par les règles d'accès.</summary>
public sealed record ContexteUtilisateur(
    string UserId,
    string NomAffiche,
    string? Ministere,
    bool EstUep,
    bool EstAnalyste,
    bool EstChefService,
    bool EstDirecteur,
    bool EstConsultantDip,
    bool EstAdmin)
{
    /// <summary>DSEIP (et DIP en consultation) : voit tous les projets, rapports et grilles.</summary>
    public bool EstMpce => EstAnalyste || EstChefService || EstDirecteur || EstConsultantDip || EstAdmin;
    public bool EstDseip => EstAnalyste || EstChefService || EstDirecteur || EstAdmin;
}

/// <summary>
/// Règles d'accès (les statuts et les contrôles sont revérifiés par PKG_SE_SUIVI).
/// Le promoteur est le responsable du dossier Banque de projets (« analyste » du projet ou du ministère).
/// </summary>
public static class ReglesSuivi
{
    public static bool EstPromoteur(ProjetSuivi p, ContexteUtilisateur u) => p.PromoteurId == u.UserId;

    /// <summary>L'UEP examine les saisies et les rapports de son ministère.</summary>
    public static bool EstUepCompetente(string? ministere, ContexteUtilisateur u) =>
        u.EstAdmin || (u.EstUep && MemeMinistere(ministere, u.Ministere));

    public static bool PeutConsulter(ProjetSuivi p, ContexteUtilisateur u) =>
        EstPromoteur(p, u) || u.EstMpce || EstUepCompetente(p.Ministere, u);

    // ------------------------------------------------------------ Date de démarrage effective
    /// <summary>Saisie par le promoteur tant qu'elle n'est pas soumise ou validée ; une date validée n'est modifiable que par l'Admin.</summary>
    public static bool PeutSaisirDemarrage(ProjetSuivi p, ContexteUtilisateur u) =>
        p.StatutDemarrage == StatutSuivi.Valide ? u.EstAdmin
        : p.StatutDemarrage == StatutSuivi.SoumisUep ? u.EstAdmin
        : EstPromoteur(p, u) || u.EstAdmin;

    public static bool PeutExaminerDemarrage(ProjetSuivi p, ContexteUtilisateur u) =>
        p.StatutDemarrage == StatutSuivi.SoumisUep && EstUepCompetente(p.Ministere, u);

    // ------------------------------------------------------------ Autorisations et dépenses
    public static bool PeutSaisirOperations(ProjetSuivi p, ContexteUtilisateur u) => EstPromoteur(p, u);

    public static bool PeutModifier(string promoteurId, bool estModifiable, ContexteUtilisateur u) =>
        promoteurId == u.UserId && estModifiable;

    public static bool PeutExaminer(string statut, string? ministere, ContexteUtilisateur u) =>
        statut == StatutSuivi.SoumisUep && EstUepCompetente(ministere, u);

    // ------------------------------------------------------------ Rapports
    public static bool PeutCreerRapport(ProjetSuivi p, ContexteUtilisateur u) => EstPromoteur(p, u) && p.DemarrageValide;

    public static bool PeutConsulter(Rapport r, ContexteUtilisateur u) =>
        r.PromoteurId == u.UserId || u.EstMpce
        || (EstUepCompetente(r.Ministere, u) && r.Statut != StatutSuivi.Brouillon);

    public static bool PeutModifier(Rapport r, ContexteUtilisateur u) => r.PromoteurId == u.UserId && r.EstModifiable;

    public static bool PeutSupprimer(Rapport r, ContexteUtilisateur u) => r.PromoteurId == u.UserId && r.Statut == StatutSuivi.Brouillon;

    public static bool PeutSoumettre(Rapport r, ContexteUtilisateur u) => PeutModifier(r, u) && r.APourcentPlein;

    /// <summary>L'UEP approuve (transmission à la DSEIP) ou demande un complément ; il n'y a pas de rejet.</summary>
    public static IReadOnlyList<string> ActionsExamen(Rapport r, ContexteUtilisateur u) =>
        r.Statut == StatutSuivi.SoumisUep && EstUepCompetente(r.Ministere, u)
            ? new[] { ActionSuivi.UepApprouver, ActionSuivi.UepComplement }
            : Array.Empty<string>();

    public static bool PeutExecuter(Rapport r, ContexteUtilisateur u, string action) =>
        action == ActionSuivi.Soumettre ? PeutSoumettre(r, u) : ActionsExamen(r, u).Contains(action);

    /// <summary>Le promoteur et l'UEP ne voient pas les échanges internes de la DSEIP.</summary>
    public static bool VoitEtapesInternes(ContexteUtilisateur u) => u.EstMpce;

    /// <summary>Chèques non retrouvés : saisis par l'Analyste DSEIP.</summary>
    public static bool PeutSaisirCheques(ContexteUtilisateur u) => u.EstAnalyste || u.EstAdmin;

    public static bool MemeMinistere(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b)
        && string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}

/// <summary>Grille DSEIP : Analyste DSEIP -> Chef de Service SESPIP -> Directeur DSEIP, avec séparation des tâches.</summary>
public static class ReglesGrille
{
    /// <summary>DSEIP : toutes les grilles ; promoteur et UEP compétente : les grilles approuvées.</summary>
    public static bool PeutConsulter(GrilleSuivi g, Rapport r, ContexteUtilisateur u) =>
        u.EstMpce || (g.Statut == StatutGrille.Approuvee && (r.PromoteurId == u.UserId || ReglesSuivi.EstUepCompetente(r.Ministere, u)));

    public static bool PeutSaisir(GrilleSuivi g, ContexteUtilisateur u) =>
        g.Statut == StatutGrille.EnAnalyse && (u.EstAnalyste || u.EstAdmin);

    /// <summary>On ne valide pas une grille qu'on a soi-même rédigée ou vue (sauf Admin).</summary>
    public static IReadOnlyList<string> Actions(GrilleSuivi g, ContexteUtilisateur u) => g.Statut switch
    {
        StatutGrille.EnAnalyse when u.EstAnalyste || u.EstAdmin => new[] { ActionGrille.AnalysteTransmettre },
        StatutGrille.AuChefService when u.EstAdmin || (u.EstChefService && g.AnalysteId != u.UserId)
            => new[] { ActionGrille.ChefValider, ActionGrille.ChefRenvoyer },
        StatutGrille.AuDirecteur when u.EstAdmin || (u.EstDirecteur && g.AnalysteId != u.UserId && g.ChefId != u.UserId)
            => new[] { ActionGrille.DirecteurApprouver, ActionGrille.DirecteurRenvoyer },
        _ => Array.Empty<string>()
    };
}
