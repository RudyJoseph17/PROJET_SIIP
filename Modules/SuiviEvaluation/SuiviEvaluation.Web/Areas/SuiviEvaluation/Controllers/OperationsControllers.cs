using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SuiviEvaluation.Application.Calculs;
using SuiviEvaluation.Application.Contracts;
using SuiviEvaluation.Application.Domain;
using SuiviEvaluation.Application.Workflow;
using SuiviEvaluation.Web.Areas.SuiviEvaluation.Models;
using Shared.Domain.Entities;

namespace SuiviEvaluation.Web.Areas.SuiviEvaluation.Controllers;

/// <summary>
/// Autorisations de paiement : par exercice voté, saisies par le promoteur, validées par l'UEP (aucune analyse de la DIP).
/// Une autorisation validée vaut décaissement. Avertissement si le cumul d'une source dépasse le montant programmé et voté.
/// </summary>
public class AutorisationsController : ModuleControllerBase
{
    public AutorisationsController(ISuiviRepository suivi, UserManager<ApplicationUser> users) : base(suivi, users) { }

    public async Task<IActionResult> Index(int id, string? exercice, int? modifier, bool nouvelle = false, bool soumises = false, CancellationToken ct = default)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        var ex = ExerciceRetenu(d!, exercice);
        var peutSaisir = ReglesSuivi.PeutSaisirOperations(d!.Projet, u);
        SaisieAutorisation? form = null;
        if (modifier is { } idA && d.Autorisations.FirstOrDefault(a => a.IdAutorisation == idA) is { } a
            && ReglesSuivi.PeutModifier(a.PromoteurId, a.EstModifiable, u))
            form = new SaisieAutorisation
            {
                IdAutorisation = a.IdAutorisation, IdDossier = id, Exercice = a.Exercice, Date = a.DateAutorisation,
                Reference = a.Reference, Source = a.Source, Montant = a.Montant, Objet = a.Objet,
            };
        else if (nouvelle && peutSaisir)
            form = new SaisieAutorisation { IdDossier = id, Exercice = ex, Date = DateTime.Today };
        var s = new Synthese(d);
        return View(new OperationsViewModel
        {
            Projet = new ProjetViewModel { Utilisateur = u, Donnees = d, Synthese = s, Exercice = ex },
            Autorisations = d.Autorisations.Where(x => x.Exercice == ex).ToList(),
            FormAutorisation = form, InclureSoumises = soumises, PeutSaisir = peutSaisir,
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Enregistrer(int id, int? idAutorisation, string exercice, DateTime? date, string? reference,
                                                 string? source, decimal? montant, string? objet, bool soumettre, CancellationToken ct)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        if (!ReglesSuivi.PeutSaisirOperations(d!.Projet, u)) return Forbid();
        var saisie = new SaisieAutorisation
        {
            IdAutorisation = idAutorisation, IdDossier = id, Exercice = exercice, Date = date, Reference = reference,
            Source = source, Montant = montant, Objet = objet,
        };
        var avert = source is null || montant is null ? null : new Synthese(d).AvertissementAutorisation(exercice, source, montant.Value, idAutorisation);
        int idSauve = 0;
        var ok = await TenterAsync(async () =>
        {
            idSauve = await Suivi.EnregistrerAutorisationAsync(saisie, Acteur(u), ct);
            if (soumettre) await Suivi.ActionAutorisationAsync(idSauve, ActionSuivi.Soumettre, null, Acteur(u), ct);
        }, soumettre ? "Autorisation soumise à l'UEP." : "Autorisation enregistrée en brouillon.");
        if (ok && avert is not null) TempData["Warning"] = avert;
        if (!ok && idSauve > 0) return RedirectToAction(nameof(Index), new { id, exercice, modifier = idSauve });
        return ok ? RedirectToAction(nameof(Index), new { id, exercice })
                  : RedirectToAction(nameof(Index), new { id, exercice, modifier = idAutorisation, nouvelle = idAutorisation is null });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Action(int idAutorisation, string action, string? commentaire, string? retour, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var a = await Suivi.ObtenirAutorisationAsync(idAutorisation, ct);
        if (a is null) return NotFound();
        var permis = action == ActionSuivi.Soumettre
            ? ReglesSuivi.PeutModifier(a.PromoteurId, a.EstModifiable, u)
            : action is ActionSuivi.UepValider or ActionSuivi.UepComplement && ReglesSuivi.PeutExaminer(a.Statut, a.Ministere, u);
        if (!permis) return Forbid();
        await TenterAsync(() => Suivi.ActionAutorisationAsync(idAutorisation, action, commentaire, Acteur(u), ct), action switch
        {
            ActionSuivi.Soumettre => "Autorisation soumise à l'UEP.",
            ActionSuivi.UepValider => "Autorisation validée : elle vaut décaissement.",
            _ => "Complément demandé au promoteur.",
        });
        return retour == "examen" ? RedirectToAction("AExaminer", "Projets") : RedirectToAction(nameof(Index), new { id = a.IdDossier, exercice = a.Exercice });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int idAutorisation, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var a = await Suivi.ObtenirAutorisationAsync(idAutorisation, ct);
        if (a is null) return NotFound();
        if (a.PromoteurId != u.UserId || a.Statut != StatutSuivi.Brouillon) return Forbid();
        await TenterAsync(() => Suivi.SupprimerAutorisationAsync(idAutorisation, ct), "Brouillon supprimé.");
        return RedirectToAction(nameof(Index), new { id = a.IdDossier, exercice = a.Exercice });
    }
}

/// <summary>
/// Dépenses : par exercice voté, rattachées à une ligne des voies et moyens de la programmation validée, validées par l'UEP.
/// Contrôle bloquant : cumul par source <= décaissements validés. Avertissement : activité au-delà de son coût programmé.
/// </summary>
public class DepensesController : ModuleControllerBase
{
    public DepensesController(ISuiviRepository suivi, UserManager<ApplicationUser> users) : base(suivi, users) { }

    public async Task<IActionResult> Index(int id, string? exercice, int? modifier, bool nouvelle = false, string vue = "act", CancellationToken ct = default)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        var ex = ExerciceRetenu(d!, exercice);
        var peutSaisir = ReglesSuivi.PeutSaisirOperations(d!.Projet, u);
        SaisieDepense? form = null;
        if (modifier is { } idD && d.Depenses.FirstOrDefault(x => x.IdDepense == idD) is { } x
            && ReglesSuivi.PeutModifier(x.PromoteurId, x.EstModifiable, u))
            form = new SaisieDepense
            {
                IdDepense = x.IdDepense, IdDossier = id, Exercice = x.Exercice, Date = x.DateDepense, Reference = x.Reference,
                Description = x.Description, Beneficiaire = x.Beneficiaire, NoActivite = x.NoActivite, Rubrique = x.Rubrique,
                Source = x.Source, Montant = x.Montant,
            };
        else if (nouvelle && peutSaisir)
            form = new SaisieDepense { IdDossier = id, Exercice = ex, Date = DateTime.Today };
        var s = new Synthese(d);
        return View(new OperationsViewModel
        {
            Projet = new ProjetViewModel { Utilisateur = u, Donnees = d, Synthese = s, Exercice = ex },
            Depenses = true,
            ListeDepenses = d.Depenses.Where(y => y.Exercice == ex).ToList(),
            FormDepense = form, Vue = vue is "src" or "art" ? vue : "act", PeutSaisir = peutSaisir,
            Avertissements = form?.Montant is { } mt ? s.AvertissementsDepense(ex, form.NoActivite, form.Rubrique, form.Source, mt, form.IdDepense) : Array.Empty<string>(),
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Enregistrer(int id, int? idDepense, string exercice, DateTime? date, string? reference, string? description,
                                                 string? beneficiaire, string? ligne, string? source, decimal? montant, bool soumettre, CancellationToken ct)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        if (!ReglesSuivi.PeutSaisirOperations(d!.Projet, u)) return Forbid();
        // « ligne » = « activité|article » d'une ligne des voies et moyens de la programmation validée
        int? noActivite = null; string? rubrique = null;
        if (!string.IsNullOrWhiteSpace(ligne) && ligne.Split('|') is [var act, var art] && int.TryParse(act, out var n))
        {
            noActivite = n; rubrique = art;
        }
        var saisie = new SaisieDepense
        {
            IdDepense = idDepense, IdDossier = id, Exercice = exercice, Date = date, Reference = reference, Description = description,
            Beneficiaire = beneficiaire, NoActivite = noActivite, Rubrique = rubrique, Source = source, Montant = montant,
        };
        var avert = montant is null ? Array.Empty<string>() : new Synthese(d).AvertissementsDepense(exercice, noActivite, rubrique, source, montant.Value, idDepense);
        int idSauve = 0;
        var ok = await TenterAsync(async () =>
        {
            idSauve = await Suivi.EnregistrerDepenseAsync(saisie, Acteur(u), ct);
            if (soumettre) await Suivi.ActionDepenseAsync(idSauve, ActionSuivi.Soumettre, null, Acteur(u), ct);
        }, soumettre ? "Dépense soumise à l'UEP." : "Dépense enregistrée en brouillon.");
        if (ok && avert.Count > 0) TempData["Warning"] = "Avertissement : " + string.Join(" ", avert);
        if (!ok && idSauve > 0) return RedirectToAction(nameof(Index), new { id, exercice, modifier = idSauve });
        return ok ? RedirectToAction(nameof(Index), new { id, exercice })
                  : RedirectToAction(nameof(Index), new { id, exercice, modifier = idDepense, nouvelle = idDepense is null });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Action(int idDepense, string action, string? commentaire, string? retour, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var x = await Suivi.ObtenirDepenseAsync(idDepense, ct);
        if (x is null) return NotFound();
        var permis = action == ActionSuivi.Soumettre
            ? ReglesSuivi.PeutModifier(x.PromoteurId, x.EstModifiable, u)
            : action is ActionSuivi.UepValider or ActionSuivi.UepComplement && ReglesSuivi.PeutExaminer(x.Statut, x.Ministere, u);
        if (!permis) return Forbid();
        await TenterAsync(() => Suivi.ActionDepenseAsync(idDepense, action, commentaire, Acteur(u), ct), action switch
        {
            ActionSuivi.Soumettre => "Dépense soumise à l'UEP.",
            ActionSuivi.UepValider => "Dépense validée.",
            _ => "Complément demandé au promoteur.",
        });
        return retour == "examen" ? RedirectToAction("AExaminer", "Projets") : RedirectToAction(nameof(Index), new { id = x.IdDossier, exercice = x.Exercice });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int idDepense, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var x = await Suivi.ObtenirDepenseAsync(idDepense, ct);
        if (x is null) return NotFound();
        if (x.PromoteurId != u.UserId || x.Statut != StatutSuivi.Brouillon) return Forbid();
        await TenterAsync(() => Suivi.SupprimerDepenseAsync(idDepense, ct), "Brouillon supprimé.");
        return RedirectToAction(nameof(Index), new { id = x.IdDossier, exercice = x.Exercice });
    }
}
