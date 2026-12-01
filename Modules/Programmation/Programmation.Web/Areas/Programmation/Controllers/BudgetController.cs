using System.Globalization;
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
/// DIP : campagnes de programmation (date limite et compte à rebours, Directeur de la DIP) et
/// montants votés (saisie par le Chef de Service DIP, approbation par le Directeur DIP).
/// </summary>
public class BudgetController : ModuleControllerBase
{
    private readonly IBudgetRepository _budget;
    private readonly IProgrammationRepository _programmations;
    private readonly ILogger<BudgetController> _logger;

    public BudgetController(IBudgetRepository budget, IProgrammationRepository programmations,
                            UserManager<ApplicationUser> users, ILogger<BudgetController> logger) : base(users)
    {
        _budget = budget;
        _programmations = programmations;
        _logger = logger;
    }

    // -------------------------------------------------------------- Campagnes

    public async Task<IActionResult> Campagnes(CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstMpce) return Forbid();
        var campagnes = await _budget.ListerCampagnesAsync(ct);
        var maintenant = DateTime.Now;
        var debut = Exercice.Debut(Exercice.EnCours(DateTime.Today))!.Value;
        return View(new CampagnesViewModel
        {
            Utilisateur = u,
            Campagnes = campagnes,
            Ouvertes = campagnes.Where(c => c.EstOuverte)
                                .Select(c => new CompteARebours(c, (long)Math.Max(0, (c.DateLimite - maintenant).TotalSeconds))).ToList(),
            Exercices = Enumerable.Range(debut - 1, 4).Select(Exercice.Libelle).ToList(),
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OuvrirCampagne(string exercice, string type, string? libelle, string? dateLimite, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!ReglesCampagne.PeutGerer(u)) return Forbid();
        if (!TryDate(dateLimite, out var limite))
        {
            TempData["Error"] = "Date limite non valide.";
            return RedirectToAction(nameof(Campagnes));
        }
        try
        {
            await _budget.OuvrirCampagneAsync(exercice, type == TypeCampagne.Rectificative ? TypeCampagne.Rectificative : TypeCampagne.Initiale,
                                              libelle, limite, u.UserId, u.NomAffiche, ct);
            _logger.LogInformation("Campagne {Type} {Exercice} ouverte jusqu'au {Limite} par {User}", type, exercice, limite, u.UserId);
            TempData["Success"] = $"Campagne de programmation {exercice} ouverte jusqu'au {limite:dd/MM/yyyy HH:mm}.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Campagnes));
    }

    /// <summary>Prolonge la date limite (ou rouvre une campagne close).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ModifierEcheance(int id, string? dateLimite, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!ReglesCampagne.PeutGerer(u)) return Forbid();
        if (!TryDate(dateLimite, out var limite))
        {
            TempData["Error"] = "Date limite non valide.";
            return RedirectToAction(nameof(Campagnes));
        }
        try
        {
            await _budget.ModifierEcheanceAsync(id, limite, ct);
            TempData["Success"] = $"Nouvelle date limite : {limite:dd/MM/yyyy HH:mm}.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Campagnes));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CloreCampagne(int id, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!ReglesCampagne.PeutGerer(u)) return Forbid();
        try
        {
            await _budget.CloreCampagneAsync(id, ct);
            TempData["Success"] = "Campagne close : les nouvelles soumissions sont bloquées.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Campagnes));
    }

    // -------------------------------------------------------------- Votes

    /// <summary>Programmations validées d'un exercice et leurs montants votés.</summary>
    public async Task<IActionResult> Votes(string? exercice, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstMpce) return Forbid();
        var ex = Exercice.EstValide(exercice) ? exercice! : Exercice.EnCours(DateTime.Today);
        var programmations = (await _programmations.ListerAsync(null, ct)).Where(p => p.Statut == StatutProgrammation.ApprouveeDip).ToList();
        var votes = await _budget.ListerVotesAsync(ex, null, ct);
        var debut = Exercice.Debut(Exercice.EnCours(DateTime.Today))!.Value;
        return View(new VotesViewModel
        {
            Utilisateur = u,
            Exercice = ex,
            Exercices = programmations.Select(p => p.Exercice).Concat(Enumerable.Range(debut - 1, 3).Select(Exercice.Libelle))
                                      .Distinct().OrderByDescending(e => e).ToList(),
            Lignes = programmations.Where(p => p.Exercice == ex).OrderBy(p => p.TitreProjet)
                .Select(p => new LigneVote(p,
                    votes.FirstOrDefault(v => v.IdDossier == p.IdDossier && v.Statut is StatutVote.Brouillon or StatutVote.AApprouver),
                    votes.FirstOrDefault(v => v.IdDossier == p.IdDossier && v.Statut == StatutVote.Approuve)))
                .ToList(),
            AApprouver = votes.Where(v => ReglesVote.PeutApprouver(v, u)).ToList(),
        });
    }

    [HttpGet]
    public async Task<IActionResult> Saisir(int idProgrammation, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstMpce) return Forbid();
        var vm = new SaisieVoteViewModel { IdProgrammation = idProgrammation };
        if (!await PreparerAsync(vm, ct)) return NotFound();
        var source = vm.EnPreparation is { } prep ? (Func<string, decimal>)prep.Source : vm.Programmation!.Source;
        vm.CodePip = vm.EnPreparation?.CodePip ?? vm.Programmation!.CodePip;
        vm.ReferenceLoi = vm.EnPreparation?.ReferenceLoi;
        vm.Montants = Listes.Sources.ToDictionary(s => s.Code, s => (decimal?)source(s.Code));
        return View(vm);
    }

    /// <summary>Enregistre la saisie ; commande = enregistrer | soumettre (au Directeur) | supprimer.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Saisir(SaisieVoteViewModel model, string? commande, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!ReglesVote.PeutSaisir(u)) return Forbid();
        if (!await PreparerAsync(model, ct)) return NotFound();
        var p = model.Programmation!;
        if (model.EnPreparation is { } enCours && !ReglesVote.PeutModifier(enCours, u))
        {
            TempData["Error"] = "Les montants votés de ce projet sont en attente d'approbation par le Directeur.";
            return RedirectToAction(nameof(Saisir), new { model.IdProgrammation });
        }
        try
        {
            if (commande == "supprimer" && model.EnPreparation is { } aSupprimer)
            {
                await _budget.SupprimerVoteAsync(aSupprimer.IdVote, ct);
                TempData["Success"] = "Saisie supprimée.";
                return RedirectToAction(nameof(Votes), new { exercice = p.Exercice });
            }
            if (!ModelState.IsValid) return View(model);
            var id = await _budget.EnregistrerVoteAsync(new SaisieVote
            {
                IdDossier = p.IdDossier, Exercice = p.Exercice, CodePip = model.CodePip, ReferenceLoi = model.ReferenceLoi,
                Montants = Listes.Sources.ToDictionary(s => s.Code, s => model.Montants.GetValueOrDefault(s.Code) ?? 0),
            }, u.UserId, u.NomAffiche, ct);
            if (commande == "soumettre")
            {
                await _budget.ActionVoteAsync(id, ActionVote.Soumettre, null, u.UserId, u.NomAffiche, ct);
                TempData["Success"] = $"Montants votés de {p.CodeDossier} transmis au Directeur de la DIP pour approbation.";
                return RedirectToAction(nameof(Votes), new { exercice = p.Exercice });
            }
            TempData["Success"] = "Saisie enregistrée.";
            return RedirectToAction(nameof(Saisir), new { model.IdProgrammation });
        }
        catch (RegleMetierException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    /// <summary>Directeur DIP : approuver (le vote devient en vigueur, visible des UEP) ou renvoyer au Chef de Service.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TraiterVote(int id, string operation, string? commentaire, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var v = await _budget.ObtenirVoteAsync(id, ct);
        if (v is null) return NotFound();
        if (!ReglesVote.PeutApprouver(v, u) || operation is not (ActionVote.Approuver or ActionVote.Renvoyer))
        {
            TempData["Error"] = "Vous n'êtes pas autorisé à approuver cette saisie (séparation des tâches : la saisie doit être approuvée par un autre utilisateur).";
            return RedirectToAction(nameof(Votes), new { exercice = v.Exercice });
        }
        if (operation == ActionVote.Renvoyer && string.IsNullOrWhiteSpace(commentaire))
        {
            TempData["Error"] = "Un commentaire est obligatoire pour renvoyer la saisie au Chef de Service.";
            return RedirectToAction(nameof(Votes), new { exercice = v.Exercice });
        }
        try
        {
            await _budget.ActionVoteAsync(id, operation, commentaire?.Trim(), u.UserId, u.NomAffiche, ct);
            _logger.LogInformation("Vote {Id} ({Dossier}, {Exercice}) : {Operation} par {User}", id, v.CodeDossier, v.Exercice, operation, u.UserId);
            TempData["Success"] = operation == ActionVote.Approuver
                ? $"Montants votés de {v.CodeDossier} approuvés : ils sont en vigueur et visibles de l'UEP et du promoteur."
                : $"Saisie de {v.CodeDossier} renvoyée au Chef de Service.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Votes), new { exercice = v.Exercice });
    }

    private async Task<bool> PreparerAsync(SaisieVoteViewModel vm, CancellationToken ct)
    {
        var p = await _programmations.ObtenirAsync(vm.IdProgrammation, ct);
        if (p is null || p.Statut != StatutProgrammation.ApprouveeDip) return false;
        var votes = await _budget.ListerVotesAsync(p.Exercice, p.IdDossier, ct);
        vm.Programmation = p;
        vm.EnVigueur = votes.FirstOrDefault(v => v.Statut == StatutVote.Approuve);
        vm.EnPreparation = votes.FirstOrDefault(v => v.Statut is StatutVote.Brouillon or StatutVote.AApprouver);
        vm.Historique = votes;
        return true;
    }

    private static bool TryDate(string? texte, out DateTime date) =>
        DateTime.TryParseExact(texte, new[] { "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd" },
                               CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}

/// <summary>Administration des critères des grilles (rôles Admin et Gestionnaire système).</summary>
public class ReferentielsController : ModuleControllerBase
{
    private readonly IBudgetRepository _budget;

    public ReferentielsController(IBudgetRepository budget, UserManager<ApplicationUser> users) : base(users) => _budget = budget;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstAdministrateurReferentiels) return Forbid();
        return View(await _budget.ListerQuestionsAsync(null, ct));
    }

    [HttpGet]
    public async Task<IActionResult> Critere(string domaine, int? numero, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstAdministrateurReferentiels) return Forbid();
        domaine = domaine == DomaineGrille.Decaissement ? DomaineGrille.Decaissement : DomaineGrille.Programmation;
        if (numero is null) return View(new QuestionEditViewModel { Domaine = domaine });
        var q = (await _budget.ListerQuestionsAsync(domaine, ct)).FirstOrDefault(x => x.Numero == numero);
        if (q is null) return NotFound();
        return View(new QuestionEditViewModel
        {
            Domaine = q.Domaine, Numero = q.Numero, Partie = q.Partie, Libelle = q.Libelle, Origine = q.Origine, Actif = q.Actif,
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Critere(QuestionEditViewModel model, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstAdministrateurReferentiels) return Forbid();
        if (!ModelState.IsValid) return View(model);
        try
        {
            var numero = await _budget.EnregistrerQuestionAsync(new QuestionGrille
            {
                Domaine = model.Domaine == DomaineGrille.Decaissement ? DomaineGrille.Decaissement : DomaineGrille.Programmation,
                Numero = model.Numero ?? 0, Partie = model.Partie, Libelle = model.Libelle, Origine = model.Origine, Actif = model.Actif,
            }, model.Numero is null, ct);
            TempData["Success"] = $"Critère {numero} enregistré. Il s'applique aux grilles générées à partir de maintenant.";
            return RedirectToAction(nameof(Index));
        }
        catch (RegleMetierException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }
}
