using System.Text.Json;
using SuiviEvaluation.Application.Calculs;
using SuiviEvaluation.Application.Domain;

namespace SuiviEvaluation.Application.Contracts;

/// <summary>Lecture via les vues V_SE_* (et V_PR_*, V_BP_*), écriture via PKG_SE_SUIVI.</summary>
public interface ISuiviRepository
{
    // ---------------------------------------------------------------- Lecture
    Task<List<ProjetSuivi>> ListerProjetsAsync(CancellationToken ct = default);
    /// <summary>Exercices votés approuvés de tous les projets (échéances de l'index).</summary>
    Task<List<ExerciceVote>> ListerExercicesAsync(CancellationToken ct = default);

    /// <summary>Toutes les données d'un projet pour les tableaux de synthèse ; null si le projet n'est pas suivi.</summary>
    Task<DonneesProjet?> ChargerProjetAsync(int idDossier, CancellationToken ct = default);

    Task<List<Rapport>> ListerRapportsAsync(int? idDossier = null, CancellationToken ct = default);
    /// <summary>Rapport complet (textes, physique, balance, annexes, historique) ; null si introuvable.</summary>
    Task<Rapport?> ObtenirRapportAsync(int idRapport, CancellationToken ct = default);

    Task<List<Autorisation>> ListerAutorisationsAsync(string? statut = null, CancellationToken ct = default);
    Task<Autorisation?> ObtenirAutorisationAsync(int id, CancellationToken ct = default);
    Task<List<Depense>> ListerDepensesAsync(string? statut = null, CancellationToken ct = default);
    Task<Depense?> ObtenirDepenseAsync(int id, CancellationToken ct = default);
    Task<List<HistoriqueSuivi>> JournalAsync(string objet, int idObjet, CancellationToken ct = default);

    Task<List<GrilleSuivi>> ListerGrillesAsync(int? idRapport = null, CancellationToken ct = default);
    Task<GrilleSuivi?> ObtenirGrilleAsync(int idGrille, CancellationToken ct = default);

    Task<ContenuAnnexe?> LireAnnexeAsync(int idAnnexe, CancellationToken ct = default);

    // --------------------------------------------------------------- Écriture
    Task SaisirDemarrageAsync(int idDossier, DateTime date, string type, Acteur acteur, bool admin, CancellationToken ct = default);
    Task ActionDemarrageAsync(int idDossier, string action, string? commentaire, Acteur acteur, CancellationToken ct = default);

    Task<int> EnregistrerAutorisationAsync(SaisieAutorisation s, Acteur acteur, CancellationToken ct = default);
    Task ActionAutorisationAsync(int id, string action, string? commentaire, Acteur acteur, CancellationToken ct = default);
    Task SupprimerAutorisationAsync(int id, CancellationToken ct = default);

    Task<int> EnregistrerDepenseAsync(SaisieDepense s, Acteur acteur, CancellationToken ct = default);
    Task ActionDepenseAsync(int id, string action, string? commentaire, Acteur acteur, CancellationToken ct = default);
    Task SupprimerDepenseAsync(int id, CancellationToken ct = default);

    Task MajChequeAsync(int idDossier, string exercice, string source, decimal montant, Acteur acteur, CancellationToken ct = default);

    Task<int> CreerRapportAsync(int idDossier, string type, string exercice, int? trimestre, Acteur acteur, CancellationToken ct = default);
    Task EnregistrerRapportAsync(int idRapport, SaisieRapport s, CancellationToken ct = default);
    Task ActionRapportAsync(int idRapport, string action, string? commentaire, Acteur acteur, CancellationToken ct = default);
    Task SupprimerRapportAsync(int idRapport, CancellationToken ct = default);
    Task<int> AjouterAnnexeAsync(int idRapport, NouvelleAnnexe annexe, CancellationToken ct = default);
    Task SupprimerAnnexeAsync(int idRapport, int idAnnexe, CancellationToken ct = default);

    Task EnregistrerGrilleAsync(SaisieGrille s, CancellationToken ct = default);
    Task ActionGrilleAsync(int idGrille, string action, string? commentaire, Acteur acteur, CancellationToken ct = default);
}

/// <summary>Remplit le modèle officiel « Relevé de dépenses avec note » (Excel).</summary>
public interface IReleveExcelExporter
{
    byte[] Exporter(DonneesProjet projet, Rapport rapport, ReleveDepenses releve);
}

public sealed record Acteur(string Id, string Nom, string? Ministere);

public sealed class SaisieAutorisation
{
    public int? IdAutorisation { get; init; }
    public int IdDossier { get; init; }
    public string Exercice { get; init; } = "";
    public DateTime? Date { get; init; }
    public string? Reference { get; init; }
    public string? Source { get; init; }
    public decimal? Montant { get; init; }
    public string? Objet { get; init; }
}

public sealed class SaisieDepense
{
    public int? IdDepense { get; init; }
    public int IdDossier { get; init; }
    public string Exercice { get; init; } = "";
    public DateTime? Date { get; init; }
    public string? Reference { get; init; }
    public string? Description { get; init; }
    public string? Beneficiaire { get; init; }
    public int? NoActivite { get; init; }
    public string? Rubrique { get; init; }
    public string? Source { get; init; }
    public decimal? Montant { get; init; }
}

/// <summary>Saisie d'un rapport, envoyée au package en JSON (P_COLLECTIONS de MAJ_RAPPORT).</summary>
public sealed class SaisieRapport
{
    public Dictionary<string, string?> Textes { get; init; } = new();
    public List<SaisiePhysique> Physique { get; init; } = new();
    public List<SaisieBalance> Balance { get; init; } = new();

    public string CollectionsJson() => JsonSerializer.Serialize(new
    {
        textes = Textes.Where(t => !string.IsNullOrWhiteSpace(t.Value)).Select(t => new { cle = t.Key, texte = t.Value!.Trim() }),
        physique = Physique.Select(p => new
        {
            noActivite = p.NoActivite, quantite = p.Quantite,
            resultats = Tronquer(p.Resultats), ecarts = Tronquer(p.Ecarts), remarques = Tronquer(p.Remarques),
        }),
        balance = Balance.Where(b => b.Montant is not null).Select(b => new { source = b.Source, exercice = b.Exercice, montant = b.Montant }),
    });

    private static string? Tronquer(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim() is var t && t.Length > 4000 ? t[..4000] : s.Trim();
}

public sealed class SaisiePhysique
{
    public int NoActivite { get; set; }
    public decimal? Quantite { get; set; }
    public string? Resultats { get; set; }
    public string? Ecarts { get; set; }
    public string? Remarques { get; set; }
}

public sealed class SaisieBalance
{
    public string Source { get; set; } = "";
    public string Exercice { get; set; } = "";
    public decimal? Montant { get; set; }
}

public sealed class SaisieGrille
{
    public int IdGrille { get; init; }
    public string? Reference { get; init; }
    public string? Historique { get; init; }
    public int? Formule { get; init; }
    public IReadOnlyList<string> DocsAdmin { get; init; } = Array.Empty<string>();
    public string? AnalyseAdmin { get; init; }
    public IReadOnlyList<string> DocsReporting { get; init; } = Array.Empty<string>();
    public string? AnalyseReporting { get; init; }
    public string? Conclusion { get; init; }
    public string? Recommandations { get; init; }
    public string? Decision { get; init; }
}

public sealed record NouvelleAnnexe(string Categorie, string NomFichier, string TypeMime, byte[] Contenu, string? Description, string AjoutePar);

public sealed record ContenuAnnexe(string NomFichier, string TypeMime, byte[] Contenu);

/// <summary>Règle métier refusée par la base (ORA-20xxx) ; le message est destiné à l'utilisateur.</summary>
public sealed class RegleMetierException : Exception
{
    public int Code { get; }
    public RegleMetierException(int code, string message, Exception? inner = null) : base(message, inner) => Code = code;
}

/// <summary>Pièces jointes des rapports (identiques aux constantes de PKG_SE_SUIVI).</summary>
public static class LimitesAnnexes
{
    public const int NombreMax = 20;
    public const long TailleMaxOctets = 20 * 1024 * 1024;

    public static readonly IReadOnlyDictionary<string, string> Extensions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".doc"] = "application/msword",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".xls"] = "application/vnd.ms-excel",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".ppt"] = "application/vnd.ms-powerpoint",
            [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".zip"] = "application/zip",
        };

    public static string Accept => string.Join(",", Extensions.Keys);
}
