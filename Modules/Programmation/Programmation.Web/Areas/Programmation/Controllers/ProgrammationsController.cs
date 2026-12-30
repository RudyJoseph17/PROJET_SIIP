using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Programmation.Application.Contracts;
using Programmation.Application.Domain;
using Programmation.Application.Workflow;
using Programmation.Web.Areas.Programmation.Models;
using Shared.Domain.Entities;

namespace Programmation.Web.Areas.Programmation.Controllers;

/// <summary>
/// Programmation annuelle (Plan d'opération + FIOP 3e partie) : ouverture sur un projet inscrit,
/// saisie par le promoteur, circuit promoteur -> UEP -> MPCE (grille), versions (ajustement au
/// budget voté, modification rectificative), impression.
/// </summary>
public class ProgrammationsController : ModuleControllerBase
{
    private const long TailleRequeteMax = 6 * LimitesAnnexes.TailleMaxOctets;
    private const string CommandeSupprimerAnnexe = "supprimer-annexe-";

    private readonly IProgrammationRepository _programmations;
    private readonly IGrilleRepository _grilles;
    private readonly IBudgetRepository _budget;
    private readonly ILogger<ProgrammationsController> _logger;

    public ProgrammationsController(IProgrammationRepository programmations, IGrilleRepository grilles, IBudgetRepository budget,
                                    UserManager<ApplicationUser> users, ILogger<ProgrammationsController> logger) : base(users)
    {
        _programmations = programmations;
        _grilles = grilles;
        _budget = budget;
        _logger = logger;
    }

    // ------------------------------------------------------------------ Liste

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var toutes = await _programmations.ListerAsync(null, ct);
        var campagnes = await CampagnesOuvertesAsync(ct);
        var vm = new ListeProgrammationsViewModel
        {
            Utilisateur = u,
            MesProgrammations = toutes.Where(p => p.PromoteurId == u.UserId && p.Statut != StatutProgrammation.Archivee).ToList(),
            MesProjets = await _programmations.ListerProjetsAsync(u.UserId, ct),
            AExaminer = toutes.Where(p => ReglesProgrammation.ActionsExamen(p, u).Count > 0).ToList(),
            Autres = toutes.Where(p => p.PromoteurId != u.UserId && p.Statut != StatutProgrammation.Archivee
                                       && ReglesProgrammation.PeutConsulter(p, u)).ToList(),
            Campagnes = campagnes,
            Exercices = ExercicesProposes(campagnes),
        };
        return View(vm);
    }

    /// <summary>Ouvre la programmation d'un projet inscrit pour un exercice.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ouvrir(int idDossier, string exercice, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!Exercice.EstValide(exercice))
        {
            TempData["Error"] = "Choisissez un exercice fiscal valide (ex. 2026-2027).";
            return RedirectToAction(nameof(Index));
        }
        try
        {
            var id = await _programmations.CreerAsync(new NouvelleProgrammation(
                idDossier, exercice, u.UserId, u.NomAffiche, u.Ministere, u.Nom, u.Prenom, u.Courriel, u.Telephone), ct);
            _logger.LogInformation("Programmation {Id} ouverte ({Exercice}) sur le dossier {Dossier} par {User}", id, exercice, idDossier, u.UserId);
            TempData["Success"] = $"Programmation de l'exercice {exercice} ouverte. Le projet, ses activités et ses parties prenantes sont repris du document définitif.";
            return RedirectToAction(nameof(Edit), new { id });
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    // ---------------------------------------------------------- Consultation

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutConsulter(p, u)) return Forbid();

        var campagnes = await CampagnesOuvertesAsync(ct);
        var rectificative = campagnes.Any(c => c.Campagne.Exercice == p.Exercice && c.Campagne.TypeCampagne == TypeCampagne.Rectificative);
        var votes = (await _budget.ListerVotesAsync(p.Exercice, p.IdDossier, ct)).Where(v => ReglesVote.PeutConsulter(v, u)).ToList();
        return View(new DetailsProgrammationViewModel
        {
            Document = await DocumentAsync(p, ct),
            Utilisateur = u,
            Historique = p.Journal.Where(h => ReglesProgrammation.VoitEtapesInternesMpce(u) || !ActionCircuit.EstInterneMpce(h.Action)).ToList(),
            Grilles = (await _grilles.ListerAsync(DomaineGrille.Programmation, id, ct)).Where(g => ReglesGrille.PeutConsulter(g, u)).ToList(),
            Versions = await _programmations.ListerVersionsAsync(p.IdDossier, p.Exercice, ct),
            Votes = votes,
            ActionsExamen = ReglesProgrammation.ActionsExamen(p, u),
            PeutModifier = ReglesProgrammation.PeutModifier(p, u),
            PeutSoumettre = ReglesProgrammation.PeutSoumettre(p, u),
            PeutSupprimer = ReglesProgrammation.PeutSupprimer(p, u),
            PeutAjuster = ReglesProgrammation.PeutAjuster(p, u),
            PeutDemanderModification = ReglesProgrammation.PeutDemanderModification(p, u, rectificative),
            PeutDemanderDecaissement = ReglesProgrammation.PeutDemanderDecaissement(p, u),
            Campagne = campagnes.FirstOrDefault(c => c.Campagne.Exercice == p.Exercice),
        });
    }

    /// <summary>Version imprimable : Plan d'opération et tranche annuelle de la FIOP.</summary>
    public async Task<IActionResult> Imprimer(int id, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutConsulter(p, u)) return Forbid();
        return View(await DocumentAsync(p, ct));
    }

    public async Task<IActionResult> Annexe(int id, int idAnnexe, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutConsulter(p, u)) return Forbid();
        if (p.Annexes.All(a => a.IdAnnexe != idAnnexe)) return NotFound();
        var a = await _programmations.LireAnnexeAsync(idAnnexe, ct);
        return a is null ? NotFound() : File(a.Contenu, a.TypeMime, a.NomFichier);
    }

    // ---------------------------------------------------------------- Saisie

    [HttpGet]
    public async Task<IActionResult> Edit(int id, string? onglet, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutModifier(p, u))
        {
            TempData["Info"] = "Cette programmation n'est pas modifiable dans son statut actuel.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var vm = new ProgrammationEditViewModel { IdProgrammation = id, Onglet = onglet };
        await PreparerAsync(vm, p, ProgrammationSaisie.Depuis(p), ct);
        return View(vm);
    }

    /// <summary>Enregistre la programmation (JSON « Donnees ») et les pièces jointes ;
    /// commande = enregistrer | soumettre | supprimer-annexe-{id}.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(TailleRequeteMax)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleRequeteMax, ValueLengthLimit = 4 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, ProgrammationEditViewModel model, string? commande, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutModifier(p, u)) return Forbid();
        model.IdProgrammation = id;

        var saisie = ProgrammationSaisie.Lire(model.Donnees);
        if (saisie is null)
        {
            TempData["Error"] = "Le formulaire n'a pas pu être lu : rechargez la page et recommencez.";
            return RedirectToAction(nameof(Edit), new { id });
        }
        saisie.Nettoyer();
        foreach (var e in saisie.Erreurs()) ModelState.AddModelError(string.Empty, e);

        var categorie = Listes.CategoriesAnnexe.Any(c => c.Key == model.CategorieAnnexes) ? model.CategorieAnnexes! : "AUTRE";
        var nouvelles = new List<NouvelleAnnexe>();
        foreach (var f in model.NouvellesAnnexes.Where(f => f.Length > 0))
        {
            var a = await LireFichierAsync(f, categorie, model.DescriptionAnnexes, u, ct);
            if (a is not null) nouvelles.Add(a);
        }
        if (p.NbAnnexes + nouvelles.Count > LimitesAnnexes.NombreMax)
            ModelState.AddModelError(string.Empty, $"Une programmation ne peut pas avoir plus de {LimitesAnnexes.NombreMax} pièces jointes.");

        if (!ModelState.IsValid)
        {
            await PreparerAsync(model, p, saisie, ct);
            return View(model);
        }

        try
        {
            await _programmations.EnregistrerAsync(id, saisie, ct);
            foreach (var a in nouvelles) await _programmations.AjouterAnnexeAsync(id, null, a, ct);

            if (commande?.StartsWith(CommandeSupprimerAnnexe, StringComparison.Ordinal) == true
                && int.TryParse(commande[CommandeSupprimerAnnexe.Length..], out var idAnnexe))
                await _programmations.SupprimerAnnexeAsync(id, null, idAnnexe, ct);

            if (commande == "soumettre")
            {
                await _programmations.ChangerStatutAsync(id, ActionCircuit.Soumettre, null, u.UserId, u.NomAffiche, ct);
                TempData["Success"] = $"Programmation {p.CodeProgrammation} soumise pour examen.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var maj = await _programmations.ObtenirAsync(id, ct);
            TempData["Success"] = $"Programmation enregistrée — complétée à {maj?.Progression ?? p.Progression} %."
                                  + (nouvelles.Count > 0 ? $" {nouvelles.Count} pièce(s) jointe(s) ajoutée(s)." : "");
            return RedirectToAction(nameof(Edit), new { id, onglet = model.Onglet });
        }
        catch (RegleMetierException ex)
        {
            // L'enregistrement peut avoir réussi si l'erreur vient de la soumission : on recharge
            ModelState.AddModelError(string.Empty, ex.Message);
            var maj = await _programmations.ObtenirAsync(id, ct) ?? p;
            await PreparerAsync(model, maj, ex.Code is 20003 or 20019 ? ProgrammationSaisie.Depuis(maj) : saisie, ct);
            return View(model);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(TailleRequeteMax)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleRequeteMax)]
    public async Task<IActionResult> AjouterPieces(int id, List<IFormFile> nouvellesAnnexes, string? categorieAnnexes,
                                                   string? descriptionAnnexes, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutModifier(p, u)) return Forbid();
        var categorie = Listes.CategoriesAnnexe.Any(c => c.Key == categorieAnnexes) ? categorieAnnexes! : "AUTRE";
        var pieces = new List<NouvelleAnnexe>();
        foreach (var f in nouvellesAnnexes.Where(f => f.Length > 0))
        {
            var a = await LireFichierAsync(f, categorie, descriptionAnnexes, u, ct);
            if (a is not null) pieces.Add(a);
        }
        if (pieces.Count == 0 && ModelState.IsValid) ModelState.AddModelError(string.Empty, "Choisissez au moins un fichier.");
        if (p.NbAnnexes + pieces.Count > LimitesAnnexes.NombreMax)
            ModelState.AddModelError(string.Empty, $"Une programmation ne peut pas avoir plus de {LimitesAnnexes.NombreMax} pièces jointes.");
        if (!ModelState.IsValid)
        {
            TempData["Error"] = Erreurs();
            return Redirect(Url.Action(nameof(Details), new { id }) + "#pieces-jointes");
        }
        try
        {
            foreach (var a in pieces) await _programmations.AjouterAnnexeAsync(id, null, a, ct);
            TempData["Success"] = $"{pieces.Count} pièce(s) jointe(s) ajoutée(s).";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return Redirect(Url.Action(nameof(Details), new { id }) + "#pieces-jointes");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SupprimerPiece(int id, int idAnnexe, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutModifier(p, u)) return Forbid();
        try
        {
            await _programmations.SupprimerAnnexeAsync(id, null, idAnnexe, ct);
            TempData["Success"] = "Pièce jointe retirée.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return Redirect(Url.Action(nameof(Details), new { id }) + "#pieces-jointes");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int id, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutSupprimer(p, u)) return Forbid();
        try
        {
            await _programmations.SupprimerAsync(id, ct);
            TempData["Success"] = $"Programmation {p.CodeProgrammation} supprimée.";
            return p.IdVersionPrecedente is { } precedente
                ? RedirectToAction(nameof(Details), new { id = precedente })
                : RedirectToAction(nameof(Index));
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // -------------------------------------------------------------- Workflow

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Soumettre(int id, CancellationToken ct) => ExecuterAsync(id, ActionCircuit.Soumettre, null, ct);

    /// <summary>Examen par l'UEP (approuver et transmettre au MPCE, demander un complément, rejeter).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Examiner(int id, string operation, string? commentaire, CancellationToken ct) =>
        ExecuterAsync(id, operation, commentaire, ct);

    /// <summary>« Ajuster » : montants votés différents des montants programmés -> nouvelle version (circuit complet).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Ajuster(int id, string? motif, CancellationToken ct) =>
        NouvelleVersionAsync(id, TypeVersion.Ajustement, motif, ct);

    /// <summary>« Demander une modification » pendant une campagne rectificative -> nouvelle version (circuit complet).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Modifier(int id, string? motif, CancellationToken ct) =>
        NouvelleVersionAsync(id, TypeVersion.Rectificative, motif, ct);

    private async Task<IActionResult> NouvelleVersionAsync(int id, string type, string? motif, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        var campagnes = await CampagnesOuvertesAsync(ct);
        var autorise = type == TypeVersion.Ajustement
            ? ReglesProgrammation.PeutAjuster(p, u)
            : ReglesProgrammation.PeutDemanderModification(p, u,
                campagnes.Any(c => c.Campagne.Exercice == p.Exercice && c.Campagne.TypeCampagne == TypeCampagne.Rectificative));
        if (!autorise)
        {
            TempData["Error"] = type == TypeVersion.Ajustement
                ? "L'ajustement n'est possible que si les montants votés diffèrent des montants programmés."
                : "Une modification n'est possible que pendant une campagne rectificative ouverte.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (string.IsNullOrWhiteSpace(motif))
        {
            TempData["Error"] = "Indiquez le motif de la nouvelle version.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            var nouvelle = await _programmations.NouvelleVersionAsync(id, type, motif.Trim(), u.UserId, u.NomAffiche, ct);
            _logger.LogInformation("Programmation {Id} : nouvelle version {Nouvelle} ({Type}) par {User}", id, nouvelle, type, u.UserId);
            TempData["Success"] = type == TypeVersion.Ajustement
                ? "Nouvelle version créée en brouillon : ajustez les montants, source par source, aux montants votés, puis soumettez-la."
                : "Nouvelle version créée en brouillon : modifiez la programmation puis soumettez-la avant la date limite.";
            return RedirectToAction(nameof(Edit), new { id = nouvelle });
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    private async Task<IActionResult> ExecuterAsync(int id, string operation, string? commentaire, CancellationToken ct)
    {
        var (p, u) = await ChargerAsync(id, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutExecuter(p, u, operation))
        {
            TempData["Error"] = "Vous n'êtes pas autorisé à effectuer cette action sur la programmation.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (ActionCircuit.CommentaireObligatoire(operation) && string.IsNullOrWhiteSpace(commentaire))
        {
            TempData["Error"] = "Un commentaire est obligatoire pour demander un complément ou rejeter la programmation.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            await _programmations.ChangerStatutAsync(id, operation, commentaire?.Trim(), u.UserId, u.NomAffiche, ct);
            _logger.LogInformation("Programmation {Id} : {Operation} par {User}", id, operation, u.UserId);
            TempData["Success"] = $"{ActionCircuit.Libelle(operation)} — programmation {p.CodeProgrammation}.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------ Utilitaires

    private async Task<(ProgrammationAnnuelle? Programmation, ContexteUtilisateur Utilisateur)> ChargerAsync(int id, CancellationToken ct) =>
        (await _programmations.ObtenirAsync(id, ct), await UtilisateurAsync());

    private async Task<DocumentViewModel> DocumentAsync(ProgrammationAnnuelle p, CancellationToken ct) => new()
    {
        Programmation = p,
        Projet = await _programmations.ObtenirProjetAsync(p.IdDossier, ct) ?? new ProjetInscrit { IdDossier = p.IdDossier, CodeDossier = p.CodeDossier },
        Rubriques = await _budget.ListerRubriquesAsync(ct),
    };

    private async Task<List<CompteARebours>> CampagnesOuvertesAsync(CancellationToken ct)
    {
        var maintenant = DateTime.Now;
        return (await _budget.ListerCampagnesAsync(ct)).Where(c => c.EstOuverte)
            .Select(c => new CompteARebours(c, (long)Math.Max(0, (c.DateLimite - maintenant).TotalSeconds)))
            .OrderBy(c => c.Campagne.DateLimite).ToList();
    }

    /// <summary>Exercice en cours, le suivant et ceux des campagnes ouvertes.</summary>
    private static List<string> ExercicesProposes(IEnumerable<CompteARebours> campagnes)
    {
        var enCours = Exercice.EnCours(DateTime.Today);
        var debut = Exercice.Debut(enCours)!.Value;
        return campagnes.Select(c => c.Campagne.Exercice)
            .Concat(new[] { enCours, Exercice.Libelle(debut + 1) })
            .Distinct().OrderBy(e => e).ToList();
    }

    /// <summary>Données du formulaire : état initial, projet (activités, prévisions, parties prenantes), nomenclature, listes.</summary>
    private async Task PreparerAsync(ProgrammationEditViewModel vm, ProgrammationAnnuelle p, ProgrammationSaisie etat, CancellationToken ct)
    {
        var projet = await _programmations.ObtenirProjetAsync(p.IdDossier, ct) ?? new ProjetInscrit();
        vm.Programmation = p;
        vm.Projet = projet;
        vm.Campagne = (await CampagnesOuvertesAsync(ct)).FirstOrDefault(c => c.Campagne.Exercice == p.Exercice);
        vm.EtatJson = etat.VersJson();

        // Cumul déjà programmé (programmations validées des autres exercices), par activité
        var cumul = new Dictionary<int, decimal>();
        var validees = (await _programmations.ListerAsync(null, ct))
            .Where(x => x.IdDossier == p.IdDossier && x.Exercice != p.Exercice && x.Statut == StatutProgrammation.ApprouveeDip);
        foreach (var v in validees)
        {
            var complete = await _programmations.ObtenirAsync(v.IdProgrammation, ct);
            foreach (var a in complete?.Activites ?? new List<ActivitePr>())
                cumul[a.NoActivite] = cumul.GetValueOrDefault(a.NoActivite) + a.Cout;
        }

        var rubriques = await _budget.ListerRubriquesAsync(ct);
        vm.ReferentielsJson = JsonSerializer.Serialize(new
        {
            programmation = new
            {
                code = p.CodeProgrammation, exercice = p.Exercice, annee = p.AnneeProjet, nbExercices = p.NbExercices,
                moisDisponibles = p.MoisDisponibles, dureeProjet = p.DureeProjet, coutProjet = p.CoutProjet,
                cumulValide = p.CumulValide, prevuAnnee = p.PrevuAnnee, premierExercice = p.PremierExercice,
                typeVersion = p.TypeVersion, version = p.NumVersion,
                exerciceDejaValide = p.TypeVersion == TypeVersion.Initiale
                    && (await _programmations.ListerVersionsAsync(p.IdDossier, p.Exercice, ct))
                        .Any(x => x.IdProgrammation != p.IdProgrammation && x.Statut == StatutProgrammation.ApprouveeDip),
                vote = p.TypeVersion == TypeVersion.Ajustement && p.AVoteEnVigueur
                    ? Listes.Sources.ToDictionary(s => s.Code, s => p.Vote(s.Code)) : null,
                annexes = p.Annexes.Select(a => a.Categorie).ToList(),
                bilanSuivi = p.BilanSuiviValide,
            },
            projet = new
            {
                code = projet.CodeDossier, titre = projet.TitreProjet, tutelle = projet.MinistereInstitution ?? projet.Ministere,
                objectifGeneral = projet.ObjectifGeneral,
                activites = projet.Activites.Select(a => new
                {
                    no = a.Ordre, titre = a.Titre, unite = a.Unite, total = a.Total, prevu = a.Annee(p.AnneeProjet),
                    cumul = cumul.GetValueOrDefault(a.Ordre),
                }),
                parties = projet.Parties.Select(x => new { ordre = x.Ordre, role = x.LibelleRole, nom = x.Nom }),
            },
            rubriques = rubriques.Where(r => r.Actif || r.EstGroupe).Select(r => new { code = r.Code, libelle = r.Libelle, groupe = r.Groupe, codeAffiche = r.CodeAffiche }),
            listes = new
            {
                sources = Listes.Sources.Select(s => new { code = s.Code, libelle = s.Libelle, categorie = s.Categorie }),
                typesAgent = Listes.TypesAgent, naturesRisque = Listes.NaturesRisque,
                mois = Listes.Mois, trimestres = Listes.Trimestres,
            },
        }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }
}
