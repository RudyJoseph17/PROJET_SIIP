using SuiviEvaluation.Application.Domain;

namespace SuiviEvaluation.Application.Calculs;

/// <summary>
/// Tout ce que le module lit pour un projet (Banque de projets, Programmation, Suivi-évaluation).
/// Les tableaux de synthèse sont calculés à partir de ces lignes par <see cref="Synthese"/>.
/// </summary>
public sealed class DonneesProjet
{
    public required ProjetSuivi Projet { get; init; }
    public List<SourceProjet> Sources { get; init; } = new();
    public List<ActiviteProjet> Activites { get; init; } = new();
    public List<RubriqueProjet> Rubriques { get; init; } = new();
    public List<AnneeProjet> Annees { get; init; } = new();
    public List<ObjectifProjet> Objectifs { get; init; } = new();
    public List<ExtrantProjet> Extrants { get; init; } = new();
    /// <summary>Exercices aux montants votés approuvés, par ordre chronologique.</summary>
    public List<ExerciceVote> Exercices { get; init; } = new();
    /// <summary>Programmation validée en vigueur de chaque exercice voté (clé : exercice).</summary>
    public Dictionary<string, ProgrammationExercice> Programmations { get; init; } = new();
    public List<Autorisation> Autorisations { get; init; } = new();
    public List<Depense> Depenses { get; init; } = new();
    public List<Cheque> Cheques { get; init; } = new();
    /// <summary>Rapports et bilans du projet (avec leur avancement physique).</summary>
    public List<Rapport> Rapports { get; init; } = new();
    public List<Rubrique> Nomenclature { get; init; } = new();
    public List<HistoriqueSuivi> JournalDemarrage { get; init; } = new();
    public DateTime Aujourdhui { get; init; } = DateTime.Today;

    public ExerciceVote? Exercice(string exercice) => Exercices.FirstOrDefault(e => e.Exercice == exercice);
    public ProgrammationExercice? Programmation(string exercice) => Programmations.GetValueOrDefault(exercice);
    public ActiviteProjet? Activite(int ordre) => Activites.FirstOrDefault(a => a.Ordre == ordre);
    public string TitreActivite(int? ordre) => ordre is null ? "—" : Activite(ordre.Value)?.Titre ?? $"Activité {ordre}";
    public Rubrique? Article(string? code) => Nomenclature.FirstOrDefault(r => r.Code == code);
    public string LibelleArticle(string? code) => code is null ? "—" : $"{code} - {Article(code)?.Libelle ?? ""}".TrimEnd(' ', '-');
    public string ExerciceCourant => Calendrier.Exercice(Aujourdhui);

    /// <summary>Exercices votés jusqu'à l'exercice en cours (ceux qui ont commencé).</summary>
    public IEnumerable<string> ExercicesEchus =>
        Exercices.Select(e => e.Exercice).Where(e => string.CompareOrdinal(e, ExerciceCourant) <= 0);

    /// <summary>Exercices dont le bilan annuel peut être établi (terminés le 30 septembre).</summary>
    public IEnumerable<string> ExercicesTermines =>
        Exercices.Select(e => e.Exercice).Where(e => Calendrier.FinExercice(e) < Aujourdhui);
}

public sealed class ProgrammationExercice
{
    public int IdProgrammation { get; init; }
    public string Exercice { get; init; } = "";
    public List<ActiviteProgrammee> Activites { get; init; } = new();
    public List<MoyenProgramme> Moyens { get; init; } = new();
    public List<CalendrierProgramme> Calendrier { get; init; } = new();

    public decimal Total => Activites.Sum(a => a.Cout);

    /// <summary>Coût programmé d'une activité, éventuellement restreint aux sources d'une catégorie (RN / RE).</summary>
    public decimal CoutActivite(int no, Func<string, bool>? source = null) =>
        source is null
            ? Activites.Where(a => a.NoActivite == no).Sum(a => a.Cout)
            : Moyens.Where(m => m.NoActivite == no).Sum(m => Sources.Toutes.Where(s => source(s.Code)).Sum(s => m.Montant(s.Code)));
}
