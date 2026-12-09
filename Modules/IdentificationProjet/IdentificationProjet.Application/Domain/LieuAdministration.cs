namespace IdentificationProjet.Application.Domain;

/// <summary>Niveaux du référentiel géographique (TB_IP_LIEU.NIVEAU), du plus haut au plus bas.</summary>
public static class NiveauLieu
{
    public const string Departement = "DEPARTEMENT";
    public const string Arrondissement = "ARRONDISSEMENT";
    public const string Commune = "COMMUNE";
    public const string Section = "SECTION";

    public static readonly IReadOnlyList<string> Tous = new[] { Departement, Arrondissement, Commune, Section };

    public static string Libelle(string niveau) => niveau switch
    {
        Departement => "Département",
        Arrondissement => "Arrondissement",
        Commune => "Commune",
        Section => "Section communale",
        _ => niveau,
    };

    public static string LibellePluriel(string niveau) => niveau switch
    {
        Departement => "Départements",
        Arrondissement => "Arrondissements",
        Commune => "Communes",
        Section => "Sections communales",
        _ => niveau,
    };

    /// <summary>Niveau supérieur (null pour un département).</summary>
    public static string? Parent(string niveau)
    {
        var i = Array.IndexOf(Tous.ToArray(), niveau);
        return i > 0 ? Tous[i - 1] : null;
    }
}

/// <summary>Lieu vu par l'écran d'administration (V_IP_LIEU_ADMIN).</summary>
public class LieuAdmin
{
    public int IdLieu { get; set; }
    public string Niveau { get; set; } = "";
    public string Libelle { get; set; } = "";
    public int? IdParent { get; set; }
    public int Ordre { get; set; }
    public bool Actif { get; set; } = true;
    /// <summary>Nombre de lieux rattachés (niveau inférieur).</summary>
    public int NbEnfants { get; set; }
    /// <summary>Nombre de fiches d'identification localisées dans ce lieu.</summary>
    public int NbFiches { get; set; }
}

/// <summary>Modification du référentiel (V_IP_LIEU_HISTORIQUE).</summary>
public class HistoriqueLieu
{
    public long IdHistorique { get; set; }
    public int IdLieu { get; set; }
    /// <summary>CREATION | RENOMMAGE | RATTACHEMENT | ORDRE | ARCHIVAGE | REACTIVATION</summary>
    public string Action { get; set; } = "";
    public string? AncienneValeur { get; set; }
    public string? NouvelleValeur { get; set; }
    public string? ActeurId { get; set; }
    public string? ActeurNom { get; set; }
    public DateTime DateAction { get; set; }

    public string LibelleAction => Action switch
    {
        "CREATION" => "Création",
        "RENOMMAGE" => "Renommage",
        "RATTACHEMENT" => "Rattachement",
        "ORDRE" => "Ordre d'affichage",
        "ARCHIVAGE" => "Désactivation (archivage)",
        "REACTIVATION" => "Réactivation",
        _ => Action,
    };
}
