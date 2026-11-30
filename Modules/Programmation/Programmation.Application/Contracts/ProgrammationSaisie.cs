using System.Text.Json;
using System.Text.Json.Serialization;
using Programmation.Application.Domain;

namespace Programmation.Application.Contracts;

/// <summary>
/// Saisie de la programmation telle qu'envoyée par le formulaire (JSON, noms en camelCase).
/// Les champs simples deviennent des paramètres de PKG_PR_PROGRAMMATION.MAJ_PROGRAMMATION ;
/// les parties répétables sont re-sérialisées en JSON (paramètre P_COLLECTIONS).
/// Le projet (titre, tutelle, durée, coût, activités, parties prenantes) n'est pas saisi :
/// il vient du dossier inscrit à la Banque de projets.
/// </summary>
public sealed class ProgrammationSaisie
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public string? CodeExterne { get; set; }
    public string? RespNom { get; set; }
    public string? RespPrenom { get; set; }
    public string? RespTitre { get; set; }
    public string? RespTelBureau { get; set; }
    public string? RespCellulaire { get; set; }
    public string? RespCourriel { get; set; }
    public string? MotifVersion { get; set; }
    public string? Contexte { get; set; }
    public string? Progres { get; set; }
    public string? Obstacles { get; set; }
    public string? ObjectifExercice { get; set; }
    public string? Comite { get; set; }
    public string? CadresReference { get; set; }
    public string? MethodesSuivi { get; set; }
    public string? JustificationEcart { get; set; }

    public List<ActiviteSaisie> Activites { get; set; } = new();
    public List<MoyenSaisie> Moyens { get; set; } = new();
    public List<CalendrierSaisie> Calendrier { get; set; } = new();
    public List<RoleSaisie> Roles { get; set; } = new();
    public List<AgentSaisie> Agents { get; set; } = new();
    public List<RisqueSaisie> Risques { get; set; } = new();

    public static ProgrammationSaisie? Lire(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<ProgrammationSaisie>(json, Json); }
        catch (JsonException) { return null; }
    }

    public string VersJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>Parties répétables pour P_COLLECTIONS.</summary>
    public string CollectionsJson() => JsonSerializer.Serialize(new { Activites, Moyens, Calendrier, Roles, Agents, Risques }, Json);

    /// <summary>Supprime les lignes vides et normalise les textes.</summary>
    public void Nettoyer()
    {
        static string? T(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        CodeExterne = T(CodeExterne); RespNom = T(RespNom); RespPrenom = T(RespPrenom); RespTitre = T(RespTitre);
        RespTelBureau = T(RespTelBureau); RespCellulaire = T(RespCellulaire); RespCourriel = T(RespCourriel);
        MotifVersion = T(MotifVersion); Contexte = T(Contexte); Progres = T(Progres); Obstacles = T(Obstacles);
        ObjectifExercice = T(ObjectifExercice); Comite = T(Comite); CadresReference = T(CadresReference);
        MethodesSuivi = T(MethodesSuivi); JustificationEcart = T(JustificationEcart);

        foreach (var a in Activites)
        {
            a.Description = T(a.Description); a.Resultats = T(a.Resultats); a.Indicateur = T(a.Indicateur); a.Unite = T(a.Unite);
            a.Mois = a.Mois is { Length: 12 } m && m.All(c => c is '0' or '1') ? m : "000000000000";
            a.Trimestres = Enumerable.Range(0, 4).Select(i => i < a.Trimestres.Count ? a.Trimestres[i] : null).ToList();
        }
        Moyens.RemoveAll(m => m.Rubrique is null && T(m.Detail) is null && m.Quantite is null && m.CoutUnitaire is null
                              && m.Sources.Values.All(v => v is null or 0));
        foreach (var m in Moyens)
        {
            m.Detail = T(m.Detail); m.Unite = T(m.Unite);
            foreach (var k in m.Sources.Keys.Where(k => Listes.Sources.All(s => s.Code != k)).ToList()) m.Sources.Remove(k);
        }
        Calendrier.RemoveAll(c => c.Montants.All(v => v is null or 0));
        foreach (var c in Calendrier) c.Montants = Enumerable.Range(0, 4).Select(i => i < c.Montants.Count ? c.Montants[i] : null).ToList();
        foreach (var r in Roles) r.Responsabilites = T(r.Responsabilites);
        Agents.RemoveAll(a => T(a.Nom) is null && T(a.Fonction) is null);
        Risques.RemoveAll(r => T(r.Description) is null && T(r.Strategie) is null && r.Nature is null);
    }

    /// <summary>Contrôles de forme (le fond est contrôlé par la méthode MANQUES du type objet).</summary>
    public IEnumerable<string> Erreurs()
    {
        if (Activites.GroupBy(a => a.NoActivite).Any(g => g.Count() > 1)) yield return "Une activité est programmée deux fois.";
        if (Activites.Any(a => a.Quantite < 0 || a.CoutUnitaire < 0 || a.Trimestres.Any(t => t < 0)))
            yield return "Les quantités et les montants des activités ne peuvent pas être négatifs.";
        if (Moyens.Any(m => m.Quantite < 0 || m.CoutUnitaire < 0 || m.Sources.Values.Any(v => v < 0)))
            yield return "Les quantités et les montants des voies et moyens ne peuvent pas être négatifs.";
        if (Calendrier.Any(c => c.Montants.Any(v => v < 0))) yield return "Les montants du calendrier ne peuvent pas être négatifs.";
        if (Moyens.Count > 300) yield return "Trop de lignes de voies et moyens (300 au maximum).";
        if (Agents.Count > 50 || Risques.Count > 50) yield return "Trop de lignes (50 au maximum par tableau).";
    }

    public static ProgrammationSaisie Depuis(ProgrammationAnnuelle p) => new()
    {
        CodeExterne = p.CodeExterne, RespNom = p.RespNom, RespPrenom = p.RespPrenom, RespTitre = p.RespTitre,
        RespTelBureau = p.RespTelBureau, RespCellulaire = p.RespCellulaire, RespCourriel = p.RespCourriel,
        MotifVersion = p.MotifVersion, Contexte = p.Contexte, Progres = p.Progres, Obstacles = p.Obstacles,
        ObjectifExercice = p.ObjectifExercice, Comite = p.Comite, CadresReference = p.CadresReference,
        MethodesSuivi = p.MethodesSuivi, JustificationEcart = p.JustificationEcart,
        Activites = p.Activites.Select(a => new ActiviteSaisie
        {
            NoActivite = a.NoActivite, Description = a.Description, Resultats = a.Resultats, Indicateur = a.Indicateur,
            Unite = a.Unite, Quantite = a.Quantite, CoutUnitaire = a.CoutUnitaire, Mois = a.Mois ?? "000000000000",
            Trimestres = new List<decimal?> { a.T1, a.T2, a.T3, a.T4 },
        }).ToList(),
        Moyens = p.Moyens.OrderBy(m => m.Ordre).Select(m => new MoyenSaisie
        {
            Rubrique = m.Rubrique, Detail = m.Detail, NoActivite = m.NoActivite, Unite = m.Unite, Quantite = m.Quantite,
            CoutUnitaire = m.CoutUnitaire,
            Sources = Listes.Sources.Where(s => m.Source(s.Code) != 0).ToDictionary(s => s.Code, s => (decimal?)m.Source(s.Code)),
        }).ToList(),
        Calendrier = p.Calendrier.Select(c => new CalendrierSaisie
        {
            Categorie = c.Categorie, Groupe = c.Groupe, Montants = new List<decimal?> { c.T1, c.T2, c.T3, c.T4 },
        }).ToList(),
        Roles = p.Roles.Select(r => new RoleSaisie { Ordre = r.Ordre, Responsabilites = r.Responsabilites }).ToList(),
        Agents = p.Agents.OrderBy(a => a.Ordre).Select(a => new AgentSaisie { Nom = a.Nom, Fonction = a.Fonction, Type = a.TypeAgent }).ToList(),
        Risques = p.Risques.OrderBy(r => r.Ordre).Select(r => new RisqueSaisie { Description = r.Description, Nature = r.Nature, Strategie = r.Strategie }).ToList(),
    };
}

public sealed class ActiviteSaisie
{
    public int NoActivite { get; set; }
    public string? Description { get; set; }
    public string? Resultats { get; set; }
    public string? Indicateur { get; set; }
    public string? Unite { get; set; }
    public decimal? Quantite { get; set; }
    public decimal? CoutUnitaire { get; set; }
    public string Mois { get; set; } = "000000000000";
    public List<decimal?> Trimestres { get; set; } = new();
}

public sealed class MoyenSaisie
{
    public string? Rubrique { get; set; }
    public string? Detail { get; set; }
    public int? NoActivite { get; set; }
    public string? Unite { get; set; }
    public decimal? Quantite { get; set; }
    public decimal? CoutUnitaire { get; set; }
    /// <summary>Clés : TP, AFC, FP, PC, BI, MU, PR (sérialisées telles quelles).</summary>
    public Dictionary<string, decimal?> Sources { get; set; } = new();
}

public sealed class CalendrierSaisie
{
    public string Categorie { get; set; } = "RN";
    public string Groupe { get; set; } = "";
    public List<decimal?> Montants { get; set; } = new();
}

public sealed class RoleSaisie
{
    public int Ordre { get; set; }
    public string? Responsabilites { get; set; }
}

public sealed class AgentSaisie
{
    public string? Nom { get; set; }
    public string? Fonction { get; set; }
    public string? Type { get; set; }
}

public sealed class RisqueSaisie
{
    public string? Description { get; set; }
    public string? Nature { get; set; }
    public string? Strategie { get; set; }
}
