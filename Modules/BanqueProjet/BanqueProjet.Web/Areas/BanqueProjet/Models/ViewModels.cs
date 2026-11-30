using System.ComponentModel.DataAnnotations;
using BanqueProjet.Application.Contracts;
using BanqueProjet.Application.Domain;
using BanqueProjet.Application.Workflow;
using Microsoft.AspNetCore.Http;

namespace BanqueProjet.Web.Areas.BanqueProjet.Models;

/// <summary>Responsable du projet : l'utilisateur qui a ouvert le dossier (profil AspNetUsers).</summary>
public sealed record ResponsableProjet(string? Nom, string? Prenom, string? Ministere, string? Courriel, string? Telephone);

public sealed class ListeDossiersViewModel
{
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<DossierProjet> MesDossiers { get; init; } = new();
    public List<ProjetEligible> ProjetsAOuvrir { get; init; } = new();
    public List<DossierProjet> AExaminer { get; init; } = new();
    public List<DossierProjet> Tous { get; init; } = new();
}

/// <summary>Présentation du dossier (fiche, impression DIP, résumé exécutif).</summary>
public sealed class DocumentViewModel
{
    public required DossierProjet Dossier { get; init; }
    public required ResponsableProjet Responsable { get; init; }
    public List<Rubrique> Rubriques { get; init; } = new();

    public string LibelleRubrique(string? code) => Rubriques.FirstOrDefault(r => r.Code == code)?.Libelle ?? code ?? "";
    public string CodeRubrique(string? code) => Rubriques.FirstOrDefault(r => r.Code == code)?.CodeAffiche ?? code ?? "";
    /// <summary>Nombre d'années à afficher dans les tableaux (durée du projet ou dernière année utilisée).</summary>
    public int AnneesAffichees
    {
        get
        {
            var d = Dossier;
            var derniere = new[] { d.CoutParAnnee, d.FinancementParAnnee, d.RecurrentParAnnee }
                .Select(t => Array.FindLastIndex(t, v => v != 0) + 1).Max();
            var gantt = d.Activites.SelectMany(a => a.ListeAnnees).DefaultIfEmpty(0).Max();
            return Math.Clamp(Math.Max(Math.Max(d.NbAnnees, derniere), gantt), 1, Montants.NbAnnees);
        }
    }
}

public sealed class DetailsDossierViewModel
{
    public required DocumentViewModel Document { get; init; }
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<HistoriqueDossier> Historique { get; init; } = new();
    public List<GrilleDossier> Grilles { get; init; } = new();
    public IReadOnlyList<string> ActionsExamen { get; init; } = Array.Empty<string>();
    public bool PeutModifier { get; init; }
    public bool PeutSoumettre { get; init; }
    public bool PeutSupprimer { get; init; }
    public DossierProjet Dossier => Document.Dossier;
}

public sealed class DossierEditViewModel
{
    public int IdDossier { get; set; }
    /// <summary>Saisie complète du formulaire (JSON produit par le script de la page).</summary>
    public string? Donnees { get; set; }
    public string? Onglet { get; set; }

    [Display(Name = "Fichiers")]
    public List<IFormFile> NouvellesAnnexes { get; set; } = new();
    public string? CategorieAnnexes { get; set; }
    [StringLength(300)]
    public string? DescriptionAnnexes { get; set; }

    // Affichage
    public DossierProjet? Dossier { get; set; }
    public ResponsableProjet? Responsable { get; set; }
    public string EtatJson { get; set; } = "{}";
    public string ReferentielsJson { get; set; } = "{}";
    public string LieuxJson { get; set; } = "{}";
}

public sealed class ListeGrillesViewModel
{
    public List<GrilleDossier> ATraiter { get; init; } = new();
    public List<GrilleDossier> EnCours { get; init; } = new();
    public List<GrilleDossier> Approuvees { get; init; } = new();
}

public sealed class DetailsGrilleViewModel
{
    public required GrilleDossier Grille { get; init; }
    public required DossierProjet Dossier { get; init; }
    public required ContexteUtilisateur Utilisateur { get; init; }
    public List<HistoriqueDossier> Echanges { get; init; } = new();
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
    [Display(Name = "Résultat de l'analyse")]
    public string? Decision { get; set; }
    [Display(Name = "Recommandations")]
    public string? Recommandations { get; set; }
    public List<ReponseEditViewModel> Reponses { get; set; } = new();

    public GrilleDossier? Grille { get; set; }

    public static GrilleEditViewModel Depuis(GrilleDossier g) => new()
    {
        IdGrille = g.IdGrille, CommentairesDescription = g.CommentairesDescription, CommentairesGeneraux = g.CommentairesGeneraux, Decision = g.Decision,
        Recommandations = g.Recommandations, Grille = g,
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

public sealed class ReferentielsViewModel
{
    public string Domaine { get; init; } = DomaineReferentiel.Psdh;
    public List<ElementReferentiel> Elements { get; init; } = new();
    public List<QuestionGrille> Questions { get; init; } = new();
    public List<Rubrique> Rubriques { get; init; } = new();

    public IEnumerable<ElementReferentiel> Enfants(int? idParent) =>
        Elements.Where(e => e.IdParent == idParent).OrderBy(e => e.Ordre).ThenBy(e => e.Code).ThenBy(e => e.Libelle);
}

public sealed class ReferentielEditViewModel
{
    public int IdReferentiel { get; set; }
    public string Domaine { get; set; } = DomaineReferentiel.Psdh;
    public string Niveau { get; set; } = NiveauReferentiel.Programme;
    [StringLength(30), Display(Name = "Code")]
    public string? Code { get; set; }
    [Required(ErrorMessage = "Le libellé est obligatoire."), StringLength(500), Display(Name = "Libellé")]
    public string Libelle { get; set; } = "";
    [Display(Name = "Niveau supérieur")]
    public int? IdParent { get; set; }
    [StringLength(200), Display(Name = "Ministère concerné (vide = tous les ministères)")]
    public string? Ministere { get; set; }
    [Display(Name = "Ordre d'affichage")]
    public int Ordre { get; set; }
    [Display(Name = "Actif (proposé dans les listes)")]
    public bool Actif { get; set; } = true;

    public List<ElementReferentiel> Parents { get; set; } = new();
    public int NbUtilisations { get; set; }
}

public sealed class QuestionEditViewModel
{
    public int? Numero { get; set; }
    [StringLength(60), Display(Name = "Partie du dossier")]
    public string? Partie { get; set; }
    [Required(ErrorMessage = "Le libellé est obligatoire."), StringLength(400), Display(Name = "Question")]
    public string Libelle { get; set; } = "";
    [Display(Name = "Active (incluse dans les nouvelles grilles)")]
    public bool Actif { get; set; } = true;
}

public sealed class PiecesJointesViewModel
{
    public required DossierProjet Dossier { get; init; }
    /// <summary>Le promoteur peut ajouter / retirer (dossier modifiable).</summary>
    public bool Modifiable { get; init; }
    /// <summary>Dans le formulaire de saisie (sinon : formulaires autonomes sur la fiche).</summary>
    public bool DansFormulaire { get; init; }
}
