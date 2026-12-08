namespace BanqueProjet.Application.Domain;

/// <summary>
/// Listes fermées du dossier : code stocké en base -> libellé affiché.
/// Les codes sont contrôlés par PKG_BP_DOSSIER (VERIFIER_VALEUR) : ne pas en ajouter ici sans le package.
/// </summary>
public static class Listes
{
    public static readonly IReadOnlyList<KeyValuePair<string, string>> Echelons = L(
        ("NATIONAL", "National"), ("INTER_DEPARTEMENTAL", "Inter-départemental (régional)"), ("DEPARTEMENTAL", "Départemental"),
        ("ARRONDISSEMENT", "Arrondissement"), ("INTER_COMMUNAL", "Inter-communal"), ("COMMUNAL", "Communal"),
        ("SECTION_COMMUNALE", "Section communale"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> Categories = L(("RN", "Ressources nationales (RN)"), ("RE", "Ressources externes (RE)"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> SourcesRn = L(
        ("TRESOR_PUBLIC", "Trésor public"), ("AFC", "AFC"), ("FONDS_PROPRES", "Fonds propres"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> SourcesRe = L(
        ("PETROCARIBE", "PetroCaribe"), ("BILATERAL", "Bilatéral"), ("MULTILATERAL", "Multilatéral"), ("PRIVE_ONG", "Privé / ONG"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> TypesFinancement = L(
        ("PUBLIC", "Public"), ("DON", "Don"), ("PRET", "Prêt"), ("ONG_PRIVE", "ONG / Privé"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> Roles = L(
        ("TUTELLE", "Ministère de tutelle"), ("SUPERVISION", "Supervision"), ("EXECUTION", "Exécution"),
        ("BAILLEUR", "Bailleur de fonds"), ("AGENCE", "Agence"), ("AUTRE", "Partenaire / autre"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> TypesOrganisation = L(
        ("ENTITE_PUBLIQUE", "Entité publique"), ("ONG", "ONG"), ("FIRME", "Firme"), ("AUTRES", "Autres"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> Portees = L(("LOCALE", "Locale"), ("INTERNATIONALE", "Internationale"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> Periodes = L(("EXECUTION", "Exécution"), ("POST_PROJET", "Post-projet"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> NaturesMarche = L(
        ("TRAVAUX", "Travaux"), ("BIENS", "Biens"), ("SERVICES", "Services"), ("CONSULTANTS", "Consultants"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> ModesPassation = L(
        ("AO_NATIONAL", "Appel d'offres ouvert national"), ("AO_INTERNATIONAL", "Appel d'offres ouvert international"),
        ("AO_RESTREINT", "Appel d'offres restreint"), ("CONSULTATION", "Consultation de fournisseurs"), ("GRE_A_GRE", "Gré à gré"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> CategoriesAnnexe = L(
        ("ETUDE", "Étude (préfaisabilité, faisabilité, technique, environnementale…)"), ("PLAN_DEVIS", "Plans et devis"),
        ("CARTE", "Carte"), ("PHOTO", "Photo"), ("GRAPHIQUE", "Graphique"), ("ORGANIGRAMME", "Organigramme"),
        ("CONVENTION", "Convention / contrat / accord"), ("ENGAGEMENT_BAILLEUR", "Lettre d'engagement du bailleur"),
        ("REMBOURSEMENT", "Calendrier de remboursement (prêt)"), ("BIBLIOGRAPHIE", "Bibliographie"),
        ("DOCUMENT_BASE", "Document de base"), ("AUTRE", "Autre"));

    public static readonly IReadOnlyList<KeyValuePair<string, string>> NiveauxCadre = L(
        ("OG", "Objectif général"), ("OS", "Objectif spécifique"), ("EX", "Extrants"), ("IN", "Intrants"));

    /// <summary>Phases du cycle de projet (FIOP 28) ; l'exécution est calculée à partir de 4.1.</summary>
    public static readonly IReadOnlyList<KeyValuePair<string, string>> Phases = L(
        ("elaboration", "Élaboration (étude)"), ("planification", "Planification de l'exécution"),
        ("execution", "Exécution"), ("evaluation", "Évaluation d'impact"));

    public static string Libelle(IReadOnlyList<KeyValuePair<string, string>> liste, string? code) =>
        code is null ? "" : liste.FirstOrDefault(kv => kv.Key == code).Value ?? code;

    public static string Source(string? code) =>
        code is null ? "" : SourcesRn.Concat(SourcesRe).FirstOrDefault(kv => kv.Key == code).Value ?? code;

    private static IReadOnlyList<KeyValuePair<string, string>> L(params (string Code, string Libelle)[] v) =>
        v.Select(x => new KeyValuePair<string, string>(x.Code, x.Libelle)).ToList();
}

/// <summary>Élément des référentiels PSDH / budgétisation programmatique (V_BP_REFERENTIEL).</summary>
public class ElementReferentiel
{
    public int IdReferentiel { get; set; }
    public string Domaine { get; set; } = DomaineReferentiel.Psdh;
    public string Niveau { get; set; } = "";
    public string? Code { get; set; }
    public string Libelle { get; set; } = "";
    public int? IdParent { get; set; }
    public string? Ministere { get; set; }
    public int Ordre { get; set; }
    public bool Actif { get; set; } = true;
    public int NbUtilisations { get; set; }

    public string LibelleComplet => string.IsNullOrWhiteSpace(Code) ? Libelle : $"{Code} - {Libelle}";
}

public static class DomaineReferentiel
{
    public const string Psdh = "PSDH";
    public const string Budget = "BUDGET";

    public static string Libelle(string domaine) => domaine == Psdh
        ? "Plan stratégique de développement d'Haïti (PSDH)" : "Budgétisation programmatique";

    /// <summary>Niveaux d'un domaine, du plus haut au plus bas.</summary>
    public static IReadOnlyList<string> Niveaux(string domaine) => domaine == Psdh
        ? new[] { NiveauReferentiel.GrandChantier, NiveauReferentiel.Programme, NiveauReferentiel.SousProgramme }
        : new[] { NiveauReferentiel.Programme, NiveauReferentiel.SousProgramme };

    public static string? NiveauParent(string domaine, string niveau)
    {
        var n = Niveaux(domaine).ToList();
        var i = n.IndexOf(niveau);
        return i > 0 ? n[i - 1] : null;
    }
}

public static class NiveauReferentiel
{
    public const string GrandChantier = "GRAND_CHANTIER";
    public const string Programme = "PROGRAMME";
    public const string SousProgramme = "SOUS_PROGRAMME";

    public static string Libelle(string niveau) => niveau switch
    {
        GrandChantier => "Grand chantier",
        Programme => "Programme",
        SousProgramme => "Sous-programme",
        _ => niveau
    };
}

/// <summary>Nomenclature budgétaire (V_BP_RUBRIQUE) : un groupe a GROUPE = null.</summary>
public class Rubrique
{
    public string Code { get; set; } = "";
    public string Libelle { get; set; } = "";
    public string? Groupe { get; set; }
    public int Ordre { get; set; }
    public string SourceDoc { get; set; } = "FIOP";
    public bool Actif { get; set; } = true;

    public bool EstGroupe => Groupe is null;
    /// <summary>Code affiché : les postes propres au Guide DIP n'ont pas de code FIOP.</summary>
    public string CodeAffiche => SourceDoc == "DIP" ? "DIP" : Code;
}

/// <summary>Question de la grille d'analyse (V_BP_QUESTION).</summary>
public class QuestionGrille
{
    public int Numero { get; set; }
    public string? Partie { get; set; }
    public string Libelle { get; set; } = "";
    public bool Actif { get; set; } = true;
}

/// <summary>Référentiel géographique du module Identification projet (V_IP_LIEU).</summary>
public class Lieu
{
    public int IdLieu { get; set; }
    public string Niveau { get; set; } = "";
    public string Libelle { get; set; } = "";
    public int? IdParent { get; set; }
    public int Ordre { get; set; }
    /// <summary>false = archivé (Administration > Localisation) : proposé seulement s'il est déjà enregistré.</summary>
    public bool Actif { get; set; } = true;
}

/// <summary>Projet aux études de projet validées (V_BP_PROJET_ELIGIBLE) ; IdDossier null = pas encore de dossier.</summary>
public class ProjetEligible
{
    public int IdFiche { get; set; }
    public string CodeFiche { get; set; } = "";
    public string? TitreProjet { get; set; }
    public string? MinistereInstitution { get; set; }
    public string? Ministere { get; set; }
    public string PromoteurId { get; set; } = "";
    public string? PromoteurNom { get; set; }
    public DateTime? DateValidationProjet { get; set; }
    public int? IdDossier { get; set; }
}
