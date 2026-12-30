using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using SuiviEvaluation.Application.Contracts;
using SuiviEvaluation.Application.Domain;
using SuiviEvaluation.Application.Workflow;
using SuiviEvaluation.Web.Areas.SuiviEvaluation.Models;
using Shared.Domain.Entities;

namespace SuiviEvaluation.Web.Areas.SuiviEvaluation.Controllers;

/// <summary>
/// Grille de la DSEIP (canevas « Rapport de suivi et d'analyse de dossiers de projet », sans les dates d'élaboration) :
/// Analyste DSEIP -> Chef de Service SESPIP (analyse vue) -> Directeur DSEIP (approbation) ; la décision s'applique au rapport.
/// </summary>
public class GrillesController : ModuleControllerBase
{
    private readonly ICompositeViewEngine _vues;

    public GrillesController(ISuiviRepository suivi, UserManager<ApplicationUser> users, ICompositeViewEngine vues) : base(suivi, users) => _vues = vues;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (!u.EstMpce) return Forbid();
        var grilles = await Suivi.ListerGrillesAsync(null, ct);
        return View(new GrillesIndexViewModel
        {
            Utilisateur = u,
            AFaire = grilles.Where(g => ReglesGrille.Actions(g, u).Count > 0).ToList(),
            Autres = grilles.Where(g => ReglesGrille.Actions(g, u).Count == 0).ToList(),
        });
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var (vm, refus) = await ChargerAsync(id, ct);
        return refus ?? View(vm);
    }

    public async Task<IActionResult> Imprimer(int id, CancellationToken ct)
    {
        var (vm, refus) = await ChargerAsync(id, ct);
        return refus ?? View(vm);
    }

    /// <summary>Export Word (document HTML ouvert par Word) du canevas rempli.</summary>
    public async Task<IActionResult> Word(int id, CancellationToken ct)
    {
        var (vm, refus) = await ChargerAsync(id, ct);
        if (refus is not null) return refus;
        var html = await RendreAsync("_DocumentGrille", vm!);
        var contenu = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(
            "<html xmlns:o=\"urn:schemas-microsoft-com:office:office\" xmlns:w=\"urn:schemas-microsoft-com:office:word\">"
            + "<head><meta charset=\"utf-8\"><title>Rapport de suivi et d'analyse</title>"
            + "<style>body{font-family:'Times New Roman';font-size:12pt} h1,h2{text-align:center} h2{font-size:13pt} "
            + "h3{font-size:12pt;margin-top:14pt} .formule{border:1px solid #999;padding:4pt;margin:4pt 0} .visa td{padding:14pt 8pt}</style>"
            + "</head><body>" + html + "</body></html>")).ToArray();
        return File(contenu, "application/msword", $"Rapport_suivi_analyse_{vm!.Rapport.CodeRapport}_grille{vm.Grille.Numero}.doc");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Enregistrer(int id, string? reference, string? historique, int? formule, List<string>? docsAdmin,
                                                 string? analyseAdmin, List<string>? docsReporting, string? analyseReporting,
                                                 string? conclusion, string? recommandations, string? decision, string? suite, CancellationToken ct)
    {
        var (vm, refus) = await ChargerAsync(id, ct);
        if (refus is not null) return refus;
        if (!vm!.PeutSaisir) return Forbid();
        var u = vm.Utilisateur;
        var ok = await TenterAsync(async () =>
        {
            await Suivi.EnregistrerGrilleAsync(new SaisieGrille
            {
                IdGrille = id, Reference = reference, Historique = historique, Formule = formule,
                DocsAdmin = Filtrer(docsAdmin, DocumentsGrille.Administratifs), AnalyseAdmin = analyseAdmin,
                DocsReporting = Filtrer(docsReporting, DocumentsGrille.Reporting), AnalyseReporting = analyseReporting,
                Conclusion = conclusion, Recommandations = recommandations,
                Decision = decision is DecisionGrille.Valide or DecisionGrille.ACorriger ? decision : null,
            }, ct);
            if (suite == ActionGrille.AnalysteTransmettre)
                await Suivi.ActionGrilleAsync(id, ActionGrille.AnalysteTransmettre, null, Acteur(u), ct);
        }, suite == ActionGrille.AnalysteTransmettre ? "Grille transmise au Chef de Service SESPIP." : "Grille enregistrée.");
        if (!ok && suite is not null) TempData["Info"] = "La saisie a été enregistrée ; complétez la grille avant de la transmettre.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Action(int id, string action, string? commentaire, CancellationToken ct)
    {
        var (vm, refus) = await ChargerAsync(id, ct);
        if (refus is not null) return refus;
        if (!vm!.Actions.Contains(action)) return Forbid();
        if (ActionGrille.CommentaireObligatoire(action) && string.IsNullOrWhiteSpace(commentaire))
        {
            TempData["Error"] = "Un commentaire est obligatoire pour renvoyer la grille à l'analyste.";
            return RedirectToAction(nameof(Details), new { id });
        }
        await TenterAsync(() => Suivi.ActionGrilleAsync(id, action, commentaire, Acteur(vm.Utilisateur), ct), action switch
        {
            ActionGrille.AnalysteTransmettre => "Grille transmise au Chef de Service SESPIP.",
            ActionGrille.ChefValider => "Analyse vue : grille transmise à la Direction.",
            ActionGrille.DirecteurApprouver => vm.Grille.Decision == DecisionGrille.Valide
                ? "Grille approuvée : le rapport est validé." : "Grille approuvée : le rapport est renvoyé au promoteur pour correction.",
            _ => "Grille renvoyée à l'analyste.",
        });
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<(GrilleViewModel? Vm, IActionResult? Refus)> ChargerAsync(int id, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var g = await Suivi.ObtenirGrilleAsync(id, ct);
        if (g is null) return (null, NotFound());
        var r = await Suivi.ObtenirRapportAsync(g.IdRapport, ct);
        if (r is null) return (null, NotFound());
        if (!ReglesGrille.PeutConsulter(g, r, u)) return (null, Forbid());
        var toutes = await Suivi.ListerGrillesAsync(g.IdRapport, ct);
        return (new GrilleViewModel
        {
            Utilisateur = u, Grille = g, Rapport = r,
            Precedentes = toutes.Where(x => x.Numero < g.Numero).OrderByDescending(x => x.Numero).ToList(),
            Actions = r.Statut == StatutSuivi.TransmisDseip ? ReglesGrille.Actions(g, u) : Array.Empty<string>(),
            PeutSaisir = r.Statut == StatutSuivi.TransmisDseip && ReglesGrille.PeutSaisir(g, u),
            Historique = r.Journal.Where(h => ReglesSuivi.VoitEtapesInternes(u) || !ActionSuivi.EstInterneDseip(h.Action)).ToList(),
        }, null);
    }

    private static IReadOnlyList<string> Filtrer(List<string>? codes, IReadOnlyList<(string Code, string Libelle)> liste) =>
        (codes ?? new()).Where(c => liste.Any(l => l.Code == c)).Distinct().ToList();

    private async Task<string> RendreAsync(string vue, object modele)
    {
        var resultat = _vues.FindView(ControllerContext, vue, isMainPage: false);
        if (!resultat.Success) throw new InvalidOperationException($"Vue {vue} introuvable.");
        await using var sw = new StringWriter();
        var donnees = new ViewDataDictionary(ViewData) { Model = modele };
        var ctx = new ViewContext(ControllerContext, resultat.View, donnees, TempData, sw, new HtmlHelperOptions());
        await resultat.View.RenderAsync(ctx);
        return sw.ToString();
    }
}
