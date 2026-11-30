using BanqueProjet.Application.Domain;

namespace BanqueProjet.Application.Contracts;

/// <summary>Dossiers de projet : lecture via les vues V_BP_*, écriture via PKG_BP_DOSSIER.</summary>
public interface IDossierRepository
{
    /// <summary>Dossiers (sans les parties répétables), filtrés éventuellement par statut.</summary>
    Task<List<DossierProjet>> ListerAsync(IEnumerable<string>? statuts = null, CancellationToken ct = default);

    /// <summary>Dossier complet (parties répétables, annexes, historique) ; null si introuvable.</summary>
    Task<DossierProjet?> ObtenirAsync(int idDossier, CancellationToken ct = default);

    /// <summary>Projets dont les études de projet sont validées (module Identification projet).</summary>
    Task<List<ProjetEligible>> ListerProjetsEligiblesAsync(string? promoteurId, CancellationToken ct = default);

    Task<int> CreerAsync(int idFiche, string promoteurId, string promoteurNom, string? ministere, CancellationToken ct = default);
    Task EnregistrerAsync(int idDossier, DossierSaisie saisie, CancellationToken ct = default);
    Task SupprimerAsync(int idDossier, CancellationToken ct = default);

    Task<int> AjouterAnnexeAsync(int idDossier, NouvelleAnnexe annexe, CancellationToken ct = default);
    Task SupprimerAnnexeAsync(int idDossier, int idAnnexe, CancellationToken ct = default);
    Task<ContenuAnnexe?> LireAnnexeAsync(int idDossier, int idAnnexe, CancellationToken ct = default);

    Task ChangerStatutAsync(int idDossier, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default);
}

/// <summary>Grilles d'analyse du MPCE.</summary>
public interface IGrilleRepository
{
    Task<List<GrilleDossier>> ListerAsync(int? idDossier = null, CancellationToken ct = default);
    Task<GrilleDossier?> ObtenirAsync(int idGrille, CancellationToken ct = default);
    /// <summary>Réponses + commentaires + résultat, en une transaction.</summary>
    Task EnregistrerAsync(SaisieGrille saisie, CancellationToken ct = default);
    Task ExecuterActionAsync(int idGrille, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default);
}

/// <summary>Référentiels (PSDH, budgétisation programmatique), nomenclature, questions de la grille, lieux.</summary>
public interface IReferentielRepository
{
    Task<List<ElementReferentiel>> ListerAsync(string? domaine = null, CancellationToken ct = default);
    Task<ElementReferentiel?> ObtenirAsync(int idReferentiel, CancellationToken ct = default);
    Task<int> EnregistrerAsync(ElementReferentiel element, CancellationToken ct = default);
    Task SupprimerAsync(int idReferentiel, CancellationToken ct = default);

    Task<List<Rubrique>> ListerRubriquesAsync(CancellationToken ct = default);
    Task<List<QuestionGrille>> ListerQuestionsAsync(CancellationToken ct = default);
    Task<int> EnregistrerQuestionAsync(QuestionGrille question, bool nouvelle, CancellationToken ct = default);
    Task<List<Lieu>> ListerLieuxAsync(CancellationToken ct = default);
}

public sealed class SaisieGrille
{
    public int IdGrille { get; init; }
    public string? CommentairesDescription { get; init; }
    public string? CommentairesGeneraux { get; init; }
    public string? Decision { get; init; }
    public string? Recommandations { get; init; }
    public IReadOnlyList<SaisieReponse> Reponses { get; init; } = Array.Empty<SaisieReponse>();
}

/// <summary>Export de la grille au format Excel du MPCE (modèle « GRILLE D'ANALYSE DE PROJET DIP / DDP »).</summary>
public interface IGrilleExcelExporter
{
    byte[] Exporter(GrilleDossier grille);
}

public sealed record SaisieReponse(int Numero, string? Reponse, string? Commentaire);

public sealed record NouvelleAnnexe(string Categorie, string NomFichier, string TypeMime, byte[] Contenu, string? Description, string AjoutePar);

public sealed record ContenuAnnexe(string NomFichier, string TypeMime, byte[] Contenu);

/// <summary>Règle métier refusée par la base (ORA-20xxx) ; le message est destiné à l'utilisateur.</summary>
public sealed class RegleMetierException : Exception
{
    public int Code { get; }
    public RegleMetierException(int code, string message, Exception? inner = null) : base(message, inner) => Code = code;
}

/// <summary>Pièces jointes du dossier (identiques aux constantes de PKG_BP_DOSSIER).</summary>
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
        };

    public static string Accept => string.Join(",", Extensions.Keys);
}
