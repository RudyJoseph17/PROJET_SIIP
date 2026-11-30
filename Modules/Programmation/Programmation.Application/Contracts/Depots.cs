using Programmation.Application.Domain;

namespace Programmation.Application.Contracts;

/// <summary>Programmations : lecture via les vues V_PR_*, écriture via PKG_PR_PROGRAMMATION.</summary>
public interface IProgrammationRepository
{
    /// <summary>Programmations (sans les parties répétables), filtrées éventuellement par exercice.</summary>
    Task<List<ProgrammationAnnuelle>> ListerAsync(string? exercice = null, CancellationToken ct = default);

    /// <summary>Programmation complète (parties répétables, annexes, historique) ; null si introuvable.</summary>
    Task<ProgrammationAnnuelle?> ObtenirAsync(int idProgrammation, CancellationToken ct = default);

    /// <summary>Versions d'une programmation (même projet, même exercice), de la plus récente à la plus ancienne.</summary>
    Task<List<ProgrammationAnnuelle>> ListerVersionsAsync(int idDossier, string exercice, CancellationToken ct = default);

    /// <summary>Projets inscrits à la Banque de projets ; promoteurId null = tous.</summary>
    Task<List<ProjetInscrit>> ListerProjetsAsync(string? promoteurId, CancellationToken ct = default);

    /// <summary>Projet avec ses activités (coût prévu par année) et ses parties prenantes.</summary>
    Task<ProjetInscrit?> ObtenirProjetAsync(int idDossier, CancellationToken ct = default);

    Task<int> CreerAsync(NouvelleProgrammation p, CancellationToken ct = default);
    Task EnregistrerAsync(int idProgrammation, ProgrammationSaisie saisie, CancellationToken ct = default);
    Task SupprimerAsync(int idProgrammation, CancellationToken ct = default);
    Task ChangerStatutAsync(int idProgrammation, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default);

    /// <summary>« Ajuster » (AJUSTEMENT) ou « Demander une modification » (RECTIFICATIVE) : nouvelle version en brouillon.</summary>
    Task<int> NouvelleVersionAsync(int idProgrammation, string type, string? motif, string acteurId, string acteurNom, CancellationToken ct = default);

    // Pièces jointes (programmation ou demande de décaissement)
    Task<int> AjouterAnnexeAsync(int? idProgrammation, int? idDecaissement, NouvelleAnnexe annexe, CancellationToken ct = default);
    Task SupprimerAnnexeAsync(int? idProgrammation, int? idDecaissement, int idAnnexe, CancellationToken ct = default);
    Task<ContenuAnnexe?> LireAnnexeAsync(int idAnnexe, CancellationToken ct = default);
    Task<AnnexePr?> ObtenirAnnexeAsync(int idAnnexe, CancellationToken ct = default);
}

/// <summary>Demandes de décaissement.</summary>
public interface IDecaissementRepository
{
    Task<List<Decaissement>> ListerAsync(CancellationToken ct = default);
    Task<Decaissement?> ObtenirAsync(int idDecaissement, CancellationToken ct = default);
    Task<int> CreerAsync(int idProgrammation, string acteurId, string acteurNom, CancellationToken ct = default);
    Task ChangerStatutAsync(int idDecaissement, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default);
    Task SupprimerAsync(int idDecaissement, CancellationToken ct = default);
}

/// <summary>Grilles d'analyse du MPCE (programmation et décaissement).</summary>
public interface IGrilleRepository
{
    Task<List<GrilleAnalyse>> ListerAsync(string? domaine = null, int? idObjet = null, CancellationToken ct = default);
    Task<GrilleAnalyse?> ObtenirAsync(int idGrille, CancellationToken ct = default);
    /// <summary>Réponses + commentaires + décision, en une transaction.</summary>
    Task EnregistrerAsync(SaisieGrille saisie, CancellationToken ct = default);
    Task ExecuterActionAsync(int idGrille, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default);
}

/// <summary>DIP : campagnes de programmation, montants votés et critères des grilles (PKG_PR_BUDGET).</summary>
public interface IBudgetRepository
{
    Task<List<Campagne>> ListerCampagnesAsync(CancellationToken ct = default);
    Task<int> OuvrirCampagneAsync(string exercice, string type, string? libelle, DateTime dateLimite, string acteurId, string acteurNom, CancellationToken ct = default);
    Task ModifierEcheanceAsync(int idCampagne, DateTime dateLimite, CancellationToken ct = default);
    Task CloreCampagneAsync(int idCampagne, CancellationToken ct = default);

    Task<List<VoteBudget>> ListerVotesAsync(string? exercice = null, int? idDossier = null, CancellationToken ct = default);
    Task<VoteBudget?> ObtenirVoteAsync(int idVote, CancellationToken ct = default);
    Task<int> EnregistrerVoteAsync(SaisieVote saisie, string acteurId, string acteurNom, CancellationToken ct = default);
    Task ActionVoteAsync(int idVote, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default);
    Task SupprimerVoteAsync(int idVote, CancellationToken ct = default);

    Task<List<Rubrique>> ListerRubriquesAsync(CancellationToken ct = default);
    Task<List<QuestionGrille>> ListerQuestionsAsync(string? domaine = null, CancellationToken ct = default);
    Task<int> EnregistrerQuestionAsync(QuestionGrille question, bool nouvelle, CancellationToken ct = default);
}

public sealed record NouvelleProgrammation(
    int IdDossier, string Exercice, string PromoteurId, string PromoteurNom, string? Ministere,
    string? RespNom, string? RespPrenom, string? RespCourriel, string? RespTelephone);

public sealed class SaisieVote
{
    public int IdDossier { get; init; }
    public string Exercice { get; init; } = "";
    public string? ReferenceLoi { get; init; }
    public string? CodePip { get; init; }
    public IReadOnlyDictionary<string, decimal> Montants { get; init; } = new Dictionary<string, decimal>();

    public decimal Montant(string code) => Montants.TryGetValue(code, out var m) ? m : 0;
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

public sealed record SaisieReponse(int Numero, string? Reponse, string? Commentaire);

public sealed record NouvelleAnnexe(string Categorie, string NomFichier, string TypeMime, byte[] Contenu, string? Description, string AjoutePar);

public sealed record ContenuAnnexe(string NomFichier, string TypeMime, byte[] Contenu);

/// <summary>Règle métier refusée par la base (ORA-20xxx) ; le message est destiné à l'utilisateur.</summary>
public sealed class RegleMetierException : Exception
{
    public int Code { get; }
    public RegleMetierException(int code, string message, Exception? inner = null) : base(message, inner) => Code = code;
}

/// <summary>Pièces jointes (identiques aux constantes de PKG_PR_PROGRAMMATION).</summary>
public static class LimitesAnnexes
{
    public const int NombreMax = 10;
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
