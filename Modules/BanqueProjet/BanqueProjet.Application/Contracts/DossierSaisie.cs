using System.Text.Json;
using System.Text.Json.Serialization;
using BanqueProjet.Application.Domain;

namespace BanqueProjet.Application.Contracts;

/// <summary>
/// Saisie du dossier telle qu'envoyée par le formulaire (JSON, noms en camelCase).
/// Les champs simples deviennent des paramètres de PKG_BP_DOSSIER.MAJ_DOSSIER ;
/// les parties répétables sont re-sérialisées en JSON (paramètre P_COLLECTIONS).
/// Le titre, le ministère et les études ne sont pas saisis : ils viennent du module Identification projet.
/// </summary>
public sealed class DossierSaisie
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public int? IdGrandChantier { get; set; }
    public int? IdProgrammePsdh { get; set; }
    public int? IdSousProgrammePsdh { get; set; }
    public string? CiblePrioritaire { get; set; }
    public int? IdProgrammeBudg { get; set; }
    public int? IdSousProgrammeBudg { get; set; }
    public string? Historique { get; set; }
    public string? Justification { get; set; }
    public string? ObjectifGeneral { get; set; }
    public string? PopulationDescription { get; set; }
    public string? GroupesVulnerables { get; set; }
    public string? Echelon { get; set; }
    public string? TypeLocalisation { get; set; }
    public string? Gps { get; set; }
    public int? DureeMois { get; set; }
    public string? BiensServicesLocaux { get; set; }
    public string? BeneficesIndirects { get; set; }
    public string? Genre { get; set; }
    public bool AucunRecurrent { get; set; }
    public string? StructureExecution { get; set; }
    public string? StructurePostProjet { get; set; }
    public string? AccordsPrealables { get; set; }
    public string? LoisDecrets { get; set; }
    public string? AspectsJuridiques { get; set; }
    public bool AucunMarche { get; set; }
    public string? ConclusionRappel { get; set; }
    public string? ConclusionMotifs { get; set; }

    public List<ObjectifSaisie> Objectifs { get; set; } = new();
    public List<EffetSaisie> Effets { get; set; } = new();
    public List<ExtrantSaisie> Extrants { get; set; } = new();
    public PopulationSaisie Population { get; set; } = new();
    public List<SiteSaisie> Sites { get; set; } = new();
    public List<EmploiSaisie> Emplois { get; set; } = new();
    public List<ActiviteSaisie> Activites { get; set; } = new();
    public List<MontantsGroupeSaisie> Recurrents { get; set; } = new();
    public List<PhaseSaisie> Phases { get; set; } = new();
    public List<SourceSaisie> Sources { get; set; } = new();
    public List<PartieSaisie> Parties { get; set; } = new();
    public List<CadreSaisie> Cadre { get; set; } = new();
    public List<MarcheSaisie> Marches { get; set; } = new();

    // ------------------------------------------------------------------ Conversion

    public static DossierSaisie? Lire(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<DossierSaisie>(json, Json); }
        catch (JsonException) { return null; }
    }

    public string VersJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>JSON des parties répétables pour PKG_BP_DOSSIER (P_COLLECTIONS).</summary>
    public string CollectionsJson() => JsonSerializer.Serialize(new
    {
        objectifs = Objectifs, effets = Effets, extrants = Extrants, population = Population, sites = Sites,
        emplois = Emplois, activites = Activites, recurrents = Recurrents, phases = Phases, sources = Sources,
        parties = Parties, cadre = Cadre, marches = Marches,
    }, Json);

    /// <summary>État initial du formulaire à partir du dossier enregistré.</summary>
    public static DossierSaisie Depuis(DossierProjet d)
    {
        static decimal?[] M(LigneMontants l) => l.Annees;
        var s = new DossierSaisie
        {
            IdGrandChantier = d.IdGrandChantier, IdProgrammePsdh = d.IdProgrammePsdh, IdSousProgrammePsdh = d.IdSousProgrammePsdh,
            CiblePrioritaire = d.CiblePrioritaire, IdProgrammeBudg = d.IdProgrammeBudg, IdSousProgrammeBudg = d.IdSousProgrammeBudg,
            Historique = d.Historique, Justification = d.Justification, ObjectifGeneral = d.ObjectifGeneral,
            PopulationDescription = d.PopulationDescription, GroupesVulnerables = d.GroupesVulnerables,
            Echelon = d.Echelon, TypeLocalisation = d.TypeLocalisation ?? "GEO", Gps = d.Gps, DureeMois = d.DureeMois,
            BiensServicesLocaux = d.BiensServicesLocaux, BeneficesIndirects = d.BeneficesIndirects, Genre = d.Genre,
            AucunRecurrent = d.AucunRecurrent, StructureExecution = d.StructureExecution, StructurePostProjet = d.StructurePostProjet,
            AccordsPrealables = d.AccordsPrealables, LoisDecrets = d.LoisDecrets, AspectsJuridiques = d.AspectsJuridiques,
            AucunMarche = d.AucunMarche, ConclusionRappel = d.ConclusionRappel, ConclusionMotifs = d.ConclusionMotifs,
            Objectifs = d.Objectifs.OrderBy(o => o.Ordre).Select(o => new ObjectifSaisie { Texte = o.Texte }).ToList(),
            Effets = d.Effets.OrderBy(e => e.Ordre).Select(e => new EffetSaisie { Effet = e.Effet, Indicateur = e.Indicateur }).ToList(),
            Extrants = d.Extrants.OrderBy(e => e.Ordre).Select(e => new ExtrantSaisie { Extrant = e.Libelle, Indicateur = e.Indicateur, Unite = e.Unite, Cible = e.Cible }).ToList(),
            Population = new PopulationSaisie
            {
                GarconsDirects = d.GarconsDirects, GarconsIndirects = d.GarconsIndirects, FillesDirects = d.FillesDirects,
                FillesIndirects = d.FillesIndirects, HommesDirects = d.HommesDirects, HommesIndirects = d.HommesIndirects,
                FemmesDirects = d.FemmesDirects, FemmesIndirects = d.FemmesIndirects,
            },
            Sites = d.Sites.OrderBy(x => x.Ordre).Select(x => new SiteSaisie
            {
                IdDepartement = x.IdDepartement, IdArrondissement = x.IdArrondissement, IdCommune = x.IdCommune,
                IdSection = x.IdSection, Localite = x.Localite,
            }).ToList(),
            Emplois = d.Emplois.OrderBy(e => e.Ordre).Select(e => new EmploiSaisie
            {
                TypeEmploi = e.TypeEmploi, Description = e.Description, Periode = e.Periode, Hommes = e.Hommes, Femmes = e.Femmes, Localisation = e.Localisation,
            }).ToList(),
            Activites = d.Activites.OrderBy(a => a.Ordre).Select(a => new ActiviteSaisie
            {
                Titre = a.Titre, Description = a.Description, Resultats = a.Resultats, Unite = a.Unite,
                Quantite = a.Quantite, CoutUnitaire = a.CoutUnitaire, Annees = a.ListeAnnees.ToList(),
                Couts = d.Couts.Where(c => c.NoActivite == a.Ordre).OrderBy(c => c.Ordre)
                               .Select(c => new CoutSaisie { Rubrique = c.Rubrique, Montants = M(c) }).ToList(),
            }).ToList(),
            Recurrents = d.Recurrents.Select(r => new MontantsGroupeSaisie { Groupe = r.Groupe, Montants = M(r) }).ToList(),
            Phases = d.Phases.Select(p => new PhaseSaisie { Groupe = p.Groupe, Elaboration = p.Elaboration, Planification = p.Planification, Evaluation = p.Evaluation }).ToList(),
            Sources = d.Sources.OrderBy(x => x.Ordre).Select(x => new SourceSaisie
            {
                Categorie = x.Categorie, Source = x.SourceFin, Bailleur = x.Bailleur, TypeFinancement = x.TypeFinancement, Montants = M(x),
            }).ToList(),
            Parties = d.Parties.OrderBy(p => p.Ordre).Select(p => new PartieSaisie
            {
                Role = p.RolePartie, Nom = p.Nom, DescriptionRole = p.DescriptionRole, TypeOrganisation = p.TypeOrganisation,
                Portee = p.Portee, ContactNom = p.ContactNom, ContactTitre = p.ContactTitre, Adresse = p.Adresse,
                Telephone = p.Telephone, SiteWeb = p.SiteWeb, Courriel = p.Courriel,
            }).ToList(),
            Cadre = Listes.NiveauxCadre.Select(n =>
            {
                var c = d.Cadre.FirstOrDefault(x => x.Niveau == n.Key);
                return new CadreSaisie { Niveau = n.Key, Indicateurs = c?.Indicateurs, MoyensVerification = c?.MoyensVerification, Hypotheses = c?.Hypotheses };
            }).ToList(),
            Marches = d.Marches.OrderBy(m => m.Ordre).Select(m => new MarcheSaisie
            {
                Objet = m.Objet, Nature = m.Nature, ModePassation = m.ModePassation, Montant = m.Montant, NoActivite = m.NoActivite,
                DateLancement = m.DateLancement?.ToString("yyyy-MM-dd"), DateAttribution = m.DateAttribution?.ToString("yyyy-MM-dd"),
            }).ToList(),
        };
        return s;
    }

    /// <summary>Retire les lignes entièrement vides et normalise les montants (10 années).</summary>
    public void Nettoyer()
    {
        static bool V(params object?[] v) => v.All(x => x is null || (x is string s && string.IsNullOrWhiteSpace(s)));
        Objectifs.RemoveAll(o => V(o.Texte));
        Effets.RemoveAll(e => V(e.Effet, e.Indicateur));
        Extrants.RemoveAll(e => V(e.Extrant, e.Indicateur, e.Unite, e.Cible));
        Sites.RemoveAll(s => V(s.IdDepartement, s.IdArrondissement, s.IdCommune, s.IdSection, s.Localite));
        Emplois.RemoveAll(e => V(e.TypeEmploi, e.Description, e.Hommes, e.Femmes, e.Localisation));
        Parties.RemoveAll(p => V(p.Role, p.Nom, p.DescriptionRole, p.ContactNom, p.Telephone, p.Courriel));
        Marches.RemoveAll(m => V(m.Objet, m.Nature, m.ModePassation, m.Montant));
        Sources.RemoveAll(x => V(x.Source, x.Bailleur, x.TypeFinancement) && x.Montants.All(m => m is null or 0));
        foreach (var a in Activites)
        {
            a.Couts.RemoveAll(c => string.IsNullOrWhiteSpace(c.Rubrique) && c.Montants.All(m => m is null or 0));
            foreach (var c in a.Couts) c.Montants = Normaliser(c.Montants);
            a.Annees = a.Annees.Where(n => n is >= 1 and <= Montants.NbAnnees).Distinct().OrderBy(n => n).ToList();
        }
        Recurrents.RemoveAll(r => r.Montants.All(m => m is null or 0));
        foreach (var r in Recurrents) r.Montants = Normaliser(r.Montants);
        foreach (var x in Sources) x.Montants = Normaliser(x.Montants);
        Phases.RemoveAll(p => (p.Elaboration ?? 0) == 0 && (p.Planification ?? 0) == 0 && (p.Evaluation ?? 0) == 0);
        foreach (var m in Marches)
            if (m.NoActivite is { } n && (n < 1 || n > Activites.Count)) m.NoActivite = null;
    }

    private static decimal?[] Normaliser(decimal?[]? m)
    {
        var r = new decimal?[Montants.NbAnnees];
        if (m is not null) Array.Copy(m, r, Math.Min(m.Length, r.Length));
        return r;
    }

    /// <summary>Contrôles de forme (longueurs, valeurs négatives) avant l'envoi à la base.</summary>
    public List<string> Erreurs()
    {
        var e = new List<string>();
        void Long(string? v, int max, string champ) { if (v?.Length > max) e.Add($"« {champ} » : {max} caractères au maximum."); }
        void Pos(decimal? v, string champ) { if (v < 0) e.Add($"« {champ} » : le montant ne peut pas être négatif."); }

        Long(Gps, 100, "Localisation GPS");
        for (var i = 0; i < Objectifs.Count; i++) Long(Objectifs[i].Texte, 4000, $"Objectif spécifique {i + 1}");
        for (var i = 0; i < Effets.Count; i++) { Long(Effets[i].Effet, 4000, $"Effet {i + 1}"); Long(Effets[i].Indicateur, 4000, $"Indicateur de l'effet {i + 1}"); }
        for (var i = 0; i < Extrants.Count; i++) { Long(Extrants[i].Extrant, 1000, $"Extrant {i + 1}"); Long(Extrants[i].Indicateur, 1000, $"Indicateur de l'extrant {i + 1}"); }
        for (var i = 0; i < Activites.Count; i++)
        {
            var a = Activites[i];
            Long(a.Titre, 500, $"Titre de l'activité {i + 1}");
            Long(a.Description, 4000, $"Description de l'activité {i + 1}");
            Long(a.Resultats, 4000, $"Résultats de l'activité {i + 1}");
            foreach (var c in a.Couts) foreach (var m in c.Montants) Pos(m, $"Coûts de l'activité {i + 1}");
        }
        foreach (var s in Sources) foreach (var m in s.Montants) Pos(m, "Sources de financement");
        foreach (var r in Recurrents) foreach (var m in r.Montants) Pos(m, "Coûts récurrents");
        for (var i = 0; i < Parties.Count; i++) { Long(Parties[i].Nom, 300, $"Partie prenante {i + 1}"); Long(Parties[i].DescriptionRole, 1000, $"Rôle de la partie prenante {i + 1}"); }
        foreach (var c in Cadre) { Long(c.Indicateurs, 4000, "Cadre logique"); Long(c.MoyensVerification, 4000, "Cadre logique"); Long(c.Hypotheses, 4000, "Cadre logique"); }
        for (var i = 0; i < Marches.Count; i++)
        {
            Long(Marches[i].Objet, 500, $"Objet du marché {i + 1}");
            if (Marches[i].DateLancement is { Length: > 0 } dl && !DateOnly.TryParse(dl, out _)) e.Add($"Date de lancement du marché {i + 1} non valide.");
            if (Marches[i].DateAttribution is { Length: > 0 } da && !DateOnly.TryParse(da, out _)) e.Add($"Date d'attribution du marché {i + 1} non valide.");
        }
        if (DureeMois is < 1 or > 120) e.Add("La durée doit être comprise entre 1 et 120 mois (10 ans).");
        return e.Distinct().ToList();
    }
}

public sealed class ObjectifSaisie { public string? Texte { get; set; } }
public sealed class EffetSaisie { public string? Effet { get; set; } public string? Indicateur { get; set; } }
public sealed class ExtrantSaisie { public string? Extrant { get; set; } public string? Indicateur { get; set; } public string? Unite { get; set; } public string? Cible { get; set; } }

public sealed class PopulationSaisie
{
    public int? GarconsDirects { get; set; }
    public int? GarconsIndirects { get; set; }
    public int? FillesDirects { get; set; }
    public int? FillesIndirects { get; set; }
    public int? HommesDirects { get; set; }
    public int? HommesIndirects { get; set; }
    public int? FemmesDirects { get; set; }
    public int? FemmesIndirects { get; set; }
}

public sealed class SiteSaisie
{
    public int? IdDepartement { get; set; }
    public int? IdArrondissement { get; set; }
    public int? IdCommune { get; set; }
    public int? IdSection { get; set; }
    public string? Localite { get; set; }
}

public sealed class EmploiSaisie
{
    public string? TypeEmploi { get; set; }
    public string? Description { get; set; }
    public string? Periode { get; set; }
    public int? Hommes { get; set; }
    public int? Femmes { get; set; }
    public string? Localisation { get; set; }
}

public sealed class ActiviteSaisie
{
    public string? Titre { get; set; }
    public string? Description { get; set; }
    public string? Resultats { get; set; }
    public string? Unite { get; set; }
    public decimal? Quantite { get; set; }
    public decimal? CoutUnitaire { get; set; }
    public List<int> Annees { get; set; } = new();
    public List<CoutSaisie> Couts { get; set; } = new();
}

public sealed class CoutSaisie
{
    public string? Rubrique { get; set; }
    public decimal?[] Montants { get; set; } = new decimal?[Domain.Montants.NbAnnees];
}

public sealed class MontantsGroupeSaisie
{
    public string? Groupe { get; set; }
    public decimal?[] Montants { get; set; } = new decimal?[Domain.Montants.NbAnnees];
}

public sealed class PhaseSaisie
{
    public string? Groupe { get; set; }
    public decimal? Elaboration { get; set; }
    public decimal? Planification { get; set; }
    public decimal? Evaluation { get; set; }
}

public sealed class SourceSaisie
{
    public string? Categorie { get; set; }
    public string? Source { get; set; }
    public string? Bailleur { get; set; }
    public string? TypeFinancement { get; set; }
    public decimal?[] Montants { get; set; } = new decimal?[Domain.Montants.NbAnnees];
}

public sealed class PartieSaisie
{
    public string? Role { get; set; }
    public string? Nom { get; set; }
    public string? DescriptionRole { get; set; }
    public string? TypeOrganisation { get; set; }
    public string? Portee { get; set; }
    public string? ContactNom { get; set; }
    public string? ContactTitre { get; set; }
    public string? Adresse { get; set; }
    public string? Telephone { get; set; }
    public string? SiteWeb { get; set; }
    public string? Courriel { get; set; }
}

public sealed class CadreSaisie
{
    public string? Niveau { get; set; }
    public string? Indicateurs { get; set; }
    public string? MoyensVerification { get; set; }
    public string? Hypotheses { get; set; }
}

public sealed class MarcheSaisie
{
    public string? Objet { get; set; }
    public string? Nature { get; set; }
    public string? ModePassation { get; set; }
    public decimal? Montant { get; set; }
    public int? NoActivite { get; set; }
    public string? DateLancement { get; set; }
    public string? DateAttribution { get; set; }
}
