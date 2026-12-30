using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SuiviEvaluation.Application.Calculs;
using SuiviEvaluation.Application.Contracts;
using SuiviEvaluation.Application.Domain;
using SuiviEvaluation.Application.Workflow;
using SuiviEvaluation.Web.Areas.SuiviEvaluation.Models;
using Shared.Domain.Entities;

namespace SuiviEvaluation.Web.Areas.SuiviEvaluation.Controllers;

/// <summary>
/// Index (projets aux programmations validées, menu déroulant de la feuille « liste » de la FIOP),
/// vue détaillée (situation financière, tableaux FIOP), date de démarrage effective, chèques non retrouvés.
/// </summary>
public class ProjetsController : ModuleControllerBase
{
    private readonly ILogger<ProjetsController> _logger;

    public ProjetsController(ISuiviRepository suivi, UserManager<ApplicationUser> users, ILogger<ProjetsController> logger)
        : base(suivi, users) => _logger = logger;

    public async Task<IActionResult> Index(string? q, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var projets = (await Suivi.ListerProjetsAsync(ct)).Where(p => ReglesSuivi.PeutConsulter(p, u)).ToList();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim();
            projets = projets.Where(p => $"{p.CodeDossier} {p.TitreProjet} {p.Ministere} {p.MinistereInstitution}"
                .Contains(t, StringComparison.CurrentCultureIgnoreCase)).ToList();
        }
        var exercices = await Suivi.ListerExercicesAsync(ct);
        var rapports = await Suivi.ListerRapportsAsync(null, ct);
        var lignes = projets.Select(p =>
        {
            var d = new DonneesProjet
            {
                Projet = p,
                Exercices = exercices.Where(e => e.IdDossier == p.IdDossier).ToList(),
                Rapports = rapports.Where(r => r.IdDossier == p.IdDossier).ToList(),
            };
            return new LigneProjetViewModel
            {
                Projet = p,
                Exercices = d.Exercices.Select(e => e.Exercice).ToList(),
                Echeance = new Synthese(d).ProchaineEcheance(),
                PeutSaisirDemarrage = ReglesSuivi.PeutSaisirDemarrage(p, u),
                PeutExaminerDemarrage = ReglesSuivi.PeutExaminerDemarrage(p, u),
            };
        }).ToList();
        return View(new ProjetsIndexViewModel
        {
            Utilisateur = u, Lignes = lignes, Recherche = q,
            NbAExaminer = u.EstUep || u.EstAdmin ? (await ConstruireAExaminer(u, ct)).Total() : 0,
        });
    }

    /// <summary>Menu déroulant de l'index : tableaux de la feuille « liste » de la FIOP (chargés à la demande).</summary>
    public async Task<IActionResult> Liste(int id, CancellationToken ct)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        return PartialView("_BlocListe", new ProjetViewModel { Utilisateur = u, Donnees = d!, Synthese = new Synthese(d!), Exercice = ExerciceRetenu(d!, null) });
    }

    /// <summary>Vue détaillée : situation financière sur plusieurs exercices et tableaux de la FIOP (hors feuille « liste »).</summary>
    public async Task<IActionResult> Details(int id, string? exercice, CancellationToken ct)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        var ex = d!.ExercicesEchus.Contains(exercice ?? "") ? exercice! : ExerciceRetenu(d, null);
        return View(new ProjetViewModel { Utilisateur = u, Donnees = d, Synthese = new Synthese(d), Exercice = ex });
    }

    // ------------------------------------------------------------ Date de démarrage effective

    public async Task<IActionResult> Demarrage(int id, CancellationToken ct)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        if (!ReglesSuivi.PeutSaisirDemarrage(d!.Projet, u)) return Forbid();
        return View(new DemarrageViewModel
        {
            Projet = d.Projet, Date = d.Projet.DateDemarrage, Type = d.Projet.TypeInvestissement ?? "EXECUTION",
            ParAdmin = u.EstAdmin && d.Projet.StatutDemarrage is StatutSuivi.Valide or StatutSuivi.SoumisUep,
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Demarrage(int id, DateTime? date, string? type, CancellationToken ct)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        if (!ReglesSuivi.PeutSaisirDemarrage(d!.Projet, u)) return Forbid();
        if (date is null || string.IsNullOrWhiteSpace(type))
        {
            TempData["Error"] = "La date de démarrage effective et le type d'investissement sont obligatoires.";
            return RedirectToAction(nameof(Demarrage), new { id });
        }
        var admin = u.EstAdmin;
        var ok = await TenterAsync(() => Suivi.SaisirDemarrageAsync(id, date.Value, type, Acteur(u), admin, ct),
            admin && d.Projet.StatutDemarrage == StatutSuivi.Valide ? "Date de démarrage modifiée." : "Date de démarrage soumise à l'UEP.");
        if (ok) _logger.LogInformation("Date de démarrage du dossier {Id} saisie par {User}", id, u.UserId);
        return ok ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Demarrage), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ActionDemarrage(int id, string action, string? commentaire, string? retour, CancellationToken ct)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        if (!ReglesSuivi.PeutExaminerDemarrage(d!.Projet, u) || action is not (ActionSuivi.UepValider or ActionSuivi.UepComplement)) return Forbid();
        await TenterAsync(() => Suivi.ActionDemarrageAsync(id, action, commentaire, Acteur(u), ct),
            action == ActionSuivi.UepValider ? "Date de démarrage effective validée." : "Complément demandé au promoteur.");
        return retour == "examen" ? RedirectToAction(nameof(AExaminer)) : RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------ Chèques non retrouvés (Analyste DSEIP)

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cheque(int id, string exercice, string source, decimal? montant, CancellationToken ct)
    {
        var (_, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        if (!ReglesSuivi.PeutSaisirCheques(u)) return Forbid();
        await TenterAsync(() => Suivi.MajChequeAsync(id, exercice, source, montant ?? 0, Acteur(u), ct), "Chèques non retrouvés enregistrés.");
        return Redirect(Url.Action(nameof(Details), new { id }) + "#situation");
    }

    // ------------------------------------------------------------ À examiner (UEP)

    public async Task<IActionResult> AExaminer(CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstUep && !u.EstAdmin) return Forbid();
        return View(await ConstruireAExaminer(u, ct));
    }

    private async Task<AExaminerViewModel> ConstruireAExaminer(ContexteUtilisateur u, CancellationToken ct)
    {
        var projets = (await Suivi.ListerProjetsAsync(ct)).ToDictionary(p => p.IdDossier);
        var aps = await Suivi.ListerAutorisationsAsync(StatutSuivi.SoumisUep, ct);
        var deps = await Suivi.ListerDepensesAsync(StatutSuivi.SoumisUep, ct);
        var raps = await Suivi.ListerRapportsAsync(null, ct);
        return new AExaminerViewModel
        {
            Utilisateur = u,
            Demarrages = projets.Values.Where(p => ReglesSuivi.PeutExaminerDemarrage(p, u)).ToList(),
            Autorisations = aps.Where(a => ReglesSuivi.PeutExaminer(a.Statut, a.Ministere, u) && projets.ContainsKey(a.IdDossier))
                               .Select(a => (a, projets[a.IdDossier])).ToList(),
            Depenses = deps.Where(x => ReglesSuivi.PeutExaminer(x.Statut, x.Ministere, u) && projets.ContainsKey(x.IdDossier))
                           .Select(x => (x, projets[x.IdDossier])).ToList(),
            Rapports = raps.Where(r => ReglesSuivi.ActionsExamen(r, u).Count > 0).ToList(),
        };
    }
}

internal static class AExaminerExtensions
{
    public static int Total(this AExaminerViewModel m) => m.Demarrages.Count + m.Autorisations.Count + m.Depenses.Count + m.Rapports.Count;
}
