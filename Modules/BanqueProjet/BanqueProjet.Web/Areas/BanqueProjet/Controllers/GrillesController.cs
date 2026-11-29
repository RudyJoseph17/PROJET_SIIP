using BanqueProjet.Application.Contracts;
using BanqueProjet.Application.Domain;
using BanqueProjet.Application.Workflow;
using BanqueProjet.Web.Areas.BanqueProjet.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Shared.Domain.Entities;

namespace BanqueProjet.Web.Areas.BanqueProjet.Controllers;

/// <summary>
/// Grille d'analyse du dossier de projet (MPCE) : saisie par l'analyste, validation par le
/// Chef de Service, approbation par le Directeur. Générée à chaque arrivée du dossier au MPCE.
/// </summary>
public class GrillesController : ModuleControllerBase
{
    private readonly IGrilleRepository _grilles;
    private readonly IDossierRepository _dossiers;
    private readonly IGrilleExcelExporter _excel;
    private readonly ILogger<GrillesController> _logger;

    public GrillesController(IGrilleRepository grilles, IDossierRepository dossiers, IGrilleExcelExporter excel,
                             UserManager<ApplicationUser> users, ILogger<GrillesController> logger) : base(users)
    {
        _grilles = grilles;
        _dossiers = dossiers;
        _excel = excel;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstMpce) return Forbid();
        var toutes = await _grilles.ListerAsync(null, ct);
        var vm = new ListeGrillesViewModel
        {
            ATraiter = toutes.Where(g => ReglesGrille.Actions(g, u).Count > 0).ToList(),
            Approuvees = toutes.Where(g => g.Statut == StatutGrille.Approuvee).OrderByDescending(g => g.DateDirecteur).ToList(),
        };
        vm.EnCours.AddRange(toutes.Where(g => g.Statut != StatutGrille.Approuvee && !vm.ATraiter.Contains(g)));
        return View(vm);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var (g, d, u) = await ChargerAsync(id, ct);
        if (g is null || d is null) return NotFound();
        if (!ReglesGrille.PeutConsulter(g, d, u)) return Forbid();
        return View(new DetailsGrilleViewModel
        {
            Grille = g, Dossier = d, Utilisateur = u,
            // Renvois du Chef de Service / du Directeur pendant la vie de CETTE grille
            Echanges = u.EstMpce
                ? d.Journal.Where(h => (h.Action == "GRILLE_" + ActionGrille.ChefRenvoyer || h.Action == "GRILLE_" + ActionGrille.DirecteurRenvoyer)
                                       && h.DateAction >= g.DateCreation
                                       && (g.DateDirecteur is null || h.DateAction <= g.DateDirecteur)).ToList()
                : new(),
        });
    }

    /// <summary>Grille au format du modèle Excel du MPCE (GRILLE D'ANALYSE DE PROJET DIP / DDP).</summary>
    [HttpGet]
    public async Task<IActionResult> Excel(int id, CancellationToken ct)
    {
        var (g, d, u) = await ChargerAsync(id, ct);
        if (g is null || d is null) return NotFound();
        if (!ReglesGrille.PeutConsulter(g, d, u)) return Forbid();
        return File(_excel.Exporter(g), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Grille_analyse_{g.CodeDossier}_n{g.Numero}.xlsx");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var (g, d, u) = await ChargerAsync(id, ct);
        if (g is null || d is null) return NotFound();
        if (!ReglesGrille.PeutSaisir(g, u))
        {
            TempData["Info"] = "Cette grille n'est pas modifiable : elle a été transmise pour validation.";
            return RedirectToAction(nameof(Details), new { id });
        }
        return View(GrilleEditViewModel.Depuis(g));
    }

    /// <summary>Enregistre la grille ; avec commande = "transmettre", la transmet au Chef de Service.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, GrilleEditViewModel model, string? commande, CancellationToken ct)
    {
        var (g, d, u) = await ChargerAsync(id, ct);
        if (g is null || d is null) return NotFound();
        if (!ReglesGrille.PeutSaisir(g, u)) return Forbid();
        model.IdGrille = id;
        if (!ModelState.IsValid) return Revoir(model, g);

        try
        {
            await _grilles.EnregistrerAsync(model.VersSaisie(), ct);
            if (commande == "transmettre")
            {
                await _grilles.ExecuterActionAsync(id, ActionGrille.AnalysteTransmettre, null, u.UserId, u.NomAffiche, ct);
                TempData["Success"] = $"Grille n° {g.Numero} du dossier {g.CodeDossier} transmise au Chef de Service.";
                return RedirectToAction(nameof(Details), new { id });
            }
            TempData["Success"] = "Grille enregistrée.";
            return RedirectToAction(nameof(Edit), new { id });
        }
        catch (RegleMetierException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Revoir(model, await _grilles.ObtenirAsync(id, ct) ?? g);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Traiter(int id, string operation, string? commentaire, CancellationToken ct)
    {
        var (g, d, u) = await ChargerAsync(id, ct);
        if (g is null || d is null) return NotFound();
        if (operation == ActionGrille.AnalysteTransmettre || !ReglesGrille.Actions(g, u).Contains(operation))
        {
            TempData["Error"] = "Vous n'êtes pas autorisé à effectuer cette action sur la grille.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (ActionGrille.CommentaireObligatoire(operation) && string.IsNullOrWhiteSpace(commentaire))
        {
            TempData["Error"] = "Un commentaire est obligatoire pour renvoyer la grille à l'analyste.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            await _grilles.ExecuterActionAsync(id, operation, commentaire?.Trim(), u.UserId, u.NomAffiche, ct);
            _logger.LogInformation("Grille {Id} ({Code}) : {Operation} par {User}", id, g.CodeDossier, operation, u.UserId);
            TempData["Success"] = operation == ActionGrille.DirecteurApprouver
                ? $"Grille approuvée. Le dossier {g.CodeDossier} passe au statut « {StatutDossier.Libelle(DecisionGrille.StatutResultant(g.Decision))} »."
                : $"{ActionGrille.Libelle(operation)} — grille n° {g.Numero} du dossier {g.CodeDossier}.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<(GrilleDossier? Grille, DossierProjet? Dossier, ContexteUtilisateur Utilisateur)> ChargerAsync(int id, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var g = await _grilles.ObtenirAsync(id, ct);
        var d = g is null ? null : await _dossiers.ObtenirAsync(g.IdDossier, ct);
        return (g, d, u);
    }

    private IActionResult Revoir(GrilleEditViewModel model, GrilleDossier g)
    {
        model.Grille = g;
        foreach (var r in model.Reponses)
        {
            var origine = g.Reponses.FirstOrDefault(x => x.Numero == r.Numero);
            r.Question ??= origine?.Question;
            r.Partie ??= origine?.Partie;
        }
        return View(nameof(Edit), model);
    }
}
