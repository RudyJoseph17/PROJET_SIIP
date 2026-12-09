using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Programmation.Application.Contracts;
using Programmation.Application.Domain;
using Programmation.Application.Workflow;

namespace Programmation.Web.Areas.Programmation.Models;

/// <summary>Campagne ouverte, avec le nombre de secondes restantes pour le compte à rebours.</summary>
public sealed record CompteARebours(Campagne Campagne, long SecondesRestantes);

public sealed class ListeProgrammationsViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<ProgrammationAnnuelle> MesProgrammations { get; init; } = new();
    public List<ProjetInscrit> MesProjets { get; init; } = new();
    public List<ProgrammationAnnuelle> AExaminer { get; init; } = new();
    public List<ProgrammationAnnuelle> Autres { get; init; } = new();
    public List<CompteARebours> Campagnes { get; init; } = new();
    /// <summary>Exercices proposés à l'ouverture d'une programmation.</summary>
    public List<string> Exercices { get; init; } = new();
}

/// <summary>Présentation d'une programmation (fiche, impression, grille).</summary>
public sealed class DocumentViewModel
{
    public required ProgrammationAnnuelle Programmation { get; init; }
    public required ProjetInscrit Projet { get; init; }
    public List<Rubrique> Rubriques { get; init; } = new();

    public string LibelleRubrique(string? code) => Rubriques.FirstOrDefault(r => r.Code == code)?.Libelle ?? code ?? "";
    public string CodeRubrique(string? code) => Rubriques.FirstOrDefault(r => r.Code == code)?.CodeAffiche ?? code ?? "";
    public string? GroupeRubrique(string? code) => Rubriques.FirstOrDefault(r => r.Code == code)?.Groupe;
    public IEnumerable<Rubrique> Groupes => Rubriques.Where(r => r.EstGroupe).OrderBy(r => r.Ordre);
    public string TitreActivite(int no) => Projet.Activites.FirstOrDefault(a => a.Ordre == no)?.Titre ?? $"Activité {no}";
    public PartieProjet? Partie(int ordre) => Projet.Parties.FirstOrDefault(p => p.Ordre == ordre);
}

public sealed class DetailsProgrammationViewModel
{
    public required DocumentViewModel Document { get; init; }
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<HistoriquePr> Historique { get; init; } = new();
    public List<GrilleAnalyse> Grilles { get; init; } = new();
    public List<ProgrammationAnnuelle> Versions { get; init; } = new();
    public List<VoteBudget> Votes { get; init; } = new();
    public IReadOnlyList<string> ActionsExamen { get; init; } = Array.Empty<string>();
    public bool PeutModifier { get; init; }
    public bool PeutSoumettre { get; init; }
    public bool PeutSupprimer { get; init; }
    public bool PeutAjuster { get; init; }
    public bool PeutDemanderModification { get; init; }
    public bool PeutDemanderDecaissement { get; init; }
    public CompteARebours? Campagne { get; init; }
    public ProgrammationAnnuelle Programmation => Document.Programmation;
}

public sealed class ProgrammationEditViewModel
{
    public int IdProgrammation { get; set; }
    /// <summary>Saisie complète du formulaire (JSON produit par le script de la page).</summary>
    public string? Donnees { get; set; }
    public string? Onglet { get; set; }

    [Display(Name = "Fichiers")]
    public List<IFormFile> NouvellesAnnexes { get; set; } = new();
    public string? CategorieAnnexes { get; set; }
    [StringLength(300)]
    public string? DescriptionAnnexes { get; set; }

    // Affichage
    public ProgrammationAnnuelle? Programmation { get; set; }
    public ProjetInscrit? Projet { get; set; }
    public CompteARebours? Campagne { get; set; }
    public string EtatJson { get; set; } = "{}";
    public string ReferentielsJson { get; set; } = "{}";
}

public sealed class PiecesJointesViewModel
{
    public required IReadOnlyList<AnnexePr> Annexes { get; init; }
    public required IReadOnlyList<KeyValuePair<string, string>> Categories { get; init; }
    /// <summary>Action de téléchargement (« Annexe ») et routes.</summary>
    public required string Controleur { get; init; }
    public required int IdObjet { get; init; }
    public bool Modifiable { get; init; }
    /// <summary>Dans le formulaire de saisie (sinon : formulaires autonomes sur la fiche).</summary>
    public bool DansFormulaire { get; init; }
}

public sealed class JournalViewModel
{
    public required IReadOnlyList<HistoriquePr> Entrees { get; init; }
    public bool Decaissement { get; init; }
}

public sealed class ListeDecaissementsViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<Decaissement> MesDemandes { get; init; } = new();
    public List<Decaissement> AExaminer { get; init; } = new();
    public List<Decaissement> Autres { get; init; } = new();
}

public sealed class DetailsDecaissementViewModel
{
    public required Decaissement Demande { get; init; }
    public required ProgrammationAnnuelle Programmation { get; init; }
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<HistoriquePr> Historique { get; init; } = new();
    public List<GrilleAnalyse> Grilles { get; init; } = new();
    public IReadOnlyList<string> ActionsExamen { get; init; } = Array.Empty<string>();
    public bool PeutModifier { get; init; }
    public bool PeutSoumettre { get; init; }
    public bool PeutSupprimer { get; init; }
}

public sealed class ListeGrillesViewModel
{
    public List<GrilleAnalyse> ATraiter { get; init; } = new();
    public List<GrilleAnalyse> EnCours { get; init; } = new();
    public List<GrilleAnalyse> Approuvees { get; init; } = new();
}

public sealed class DetailsGrilleViewModel
{
    public required GrilleAnalyse Grille { get; init; }
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<HistoriquePr> Echanges { get; init; } = new();
    public IReadOnlyList<string> Actions => ReglesGrille.Actions(Grille, Utilisateur);
    public bool PeutSaisir => ReglesGrille.PeutSaisir(Grille, Utilisateur);
}

public sealed class GrilleEditViewModel
{
    public int IdGrille { get; set; }
    [Display(Name = "Commentaires sur la description du projet")]
    public string? CommentairesDescription { get; set; }
    [Display(Name = "Commentaires généraux")]
    public string? CommentairesGeneraux { get; set; }
    [Display(Name = "Décision")]
    public string? Decision { get; set; }
    [Display(Name = "Recommandations")]
    public string? Recommandations { get; set; }
    public List<ReponseEditViewModel> Reponses { get; set; } = new();

    public GrilleAnalyse? Grille { get; set; }

    public static GrilleEditViewModel Depuis(GrilleAnalyse g) => new()
    {
        IdGrille = g.IdGrille, CommentairesDescription = g.CommentairesDescription, CommentairesGeneraux = g.CommentairesGeneraux,
        Decision = g.Decision, Recommandations = g.Recommandations, Grille = g,
        Reponses = g.Reponses.Select(r => new ReponseEditViewModel
        {
            Numero = r.Numero, Partie = r.Partie, Question = r.Question, Reponse = r.Reponse, Commentaire = r.Commentaire,
        }).ToList(),
    };

    public SaisieGrille VersSaisie() => new()
    {
        IdGrille = IdGrille,
        CommentairesDescription = CommentairesDescription,
        CommentairesGeneraux = CommentairesGeneraux,
        Decision = DecisionGrille.Toutes.Contains(Decision ?? "") ? Decision : null,
        Recommandations = Recommandations,
        Reponses = Reponses.Select(r => new SaisieReponse(r.Numero, r.Reponse is "OUI" or "NON" ? r.Reponse : null, r.Commentaire?.Trim())).ToList(),
    };
}

public sealed class ReponseEditViewModel
{
    public int Numero { get; set; }
    public string? Partie { get; set; }
    public string? Question { get; set; }
    public string? Reponse { get; set; }
    [StringLength(2000)]
    public string? Commentaire { get; set; }
}

public sealed class CampagnesViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<Campagne> Campagnes { get; init; } = new();
    public List<CompteARebours> Ouvertes { get; init; } = new();
    public List<string> Exercices { get; init; } = new();
}

/// <summary>Ligne du tableau des montants votés : programmation validée + vote en préparation / en vigueur.</summary>
public sealed record LigneVote(ProgrammationAnnuelle Programmation, VoteBudget? EnPreparation, VoteBudget? EnVigueur);

public sealed class VotesViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public required string Exercice { get; init; }
    public List<string> Exercices { get; init; } = new();
    public List<LigneVote> Lignes { get; init; } = new();
    public List<VoteBudget> AApprouver { get; init; } = new();
}

public sealed class SaisieVoteViewModel
{
    public int IdProgrammation { get; set; }
    [StringLength(60), Display(Name = "Code PIP (code interne du projet)")]
    public string? CodePip { get; set; }
    [StringLength(300), Display(Name = "Référence de la loi de finances")]
    public string? ReferenceLoi { get; set; }
    public Dictionary<string, decimal?> Montants { get; set; } = new();

    // Affichage
    public ProgrammationAnnuelle? Programmation { get; set; }
    public VoteBudget? EnVigueur { get; set; }
    public VoteBudget? EnPreparation { get; set; }
    public List<VoteBudget> Historique { get; set; } = new();
}

public sealed class QuestionEditViewModel
{
    public string Domaine { get; set; } = DomaineGrille.Programmation;
    public int? Numero { get; set; }
    [StringLength(80), Display(Name = "Partie de la grille")]
    public string? Partie { get; set; }
    [Required(ErrorMessage = "Le libellé est obligatoire."), StringLength(500), Display(Name = "Critère")]
    public string Libelle { get; set; } = "";
    [StringLength(60), Display(Name = "Origine (PO, FIOP…)")]
    public string? Origine { get; set; }
    [Display(Name = "Actif (inclus dans les nouvelles grilles)")]
    public bool Actif { get; set; } = true;
}
