namespace BanqueProjet.Application.Domain;

/// <summary>
/// Statuts du dossier : mêmes codes et même circuit que le module Identification projet
/// (contrainte CK_BP_DOSSIER_STATUT). promoteur -> UEP -> MPCE (grille d'analyse).
/// </summary>
public static class StatutDossier
{
    public const string Brouillon = "BROUILLON";
    public const string SoumiseUep = "SOUMISE_UEP";
    public const string ComplementUep = "COMPLEMENT_UEP";
    public const string RejeteeUep = "REJETEE_UEP";
    public const string TransmiseDip = "TRANSMISE_DIP";
    public const string ComplementDip = "COMPLEMENT_DIP";
    public const string RejeteeDip = "REJETEE_DIP";
    public const string ApprouveeDip = "APPROUVEE_DIP";

    public static readonly IReadOnlyList<string> Tous = new[]
    {
        Brouillon, SoumiseUep, ComplementUep, RejeteeUep, TransmiseDip, ComplementDip, RejeteeDip, ApprouveeDip
    };

    public static string Libelle(string statut) => statut switch
    {
        Brouillon => "Brouillon",
        SoumiseUep => "Soumis à l'UEP",
        ComplementUep => "Complément demandé (UEP)",
        RejeteeUep => "Rejeté par l'UEP",
        TransmiseDip => "Soumis au MPCE (en analyse)",
        ComplementDip => "À corriger (MPCE)",
        RejeteeDip => "Rejeté par le MPCE",
        ApprouveeDip => "Inscrit à la Banque de projets",
        _ => statut
    };

    public static string Couleur(string statut) => statut switch
    {
        Brouillon => "secondary",
        SoumiseUep or TransmiseDip => "primary",
        ComplementUep or ComplementDip => "warning",
        RejeteeUep or RejeteeDip => "danger",
        ApprouveeDip => "success",
        _ => "light"
    };

    public static bool EstRejete(string statut) => statut is RejeteeUep or RejeteeDip;

    /// <summary>0 Rédaction, 1 Examen UEP, 2 Analyse MPCE, 3 Inscrit.</summary>
    public static int Jalon(string statut) => statut switch
    {
        Brouillon or ComplementUep => 0,
        SoumiseUep or RejeteeUep => 1,
        TransmiseDip or ComplementDip or RejeteeDip => 2,
        ApprouveeDip => 3,
        _ => 0
    };

    public static readonly IReadOnlyList<string> Jalons = new[]
    {
        "Rédaction (promoteur)", "Examen UEP", "Analyse MPCE (grille)", "Inscrit à la Banque de projets"
    };
}

/// <summary>Actions du circuit (paramètre P_ACTION de PKG_BP_DOSSIER.CHANGER_STATUT).</summary>
public static class ActionDossier
{
    public const string Soumettre = "SOUMETTRE";
    public const string UepApprouver = "UEP_APPROUVER";
    public const string UepComplement = "UEP_COMPLEMENT";
    public const string UepRejeter = "UEP_REJETER";

    public static string Libelle(string action) => action switch
    {
        "CREATION" => "Ouverture du dossier",
        Soumettre => "Soumission",
        UepApprouver => "Approuvé par l'UEP et transmis au MPCE",
        UepComplement => "Complément demandé par l'UEP",
        UepRejeter => "Rejeté par l'UEP",
        "DIP_APPROUVER" => "Validé par le MPCE",
        "DIP_COMPLEMENT" => "À corriger : renvoyé au promoteur par le MPCE",
        "DIP_REJETER" => "Rejeté par le MPCE",
        "INSCRIPTION" => "Projet inscrit à la Banque de projets",
        "GRILLE_GENEREE" => "Grille d'analyse générée",
        "GRILLE_" + ActionGrille.AnalysteTransmettre => "Grille transmise au Chef de Service",
        "GRILLE_" + ActionGrille.ChefValider => "Grille validée par le Chef de Service",
        "GRILLE_" + ActionGrille.ChefRenvoyer => "Grille renvoyée à l'analyste (Chef de Service)",
        "GRILLE_" + ActionGrille.DirecteurApprouver => "Grille approuvée (Vu et approuvé)",
        "GRILLE_" + ActionGrille.DirecteurRenvoyer => "Grille renvoyée à l'analyste (Directeur)",
        _ => action
    };

    /// <summary>Étapes internes du MPCE, masquées au promoteur et à l'UEP.</summary>
    public static bool EstInterneMpce(string action) => action.StartsWith("GRILLE_", StringComparison.Ordinal);

    public static bool CommentaireObligatoire(string action) => action is UepComplement or UepRejeter;
}

public static class StatutGrille
{
    public const string EnAnalyse = "EN_ANALYSE";
    public const string AuChefService = "AU_CHEF_SERVICE";
    public const string AuDirecteur = "AU_DIRECTEUR";
    public const string Approuvee = "APPROUVEE";

    public static string Libelle(string statut) => statut switch
    {
        EnAnalyse => "En analyse (analyste)",
        AuChefService => "À valider (Chef de Service)",
        AuDirecteur => "À approuver (Directeur)",
        Approuvee => "Approuvée",
        _ => statut
    };

    public static string Couleur(string statut) => statut switch
    {
        EnAnalyse => "info",
        AuChefService or AuDirecteur => "warning",
        Approuvee => "success",
        _ => "secondary"
    };
}

public static class ActionGrille
{
    public const string AnalysteTransmettre = "ANALYSTE_TRANSMETTRE";
    public const string ChefValider = "CHEF_VALIDER";
    public const string ChefRenvoyer = "CHEF_RENVOYER";
    public const string DirecteurApprouver = "DIRECTEUR_APPROUVER";
    public const string DirecteurRenvoyer = "DIRECTEUR_RENVOYER";

    public static string Libelle(string action) => action switch
    {
        AnalysteTransmettre => "Transmettre au Chef de Service",
        ChefValider => "Valider et transmettre au Directeur",
        ChefRenvoyer or DirecteurRenvoyer => "Renvoyer à l'analyste",
        DirecteurApprouver => "Approuver (Vu et approuvé)",
        _ => action
    };

    public static bool CommentaireObligatoire(string action) => action is ChefRenvoyer or DirecteurRenvoyer;
}

public static class DecisionGrille
{
    public const string Accepte = "ACCEPTE";
    public const string AReviser = "A_REVISER";
    public const string Rejete = "REJETE";

    public static readonly IReadOnlyList<string> Toutes = new[] { Accepte, AReviser, Rejete };

    public static string Libelle(string? decision) => decision switch
    {
        Accepte => "Le dossier de projet est accepté (inscription à la Banque de projets)",
        AReviser => "Le dossier de projet doit être révisé",
        Rejete => "Le dossier de projet est rejeté",
        _ => ""
    };

    public static string StatutResultant(string? decision) => decision switch
    {
        Accepte => StatutDossier.ApprouveeDip,
        AReviser => StatutDossier.ComplementDip,
        Rejete => StatutDossier.RejeteeDip,
        _ => StatutDossier.TransmiseDip
    };
}

/// <summary>Les 6 étapes de rédaction mesurées par la progression (méthode MANQUES du type objet).</summary>
public static class EtapesDossier
{
    public static readonly IReadOnlyList<(int Numero, string Libelle, string Onglet)> Liste = new[]
    {
        (1, "Partie 1 — Résumé du projet", "resume"),
        (2, "Partie 3 — Activités et chronogramme", "activites"),
        (3, "Partie 4 — Calendriers financiers", "finances"),
        (4, "Partie 5 — Gestion et suivi", "gestion"),
        (5, "Partie 6 — Aspects légaux, appels d'offres", "legal"),
        (6, "Conclusion", "conclusion"),
    };
}
