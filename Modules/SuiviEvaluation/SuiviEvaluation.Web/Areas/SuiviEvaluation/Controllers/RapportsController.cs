using System.Globalization;
using Microsoft.AspNetCore.Http;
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
/// Rapports trimestriels (Guide 7) et bilans annuels (Guide 8) : saisis par le promoteur, approuvés par l'UEP,
/// analysés par la DSEIP (grille). Tableaux pré-remplis par les autorisations et les dépenses validées ;
/// 20 pièces jointes au maximum, relevé de dépenses signé obligatoire.
/// </summary>
public class RapportsController : ModuleControllerBase
{
    private const long TailleRequeteMax = 6 * LimitesAnnexes.TailleMaxOctets;
    private readonly IReleveExcelExporter _releve;
    private readonly ILogger<RapportsController> _logger;

    public RapportsController(ISuiviRepository suivi, UserManager<ApplicationUser> users, IReleveExcelExporter releve,
                              ILogger<RapportsController> logger) : base(suivi, users)
    {
        _releve = releve;
        _logger = logger;
    }

    /// <summary>Rapports d'un projet (avec création) ou, sans projet, tous les rapports visibles.</summary>
    public async Task<IActionResult> Index(int? id, string? type, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        if (id is { } idDossier)
        {
            var (d, _, refus) = await ProjetAsync(idDossier, ct);
            if (refus is not null) return refus;
            return View(new RapportsIndexViewModel
            {
                Utilisateur = u, Donnees = d, Type = type,
                Rapports = d!.Rapports.Where(r => ReglesSuivi.PeutConsulter(r, u)).ToList(),
                PeutCreer = ReglesSuivi.PeutCreerRapport(d.Projet, u),
            });
        }
        var tous = await Suivi.ListerRapportsAsync(null, ct);
        return View(new RapportsIndexViewModel { Utilisateur = u, Rapports = tous.Where(r => ReglesSuivi.PeutConsulter(r, u)).ToList() });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Creer(int id, string type, string exercice, int? trimestre, CancellationToken ct)
    {
        var (d, u, refus) = await ProjetAsync(id, ct);
        if (refus is not null) return refus;
        if (!ReglesSuivi.PeutCreerRapport(d!.Projet, u)) return Forbid();
        var idRapport = 0;
        var ok = await TenterAsync(async () => idRapport = await Suivi.CreerRapportAsync(id, type, exercice,
                                       type == TypeRapport.Trimestriel ? trimestre : null, Acteur(u), ct),
                                   type == TypeRapport.Annuel ? "Bilan annuel créé." : "Rapport trimestriel créé.");
        if (ok) _logger.LogInformation("Rapport {Id} ({Type} {Ex}) créé sur le dossier {Dossier} par {User}", idRapport, type, exercice, id, u.UserId);
        return ok ? RedirectToAction(nameof(Details), new { id = idRapport }) : RedirectToAction(nameof(Index), new { id });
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

    /// <summary>Enregistre la saisie (textes, avancement physique, répartition de la balance) ; « soumettre » enchaîne la soumission.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Enregistrer(int id, IFormCollection form, CancellationToken ct)
    {
        var (vm, refus) = await ChargerAsync(id, ct);
        if (refus is not null) return refus;
        var u = vm!.Projet.Utilisateur;
        var r = vm.Rapport;
        if (!ReglesSuivi.PeutModifier(r, u)) return Forbid();

        var saisie = new SaisieRapport();
        foreach (var s in SectionsRapport.Pour(r.TypeRapport))
            saisie.Textes[s.Cle] = form["t_" + s.Cle].ToString();
        foreach (var p in r.Physique)
            saisie.Physique.Add(new SaisiePhysique
            {
                NoActivite = p.NoActivite,
                Quantite = Nombre(form["q_" + p.NoActivite]),
                Resultats = form["r_" + p.NoActivite], Ecarts = form["e_" + p.NoActivite], Remarques = form["m_" + p.NoActivite],
            });
        if (r.EstAnnuel)
            foreach (var l in vm.Projet.Synthese.Balance(r))
                foreach (var (ex, _) in l.Repartition)
                    saisie.Balance.Add(new SaisieBalance { Source = l.Source.Code, Exercice = ex, Montant = Nombre(form[$"b_{l.Source.Code}_{ex}"]) });

        var soumettre = form["soumettre"] == "1";
        var ok = await TenterAsync(async () =>
        {
            await Suivi.EnregistrerRapportAsync(id, saisie, ct);
            if (soumettre) await Suivi.ActionRapportAsync(id, ActionSuivi.Soumettre, null, Acteur(u), ct);
        }, soumettre ? (r.Statut == StatutSuivi.ACorriger ? "Rapport resoumis à la DSEIP." : "Rapport soumis à l'UEP.") : "Rapport enregistré.");
        if (!ok && soumettre) TempData["Info"] = "La saisie a été enregistrée ; levez les contrôles indiqués avant de soumettre.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Action(int id, string action, string? commentaire, string? retour, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var r = await Suivi.ObtenirRapportAsync(id, ct);
        if (r is null) return NotFound();
        if (!ReglesSuivi.PeutExecuter(r, u, action)) return Forbid();
        await TenterAsync(() => Suivi.ActionRapportAsync(id, action, commentaire, Acteur(u), ct), action switch
        {
            ActionSuivi.Soumettre => r.Statut == StatutSuivi.ACorriger ? "Rapport resoumis à la DSEIP." : "Rapport soumis à l'UEP.",
            ActionSuivi.UepApprouver => "Rapport approuvé et transmis à la DSEIP : la grille d'analyse est créée.",
            _ => "Complément demandé au promoteur.",
        });
        return retour == "examen" ? RedirectToAction("AExaminer", "Projets") : RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int id, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var r = await Suivi.ObtenirRapportAsync(id, ct);
        if (r is null) return NotFound();
        if (!ReglesSuivi.PeutSupprimer(r, u)) return Forbid();
        var ok = await TenterAsync(() => Suivi.SupprimerRapportAsync(id, ct), "Brouillon supprimé.");
        return ok ? RedirectToAction(nameof(Index), new { id = r.IdDossier }) : RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------ Pièces jointes

    public async Task<IActionResult> Annexe(int id, int idAnnexe, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var r = await Suivi.ObtenirRapportAsync(id, ct);
        if (r is null) return NotFound();
        if (!ReglesSuivi.PeutConsulter(r, u)) return Forbid();
        if (r.Annexes.All(a => a.IdAnnexe != idAnnexe)) return NotFound();
        var a = await Suivi.LireAnnexeAsync(idAnnexe, ct);
        return a is null ? NotFound() : File(a.Contenu, a.TypeMime, a.NomFichier);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(TailleRequeteMax)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleRequeteMax)]
    public async Task<IActionResult> AjouterPieces(int id, List<IFormFile> fichiers, string? categorie, string? description, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var r = await Suivi.ObtenirRapportAsync(id, ct);
        if (r is null) return NotFound();
        if (!ReglesSuivi.PeutModifier(r, u)) return Forbid();
        var cat = categorie == CategorieAnnexe.Releve ? CategorieAnnexe.Releve : CategorieAnnexe.Autre;
        var pieces = new List<NouvelleAnnexe>();
        foreach (var f in fichiers.Where(f => f.Length > 0))
        {
            var a = await LireFichierAsync(f, cat, description, u, ct);
            if (a is not null) pieces.Add(a);
        }
        if (pieces.Count == 0 && ModelState.IsValid) ModelState.AddModelError(string.Empty, "Choisissez au moins un fichier.");
        if (r.NbAnnexes + pieces.Count > LimitesAnnexes.NombreMax)
            ModelState.AddModelError(string.Empty, $"Un rapport ne peut pas avoir plus de {LimitesAnnexes.NombreMax} pièces jointes.");
        if (!ModelState.IsValid)
        {
            TempData["Error"] = Erreurs();
            return Redirect(Url.Action(nameof(Details), new { id }) + "#pieces-jointes");
        }
        await TenterAsync(async () => { foreach (var a in pieces) await Suivi.AjouterAnnexeAsync(id, a, ct); },
                          $"{pieces.Count} pièce(s) jointe(s) ajoutée(s).");
        return Redirect(Url.Action(nameof(Details), new { id }) + "#pieces-jointes");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SupprimerPiece(int id, int idAnnexe, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var r = await Suivi.ObtenirRapportAsync(id, ct);
        if (r is null) return NotFound();
        if (!ReglesSuivi.PeutModifier(r, u)) return Forbid();
        await TenterAsync(() => Suivi.SupprimerAnnexeAsync(id, idAnnexe, ct), "Pièce jointe retirée.");
        return Redirect(Url.Action(nameof(Details), new { id }) + "#pieces-jointes");
    }

    /// <summary>Relevé de dépenses pré-rempli (modèle officiel Excel), à faire signer puis à téléverser.</summary>
    public async Task<IActionResult> Releve(int id, CancellationToken ct)
    {
        var (vm, refus) = await ChargerAsync(id, ct);
        if (refus is not null) return refus;
        var r = vm!.Rapport;
        var contenu = _releve.Exporter(vm.Projet.Donnees, r, vm.Projet.Synthese.Releve(r));
        return File(contenu, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Releve_depenses_{r.CodeRapport}.xlsx");
    }

    // ------------------------------------------------------------ Chargement

    private async Task<(RapportViewModel? Vm, IActionResult? Refus)> ChargerAsync(int id, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var r = await Suivi.ObtenirRapportAsync(id, ct);
        if (r is null) return (null, NotFound());
        if (!ReglesSuivi.PeutConsulter(r, u)) return (null, Forbid());
        var d = await Suivi.ChargerProjetAsync(r.IdDossier, ct);
        if (d is null) return (null, NotFound());
        // Le rapport courant (complet) remplace sa version « liste » dans les données du projet
        var i = d.Rapports.FindIndex(x => x.IdRapport == id);
        if (i >= 0) d.Rapports[i] = r;
        var grilles = (await Suivi.ListerGrillesAsync(id, ct)).Where(g => ReglesGrille.PeutConsulter(g, r, u)).OrderByDescending(g => g.Numero).ToList();
        return (new RapportViewModel
        {
            Projet = new ProjetViewModel { Utilisateur = u, Donnees = d, Synthese = new Synthese(d), Exercice = r.Exercice },
            Rapport = r,
            Grilles = grilles,
            Historique = r.Journal.Where(h => ReglesSuivi.VoitEtapesInternes(u) || !ActionSuivi.EstInterneDseip(h.Action)).ToList(),
            ActionsExamen = ReglesSuivi.ActionsExamen(r, u),
            PeutModifier = ReglesSuivi.PeutModifier(r, u),
            PeutSoumettre = ReglesSuivi.PeutSoumettre(r, u),
            PeutSupprimer = ReglesSuivi.PeutSupprimer(r, u),
        }, null);
    }

    private static decimal? Nombre(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var t = s.Replace(" ", "").Replace("\u00a0", "").Replace("\u202f", "").Replace(',', '.');
        return decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;
    }
}
