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
/// Grilles d'analyse du MPCE (programmation et demande de décaissement), même configuration que le module
/// Identification projet : Oui / Non, commentaire obligatoire si Non, décision Validée ou À corriger,
/// circuit Analyste -> Chef de Service -> Directeur.
/// </summary>
public class GrillesController : ModuleControllerBase
{
    private readonly IGrilleRepository _grilles;
    private readonly IProgrammationRepository _programmations;
    private readonly IDecaissementRepository _decaissements;
    private readonly ILogger<GrillesController> _logger;

    public GrillesController(IGrilleRepository grilles, IProgrammationRepository programmations, IDecaissementRepository decaissements,
                             UserManager<ApplicationUser> users, ILogger<GrillesController> logger) : base(users)
    {
        _grilles = grilles;
        _programmations = programmations;
        _decaissements = decaissements;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstMpce) return Forbid();
        var toutes = await _grilles.ListerAsync(null, null, ct);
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
        var (g, u) = await ChargerAsync(id, ct);
        if (g is null) return NotFound();
        if (!ReglesGrille.PeutConsulter(g, u)) return Forbid();
        var journal = u.EstMpce ? await JournalAsync(g, ct) : new List<HistoriquePr>();
        return View(new DetailsGrilleViewModel
        {
            Grille = g, Utilisateur = u,
            // Renvois du Chef de Service / du Directeur pendant la vie de CETTE grille
            Echanges = journal.Where(h => (h.Action == "GRILLE_" + ActionGrille.ChefRenvoyer || h.Action == "GRILLE_" + ActionGrille.DirecteurRenvoyer)
                                          && h.DateAction >= g.DateCreation && (g.DateDirecteur is null || h.DateAction <= g.DateDirecteur)).ToList(),
        });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var (g, u) = await ChargerAsync(id, ct);
        if (g is null) return NotFound();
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
        var (g, u) = await ChargerAsync(id, ct);
        if (g is null) return NotFound();
        if (!ReglesGrille.PeutSaisir(g, u)) return Forbid();
        model.IdGrille = id;
        if (!ModelState.IsValid) return Revoir(model, g);
        try
        {
            await _grilles.EnregistrerAsync(model.VersSaisie(), ct);
            if (commande == "transmettre")
            {
                await _grilles.ExecuterActionAsync(id, ActionGrille.AnalysteTransmettre, null, u.UserId, u.NomAffiche, ct);
                TempData["Success"] = $"Grille n° {g.Numero} ({g.CodeObjet}) transmise au Chef de Service.";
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
        var (g, u) = await ChargerAsync(id, ct);
        if (g is null) return NotFound();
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
            _logger.LogInformation("Grille {Id} ({Code}) : {Operation} par {User}", id, g.CodeObjet, operation, u.UserId);
            TempData["Success"] = operation == ActionGrille.DirecteurApprouver
                ? $"Grille approuvée. {g.CodeObjet} passe au statut « {StatutProgrammation.Libelle(DecisionGrille.StatutResultant(g.Decision), g.EstDecaissement)} »."
                : $"{ActionGrille.Libelle(operation)} — grille n° {g.Numero} ({g.CodeObjet}).";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<List<HistoriquePr>> JournalAsync(GrilleAnalyse g, CancellationToken ct) => g.EstDecaissement
        ? (await _decaissements.ObtenirAsync(g.IdObjet, ct))?.Journal ?? new()
        : (await _programmations.ObtenirAsync(g.IdObjet, ct))?.Journal ?? new();

    private async Task<(GrilleAnalyse? Grille, ContexteUtilisateur Utilisateur)> ChargerAsync(int id, CancellationToken ct) =>
        (await _grilles.ObtenirAsync(id, ct), await UtilisateurAsync());

    private IActionResult Revoir(GrilleEditViewModel model, GrilleAnalyse g)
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
