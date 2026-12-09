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
/// Demande de décaissement : une par projet et par exercice, sur le total programmé (= voté).
/// Contrôle bloquant : montants votés en vigueur = montants de la programmation validée.
/// Même circuit que la programmation (promoteur -> UEP -> MPCE, grille).
/// </summary>
public class DecaissementsController : ModuleControllerBase
{
    private const long TailleRequeteMax = 6 * LimitesAnnexes.TailleMaxOctets;

    private readonly IDecaissementRepository _decaissements;
    private readonly IProgrammationRepository _programmations;
    private readonly IGrilleRepository _grilles;
    private readonly ILogger<DecaissementsController> _logger;

    public DecaissementsController(IDecaissementRepository decaissements, IProgrammationRepository programmations, IGrilleRepository grilles,
                                   UserManager<ApplicationUser> users, ILogger<DecaissementsController> logger) : base(users)
    {
        _decaissements = decaissements;
        _programmations = programmations;
        _grilles = grilles;
        _logger = logger;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var toutes = await _decaissements.ListerAsync(ct);
        return View(new ListeDecaissementsViewModel
        {
            Utilisateur = u,
            MesDemandes = toutes.Where(d => d.PromoteurId == u.UserId).ToList(),
            AExaminer = toutes.Where(d => ReglesDecaissement.ActionsExamen(d, u).Count > 0).ToList(),
            Autres = toutes.Where(d => d.PromoteurId != u.UserId && ReglesDecaissement.PeutConsulter(d, u)).ToList(),
        });
    }

    /// <summary>Formule la demande à partir de la programmation validée (bouton visible si voté = programmé).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Creer(int idProgrammation, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var p = await _programmations.ObtenirAsync(idProgrammation, ct);
        if (p is null) return NotFound();
        if (!ReglesProgrammation.PeutDemanderDecaissement(p, u))
        {
            TempData["Error"] = "Aucune demande de décaissement ne peut être formulée tant que les montants votés et programmés (programmation validée) ne sont pas égaux.";
            return RedirectToAction("Details", "Programmations", new { id = idProgrammation });
        }
        try
        {
            var id = await _decaissements.CreerAsync(idProgrammation, u.UserId, u.NomAffiche, ct);
            _logger.LogInformation("Demande de décaissement {Id} ouverte sur la programmation {Prog} par {User}", id, idProgrammation, u.UserId);
            TempData["Success"] = "Demande de décaissement ouverte. Joignez la lettre de demande signée, puis soumettez-la à l'UEP.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction("Details", "Programmations", new { id = idProgrammation });
        }
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDecaissement.PeutConsulter(d, u)) return Forbid();
        var p = await _programmations.ObtenirAsync(d.IdProgrammation, ct);
        if (p is null) return NotFound();
        return View(new DetailsDecaissementViewModel
        {
            Demande = d,
            Programmation = p,
            Utilisateur = u,
            Historique = d.Journal.Where(h => ReglesProgrammation.VoitEtapesInternesMpce(u) || !ActionCircuit.EstInterneMpce(h.Action)).ToList(),
            Grilles = (await _grilles.ListerAsync(DomaineGrille.Decaissement, id, ct)).Where(g => ReglesGrille.PeutConsulter(g, u)).ToList(),
            ActionsExamen = ReglesDecaissement.ActionsExamen(d, u),
            PeutModifier = ReglesDecaissement.PeutModifier(d, u),
            PeutSoumettre = ReglesDecaissement.PeutSoumettre(d, u),
            PeutSupprimer = ReglesDecaissement.PeutSupprimer(d, u),
        });
    }

    public async Task<IActionResult> Annexe(int id, int idAnnexe, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDecaissement.PeutConsulter(d, u)) return Forbid();
        if (d.Annexes.All(a => a.IdAnnexe != idAnnexe)) return NotFound();
        var a = await _programmations.LireAnnexeAsync(idAnnexe, ct);
        return a is null ? NotFound() : File(a.Contenu, a.TypeMime, a.NomFichier);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(TailleRequeteMax)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleRequeteMax)]
    public async Task<IActionResult> AjouterPieces(int id, List<IFormFile> nouvellesAnnexes, string? categorieAnnexes,
                                                   string? descriptionAnnexes, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDecaissement.PeutModifier(d, u)) return Forbid();
        var categorie = Listes.CategoriesAnnexeDecaissement.Any(c => c.Key == categorieAnnexes) ? categorieAnnexes! : "AUTRE";
        var pieces = new List<NouvelleAnnexe>();
        foreach (var f in nouvellesAnnexes.Where(f => f.Length > 0))
        {
            var a = await LireFichierAsync(f, categorie, descriptionAnnexes, u, ct);
            if (a is not null) pieces.Add(a);
        }
        if (pieces.Count == 0 && ModelState.IsValid) ModelState.AddModelError(string.Empty, "Choisissez au moins un fichier.");
        if (d.NbAnnexes + pieces.Count > LimitesAnnexes.NombreMax)
            ModelState.AddModelError(string.Empty, $"Une demande ne peut pas avoir plus de {LimitesAnnexes.NombreMax} pièces jointes.");
        if (!ModelState.IsValid)
        {
            TempData["Error"] = Erreurs();
            return Redirect(Url.Action(nameof(Details), new { id }) + "#pieces-jointes");
        }
        try
        {
            foreach (var a in pieces) await _programmations.AjouterAnnexeAsync(null, id, a, ct);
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
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDecaissement.PeutModifier(d, u)) return Forbid();
        try
        {
            await _programmations.SupprimerAnnexeAsync(null, id, idAnnexe, ct);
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
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDecaissement.PeutSupprimer(d, u)) return Forbid();
        try
        {
            await _decaissements.SupprimerAsync(id, ct);
            TempData["Success"] = $"Demande {d.CodeDecaissement} supprimée.";
            return RedirectToAction("Details", "Programmations", new { id = d.IdProgrammation });
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Soumettre(int id, CancellationToken ct) => ExecuterAsync(id, ActionCircuit.Soumettre, null, ct);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Examiner(int id, string operation, string? commentaire, CancellationToken ct) =>
        ExecuterAsync(id, operation, commentaire, ct);

    private async Task<IActionResult> ExecuterAsync(int id, string operation, string? commentaire, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDecaissement.PeutExecuter(d, u, operation))
        {
            TempData["Error"] = operation == ActionCircuit.Soumettre && ReglesDecaissement.PeutModifier(d, u)
                ? "La demande ne peut pas être soumise : " + string.Join(" ; ", d.ListeManques.Select(m => m.Libelle)) + "."
                : "Vous n'êtes pas autorisé à effectuer cette action sur la demande.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (ActionCircuit.CommentaireObligatoire(operation) && string.IsNullOrWhiteSpace(commentaire))
        {
            TempData["Error"] = "Un commentaire est obligatoire pour demander un complément ou rejeter la demande.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            await _decaissements.ChangerStatutAsync(id, operation, commentaire?.Trim(), u.UserId, u.NomAffiche, ct);
            _logger.LogInformation("Décaissement {Id} : {Operation} par {User}", id, operation, u.UserId);
            TempData["Success"] = $"{ActionCircuit.Libelle(operation)} — demande {d.CodeDecaissement}.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<(Decaissement? Demande, ContexteUtilisateur Utilisateur)> ChargerAsync(int id, CancellationToken ct) =>
        (await _decaissements.ObtenirAsync(id, ct), await UtilisateurAsync());
}
