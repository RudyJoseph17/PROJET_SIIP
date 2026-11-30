namespace Programmation.Application.Domain;

/// <summary>
/// Statuts de la programmation et de la demande de décaissement : mêmes codes et même circuit
/// que les modules Identification projet et Banque de projets (promoteur -> UEP -> MPCE, grille).
/// </summary>
public static class StatutProgrammation
{
    public const string Brouillon = "BROUILLON";
    public const string SoumiseUep = "SOUMISE_UEP";
    public const string ComplementUep = "COMPLEMENT_UEP";
    public const string RejeteeUep = "REJETEE_UEP";
    public const string TransmiseDip = "TRANSMISE_DIP";
    public const string ComplementDip = "COMPLEMENT_DIP";
    public const string ApprouveeDip = "APPROUVEE_DIP";
    /// <summary>Version validée remplacée par une version plus récente (ajustement, rectification).</summary>
    public const string Archivee = "ARCHIVEE";

    public static string Libelle(string statut, bool decaissement = false) => statut switch
    {
        Brouillon => "Brouillon",
        SoumiseUep => "Soumise à l'UEP",
        ComplementUep => "Complément demandé (UEP)",
        RejeteeUep => "Rejetée par l'UEP",
        TransmiseDip => "Soumise au MPCE (en analyse)",
        ComplementDip => "À corriger (MPCE)",
        ApprouveeDip => decaissement ? "Décaissement validé" : "Validée",
        Archivee => "Archivée (remplacée)",
        _ => statut
    };

    public static string Couleur(string statut) => statut switch
    {
        Brouillon => "secondary",
        SoumiseUep or TransmiseDip => "primary",
        ComplementUep or ComplementDip => "warning",
        RejeteeUep => "danger",
        ApprouveeDip => "success",
        Archivee => "light",
        _ => "light"
    };

    public static bool EstEnCircuit(string statut) => statut is SoumiseUep or TransmiseDip;

    /// <summary>0 Rédaction, 1 Examen UEP, 2 Analyse MPCE, 3 Validée.</summary>
    public static int Jalon(string statut) => statut switch
    {
        Brouillon or ComplementUep => 0,
        SoumiseUep or RejeteeUep => 1,
        TransmiseDip or ComplementDip => 2,
        ApprouveeDip or Archivee => 3,
        _ => 0
    };
}

/// <summary>Actions du circuit (paramètre P_ACTION de PKG_PR_PROGRAMMATION.CHANGER_STATUT*).</summary>
public static class ActionCircuit
{
    public const string Soumettre = "SOUMETTRE";
    public const string UepApprouver = "UEP_APPROUVER";
    public const string UepComplement = "UEP_COMPLEMENT";
    public const string UepRejeter = "UEP_REJETER";

    public static string Libelle(string action) => action switch
    {
        "CREATION" => "Ouverture",
        "CREATION_AJUSTEMENT" => "Nouvelle version : ajustement au budget voté",
        "CREATION_RECTIFICATIVE" => "Nouvelle version : modification (campagne rectificative)",
        "NOUVELLE_VERSION" => "Nouvelle version demandée",
        "ARCHIVAGE" => "Archivée (remplacée par une nouvelle version validée)",
        Soumettre => "Soumission",
        UepApprouver => "Approuvée par l'UEP et transmise au MPCE",
        UepComplement => "Complément demandé par l'UEP",
        UepRejeter => "Rejetée par l'UEP",
        "DIP_APPROUVER" => "Validée par le MPCE",
        "DIP_COMPLEMENT" => "À corriger : renvoyée au promoteur par le MPCE",
        "VOTE_APPROUVE" => "Montants votés publiés",
        "DECAISSEMENT" => "Demande de décaissement ouverte",
        "DECAISSEMENT_VALIDE" => "Demande de décaissement validée",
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

/// <summary>Type de version de la programmation.</summary>
public static class TypeVersion
{
    public const string Initiale = "INITIALE";
    /// <summary>Montants votés différents des montants programmés (bouton « Ajuster »).</summary>
    public const string Ajustement = "AJUSTEMENT";
    /// <summary>Modification demandée pendant une campagne rectificative.</summary>
    public const string Rectificative = "RECTIFICATIVE";

    public static string Libelle(string? type) => type switch
    {
        Initiale => "Programmation initiale",
        Ajustement => "Ajustement au budget voté",
        Rectificative => "Modification rectificative",
        _ => type ?? ""
    };
}

public static class DomaineGrille
{
    public const string Programmation = "PROGRAMMATION";
    public const string Decaissement = "DECAISSEMENT";

    public static string Libelle(string domaine) => domaine == Decaissement ? "Demande de décaissement" : "Programmation (PO + FIOP 3e partie)";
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

/// <summary>Décision de la grille : même configuration que le module Identification projet (Validée / À corriger).</summary>
public static class DecisionGrille
{
    public const string Validee = "VALIDEE";
    public const string ACorriger = "A_CORRIGER";

    public static readonly IReadOnlyList<string> Toutes = new[] { Validee, ACorriger };

    public static string Libelle(string? decision, string domaine = DomaineGrille.Programmation) => decision switch
    {
        Validee => domaine == DomaineGrille.Decaissement ? "Validée : le décaissement est autorisé" : "Validée",
        ACorriger => "À corriger",
        _ => ""
    };

    public static string StatutResultant(string? decision) => decision switch
    {
        Validee => StatutProgrammation.ApprouveeDip,
        ACorriger => StatutProgrammation.ComplementDip,
        _ => StatutProgrammation.TransmiseDip
    };
}

public static class StatutVote
{
    public const string Brouillon = "BROUILLON";
    public const string AApprouver = "A_APPROUVER";
    /// <summary>En vigueur : visible de l'UEP et du promoteur.</summary>
    public const string Approuve = "APPROUVE";
    public const string Archive = "ARCHIVE";

    public static string Libelle(string statut) => statut switch
    {
        Brouillon => "Saisie en cours (Chef de Service DIP)",
        AApprouver => "À approuver (Directeur DIP)",
        Approuve => "En vigueur",
        Archive => "Archivé (remplacé)",
        _ => statut
    };

    public static string Couleur(string statut) => statut switch
    {
        Brouillon => "secondary",
        AApprouver => "warning",
        Approuve => "success",
        _ => "light"
    };

    public static bool EstPublie(string statut) => statut is Approuve or Archive;
}

public static class ActionVote
{
    public const string Soumettre = "SOUMETTRE";
    public const string Approuver = "APPROUVER";
    public const string Renvoyer = "RENVOYER";
}

public static class TypeCampagne
{
    public const string Initiale = "INITIALE";
    public const string Rectificative = "RECTIFICATIVE";

    public static string Libelle(string type) => type == Rectificative ? "Rectificative" : "Initiale";
}

/// <summary>Les 9 étapes de rédaction mesurées par la progression (méthode MANQUES du type objet).</summary>
public static class EtapesProgrammation
{
    public static readonly IReadOnlyList<(int Numero, string Libelle, string Onglet)> Liste = new[]
    {
        (1, "Identification et porteur", "identification"),
        (2, "Contexte et objectifs", "contexte"),
        (3, "Activités et résultats", "activites"),
        (4, "Chronogramme", "chronogramme"),
        (5, "Calendrier financier", "calendrier"),
        (6, "Voies et moyens", "moyens"),
        (7, "Sources et calendrier des ressources", "sources"),
        (8, "Gestion, suivi, risques", "gestion"),
        (9, "Écarts et pièces jointes", "pieces"),
    };
}
