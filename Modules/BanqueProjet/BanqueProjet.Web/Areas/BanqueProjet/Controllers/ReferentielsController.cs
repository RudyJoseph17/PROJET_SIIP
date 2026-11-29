using BanqueProjet.Application.Contracts;
using BanqueProjet.Application.Domain;
using BanqueProjet.Application.Workflow;
using BanqueProjet.Web.Areas.BanqueProjet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain.Entities;

namespace BanqueProjet.Web.Areas.BanqueProjet.Controllers;

/// <summary>
/// Administration des référentiels du module : PSDH (grand chantier > programme > sous-programme),
/// budgétisation programmatique (programme > sous-programme) et questions de la grille d'analyse.
/// </summary>
[Authorize(Roles = RolesBanque.Administrateurs)]
public class ReferentielsController : ModuleControllerBase
{
    private readonly IReferentielRepository _repo;

    public ReferentielsController(IReferentielRepository repo, UserManager<ApplicationUser> users) : base(users) => _repo = repo;

    /// <summary>onglet = PSDH | BUDGET | QUESTIONS | RUBRIQUES</summary>
    public async Task<IActionResult> Index(string? onglet, CancellationToken ct)
    {
        await UtilisateurAsync();
        onglet = onglet?.ToUpperInvariant() switch
        {
            DomaineReferentiel.Budget => DomaineReferentiel.Budget,
            "QUESTIONS" => "QUESTIONS",
            "RUBRIQUES" => "RUBRIQUES",
            _ => DomaineReferentiel.Psdh,
        };
        ViewData["Onglet"] = onglet;
        return View(new ReferentielsViewModel
        {
            Domaine = onglet,
            Elements = onglet is DomaineReferentiel.Psdh or DomaineReferentiel.Budget ? await _repo.ListerAsync(onglet, ct) : new(),
            Questions = onglet == "QUESTIONS" ? await _repo.ListerQuestionsAsync(ct) : new(),
            Rubriques = onglet == "RUBRIQUES" ? await _repo.ListerRubriquesAsync(ct) : new(),
        });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id, string? domaine, string? niveau, int? parent, CancellationToken ct)
    {
        await UtilisateurAsync();
        ReferentielEditViewModel vm;
        if (id is not null)
        {
            var e = await _repo.ObtenirAsync(id.Value, ct);
            if (e is null) return NotFound();
            vm = new ReferentielEditViewModel
            {
                IdReferentiel = e.IdReferentiel, Domaine = e.Domaine, Niveau = e.Niveau, Code = e.Code, Libelle = e.Libelle,
                IdParent = e.IdParent, Ministere = e.Ministere, Ordre = e.Ordre, Actif = e.Actif, NbUtilisations = e.NbUtilisations,
            };
        }
        else
        {
            var dom = domaine == DomaineReferentiel.Budget ? DomaineReferentiel.Budget : DomaineReferentiel.Psdh;
            var niv = DomaineReferentiel.Niveaux(dom).Contains(niveau ?? "") ? niveau! : DomaineReferentiel.Niveaux(dom)[0];
            vm = new ReferentielEditViewModel { Domaine = dom, Niveau = niv, IdParent = parent, Actif = true };
        }
        await ParentsAsync(vm, ct);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ReferentielEditViewModel vm, CancellationToken ct)
    {
        await UtilisateurAsync();
        if (DomaineReferentiel.NiveauParent(vm.Domaine, vm.Niveau) is not null && vm.IdParent is null)
            ModelState.AddModelError(nameof(vm.IdParent), "Choisissez l'élément de niveau supérieur.");
        if (!ModelState.IsValid)
        {
            await ParentsAsync(vm, ct);
            return View(vm);
        }
        try
        {
            await _repo.EnregistrerAsync(new ElementReferentiel
            {
                IdReferentiel = vm.IdReferentiel, Domaine = vm.Domaine, Niveau = vm.Niveau, Code = vm.Code, Libelle = vm.Libelle,
                IdParent = DomaineReferentiel.NiveauParent(vm.Domaine, vm.Niveau) is null ? null : vm.IdParent,
                Ministere = vm.Domaine == DomaineReferentiel.Budget && vm.Niveau == NiveauReferentiel.Programme ? vm.Ministere : null,
                Ordre = vm.Ordre, Actif = vm.Actif,
            }, ct);
            TempData["Success"] = $"{NiveauReferentiel.Libelle(vm.Niveau)} « {vm.Libelle} » enregistré.";
            return RedirectToAction(nameof(Index), new { onglet = vm.Domaine });
        }
        catch (RegleMetierException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await ParentsAsync(vm, ct);
            return View(vm);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int id, CancellationToken ct)
    {
        var e = await _repo.ObtenirAsync(id, ct);
        if (e is null) return NotFound();
        try
        {
            await _repo.SupprimerAsync(id, ct);
            TempData["Success"] = $"« {e.Libelle} » supprimé.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index), new { onglet = e.Domaine });
    }

    [HttpGet]
    public async Task<IActionResult> Question(int? numero, CancellationToken ct)
    {
        await UtilisateurAsync();
        if (numero is null) return View(new QuestionEditViewModel());
        var q = (await _repo.ListerQuestionsAsync(ct)).FirstOrDefault(x => x.Numero == numero);
        return q is null ? NotFound() : View(new QuestionEditViewModel { Numero = q.Numero, Partie = q.Partie, Libelle = q.Libelle, Actif = q.Actif });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Question(QuestionEditViewModel vm, CancellationToken ct)
    {
        await UtilisateurAsync();
        if (!ModelState.IsValid) return View(vm);
        try
        {
            var n = await _repo.EnregistrerQuestionAsync(
                new QuestionGrille { Numero = vm.Numero ?? 0, Partie = vm.Partie, Libelle = vm.Libelle, Actif = vm.Actif }, vm.Numero is null, ct);
            TempData["Success"] = $"Question n° {n} enregistrée. Elle s'applique aux grilles générées à partir de maintenant.";
            return RedirectToAction(nameof(Index), new { onglet = "QUESTIONS" });
        }
        catch (RegleMetierException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(vm);
        }
    }

    private async Task ParentsAsync(ReferentielEditViewModel vm, CancellationToken ct)
    {
        var niveauParent = DomaineReferentiel.NiveauParent(vm.Domaine, vm.Niveau);
        vm.Parents = niveauParent is null
            ? new()
            : (await _repo.ListerAsync(vm.Domaine, ct)).Where(r => r.Niveau == niveauParent).ToList();
    }
}
