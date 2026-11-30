using System.Text.Json;
using BanqueProjet.Application.Contracts;
using BanqueProjet.Application.Domain;
using BanqueProjet.Application.Workflow;
using BanqueProjet.Web.Areas.BanqueProjet.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Shared.Domain.Entities;

namespace BanqueProjet.Web.Areas.BanqueProjet.Controllers;

/// <summary>
/// Dossier de projet (FIOP + Document définitif DIP) : ouverture sur un projet validé,
/// saisie par le promoteur, circuit promoteur -> UEP -> MPCE (grille), impressions.
/// </summary>
public class DossiersController : ModuleControllerBase
{
    private const long TailleRequeteMax = 6 * LimitesAnnexes.TailleMaxOctets;
    private const string CommandeSupprimerAnnexe = "supprimer-annexe-";

    private readonly IDossierRepository _dossiers;
    private readonly IGrilleRepository _grilles;
    private readonly IReferentielRepository _referentiels;
    private readonly IMemoryCache _cache;
    private readonly ILogger<DossiersController> _logger;

    public DossiersController(IDossierRepository dossiers, IGrilleRepository grilles, IReferentielRepository referentiels,
                              IMemoryCache cache, UserManager<ApplicationUser> users, ILogger<DossiersController> logger) : base(users)
    {
        _dossiers = dossiers;
        _grilles = grilles;
        _referentiels = referentiels;
        _cache = cache;
        _logger = logger;
    }

    // ------------------------------------------------------------------ Liste

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        var tous = await _dossiers.ListerAsync(null, ct);
        var vm = new ListeDossiersViewModel
        {
            Utilisateur = u,
            MesDossiers = tous.Where(d => d.PromoteurId == u.UserId).ToList(),
            ProjetsAOuvrir = (await _dossiers.ListerProjetsEligiblesAsync(u.UserId, ct)).Where(p => p.IdDossier is null).ToList(),
            AExaminer = tous.Where(d => ReglesDossier.ActionsExamen(d, u).Count > 0).ToList(),
            Tous = u.EstMpce ? tous : tous.Where(d => d.PromoteurId != u.UserId && ReglesDossier.PeutConsulter(d, u)
                                                      && d.Statut != StatutDossier.ApprouveeDip).ToList(),
        };
        return View(vm);
    }

    /// <summary>Ouvre le dossier d'un projet dont les études de projet sont validées.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ouvrir(int idFiche, CancellationToken ct)
    {
        var u = await UtilisateurAsync();
        try
        {
            var id = await _dossiers.CreerAsync(idFiche, u.UserId, u.NomAffiche, u.Ministere, ct);
            _logger.LogInformation("Dossier {Id} ouvert sur la fiche {Fiche} par {User}", id, idFiche, u.UserId);
            TempData["Success"] = "Dossier de projet ouvert. Le titre, le ministère, l'objectif général et la localisation sont repris du projet validé.";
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
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDossier.PeutConsulter(d, u)) return Forbid();

        var grilles = await _grilles.ListerAsync(id, ct);
        return View(new DetailsDossierViewModel
        {
            Document = await DocumentAsync(d, ct),
            Utilisateur = u,
            Historique = d.Journal.Where(h => ReglesDossier.VoitEtapesInternesMpce(u) || !ActionDossier.EstInterneMpce(h.Action)).ToList(),
            Grilles = grilles.Where(g => ReglesGrille.PeutConsulter(g, d, u)).ToList(),
            ActionsExamen = ReglesDossier.ActionsExamen(d, u),
            PeutModifier = ReglesDossier.PeutModifier(d, u),
            PeutSoumettre = ReglesDossier.PeutSoumettre(d, u),
            PeutSupprimer = ReglesDossier.PeutSupprimer(d, u),
        });
    }

    /// <summary>Version imprimable du Document définitif (plan du Guide DIP).</summary>
    public async Task<IActionResult> Imprimer(int id, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDossier.PeutConsulter(d, u)) return Forbid();
        return View(await DocumentAsync(d, ct));
    }

    /// <summary>Résumé exécutif imprimable : titre, durée, activités (chronogramme et coûts), cadre logique.</summary>
    public async Task<IActionResult> Resume(int id, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDossier.PeutConsulter(d, u)) return Forbid();
        return View(await DocumentAsync(d, ct));
    }

    public async Task<IActionResult> Annexe(int id, int idAnnexe, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDossier.PeutConsulter(d, u)) return Forbid();
        var a = await _dossiers.LireAnnexeAsync(id, idAnnexe, ct);
        return a is null ? NotFound() : File(a.Contenu, a.TypeMime, a.NomFichier);
    }

    // ---------------------------------------------------------------- Saisie

    [HttpGet]
    public async Task<IActionResult> Edit(int id, string? onglet, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDossier.PeutModifier(d, u))
        {
            TempData["Info"] = "Ce dossier n'est pas modifiable dans son statut actuel.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var vm = new DossierEditViewModel { IdDossier = id, Onglet = onglet };
        await PreparerAsync(vm, d, DossierSaisie.Depuis(d), ct);
        return View(vm);
    }

    /// <summary>
    /// Enregistre le dossier (JSON « Donnees ») et les annexes ; commande = enregistrer | soumettre | supprimer-annexe-{id}.
    /// </summary>
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(TailleRequeteMax)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleRequeteMax, ValueLengthLimit = 4 * 1024 * 1024)]
    public async Task<IActionResult> Edit(int id, DossierEditViewModel model, string? commande, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDossier.PeutModifier(d, u)) return Forbid();
        model.IdDossier = id;

        var saisie = DossierSaisie.Lire(model.Donnees);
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
            var a = await LireAnnexeAsync(f, categorie, model.DescriptionAnnexes, u, ct);
            if (a is not null) nouvelles.Add(a);
        }
        if (d.NbAnnexes + nouvelles.Count > LimitesAnnexes.NombreMax)
            ModelState.AddModelError(string.Empty, $"Un dossier ne peut pas avoir plus de {LimitesAnnexes.NombreMax} pièces jointes.");

        if (!ModelState.IsValid)
        {
            await PreparerAsync(model, d, saisie, ct);
            return View(model);
        }

        try
        {
            await _dossiers.EnregistrerAsync(id, saisie, ct);
            foreach (var a in nouvelles) await _dossiers.AjouterAnnexeAsync(id, a, ct);

            if (commande?.StartsWith(CommandeSupprimerAnnexe, StringComparison.Ordinal) == true
                && int.TryParse(commande[CommandeSupprimerAnnexe.Length..], out var idAnnexe))
                await _dossiers.SupprimerAnnexeAsync(id, idAnnexe, ct);

            if (commande == "soumettre")
            {
                await _dossiers.ChangerStatutAsync(id, ActionDossier.Soumettre, null, u.UserId, u.NomAffiche, ct);
                TempData["Success"] = $"Dossier {d.CodeDossier} soumis pour examen.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var maj = await _dossiers.ObtenirAsync(id, ct);
            TempData["Success"] = $"Dossier enregistré — complété à {maj?.Progression ?? d.Progression} %."
                                  + (nouvelles.Count > 0 ? $" {nouvelles.Count} pièce(s) jointe(s) ajoutée(s)." : "");
            return RedirectToAction(nameof(Edit), new { id, onglet = model.Onglet });
        }
        catch (RegleMetierException ex)
        {
            // L'enregistrement peut avoir réussi si l'erreur vient de la soumission : on recharge
            ModelState.AddModelError(string.Empty, ex.Message);
            var maj = await _dossiers.ObtenirAsync(id, ct) ?? d;
            await PreparerAsync(model, maj, ex.Code == 20003 ? DossierSaisie.Depuis(maj) : saisie, ct);
            return View(model);
        }
    }

    /// <summary>Ajout de pièces jointes depuis la fiche du dossier (dossier modifiable).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(TailleRequeteMax)]
    [RequestFormLimits(MultipartBodyLengthLimit = TailleRequeteMax)]
    public async Task<IActionResult> AjouterPieces(int id, List<IFormFile> nouvellesAnnexes, string? categorieAnnexes,
                                                   string? descriptionAnnexes, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDossier.PeutModifier(d, u)) return Forbid();

        var categorie = Listes.CategoriesAnnexe.Any(c => c.Key == categorieAnnexes) ? categorieAnnexes! : "AUTRE";
        var description = descriptionAnnexes?.Length > 300 ? descriptionAnnexes[..300] : descriptionAnnexes;
        var pieces = new List<NouvelleAnnexe>();
        foreach (var f in nouvellesAnnexes.Where(f => f.Length > 0))
        {
            var a = await LireAnnexeAsync(f, categorie, description, u, ct);
            if (a is not null) pieces.Add(a);
        }
        if (pieces.Count == 0 && ModelState.IsValid) ModelState.AddModelError(string.Empty, "Choisissez au moins un fichier.");
        if (d.NbAnnexes + pieces.Count > LimitesAnnexes.NombreMax)
            ModelState.AddModelError(string.Empty, $"Un dossier ne peut pas avoir plus de {LimitesAnnexes.NombreMax} pièces jointes.");
        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return Redirect(Url.Action(nameof(Details), new { id }) + "#pieces-jointes");
        }
        try
        {
            foreach (var a in pieces) await _dossiers.AjouterAnnexeAsync(id, a, ct);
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
        if (!ReglesDossier.PeutModifier(d, u)) return Forbid();
        try
        {
            await _dossiers.SupprimerAnnexeAsync(id, idAnnexe, ct);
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
        if (!ReglesDossier.PeutSupprimer(d, u)) return Forbid();
        try
        {
            await _dossiers.SupprimerAsync(id, ct);
            TempData["Success"] = $"Dossier {d.CodeDossier} supprimé. Il pourra être rouvert depuis le projet validé.";
            return RedirectToAction(nameof(Index));
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    // -------------------------------------------------------------- Workflow

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Soumettre(int id, CancellationToken ct) => ExecuterAsync(id, ActionDossier.Soumettre, null, ct);

    /// <summary>Examen par l'UEP (approuver et transmettre au MPCE, demander un complément, rejeter).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Examiner(int id, string operation, string? commentaire, CancellationToken ct) =>
        ExecuterAsync(id, operation, commentaire, ct);

    private async Task<IActionResult> ExecuterAsync(int id, string operation, string? commentaire, CancellationToken ct)
    {
        var (d, u) = await ChargerAsync(id, ct);
        if (d is null) return NotFound();
        if (!ReglesDossier.PeutExecuter(d, u, operation))
        {
            TempData["Error"] = "Vous n'êtes pas autorisé à effectuer cette action sur le dossier.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (ActionDossier.CommentaireObligatoire(operation) && string.IsNullOrWhiteSpace(commentaire))
        {
            TempData["Error"] = "Un commentaire est obligatoire pour demander un complément ou rejeter le dossier.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            await _dossiers.ChangerStatutAsync(id, operation, commentaire?.Trim(), u.UserId, u.NomAffiche, ct);
            _logger.LogInformation("Dossier {Id} : {Operation} par {User}", id, operation, u.UserId);
            TempData["Success"] = $"{ActionDossier.Libelle(operation)} — dossier {d.CodeDossier}.";
        }
        catch (RegleMetierException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    // ------------------------------------------------------------ Utilitaires

    private async Task<(DossierProjet? Dossier, ContexteUtilisateur Utilisateur)> ChargerAsync(int id, CancellationToken ct) =>
        (await _dossiers.ObtenirAsync(id, ct), await UtilisateurAsync());

    private async Task<ResponsableProjet> ResponsableAsync(DossierProjet d)
    {
        var user = await Users.FindByIdAsync(d.PromoteurId);
        return user is null
            ? new ResponsableProjet(d.PromoteurNom, null, d.Ministere, null, null)
            : new ResponsableProjet(user.Nom, user.Prenom, user.Ministere, user.Email, user.PhoneNumber);
    }

    private async Task<DocumentViewModel> DocumentAsync(DossierProjet d, CancellationToken ct) => new()
    {
        Dossier = d,
        Responsable = await ResponsableAsync(d),
        Rubriques = await _referentiels.ListerRubriquesAsync(ct),
    };

    /// <summary>Données du formulaire : état initial, référentiels (PSDH, budget, nomenclature, listes) et lieux.</summary>
    private async Task PreparerAsync(DossierEditViewModel vm, DossierProjet d, DossierSaisie etat, CancellationToken ct)
    {
        vm.Dossier = d;
        vm.Responsable = await ResponsableAsync(d);
        vm.EtatJson = etat.VersJson();
        vm.LieuxJson = await LieuxJsonAsync(_referentiels, _cache, ct);

        var refs = await _referentiels.ListerAsync(null, ct);
        var choisis = new[] { etat.IdGrandChantier, etat.IdProgrammePsdh, etat.IdSousProgrammePsdh, etat.IdProgrammeBudg, etat.IdSousProgrammeBudg };
        object Element(ElementReferentiel r) => new { id = r.IdReferentiel, niveau = r.Niveau, libelle = r.LibelleComplet, parent = r.IdParent };
        // Un élément désactivé reste proposé s'il est déjà choisi dans ce dossier
        bool Visible(ElementReferentiel r) => r.Actif || choisis.Contains(r.IdReferentiel);
        var programmesBudg = refs.Where(r => r.Domaine == DomaineReferentiel.Budget && r.Niveau == NiveauReferentiel.Programme && Visible(r)
                                             && (string.IsNullOrWhiteSpace(r.Ministere) || ReglesDossier.MemeMinistere(r.Ministere, d.Ministere)
                                                 || choisis.Contains(r.IdReferentiel)))
                                 .Select(r => r.IdReferentiel).ToHashSet();
        var rubriques = await _referentiels.ListerRubriquesAsync(ct);

        vm.ReferentielsJson = JsonSerializer.Serialize(new
        {
            psdh = refs.Where(r => r.Domaine == DomaineReferentiel.Psdh && Visible(r)).Select(Element),
            budget = refs.Where(r => r.Domaine == DomaineReferentiel.Budget && Visible(r)
                                     && (programmesBudg.Contains(r.IdReferentiel) || (r.IdParent is { } p && programmesBudg.Contains(p))))
                         .Select(Element),
            rubriques = rubriques.Select(r => new { code = r.Code, libelle = r.Libelle, groupe = r.Groupe, codeAffiche = r.CodeAffiche }),
            listes = new
            {
                echelons = Listes.Echelons, categories = Listes.Categories, sourcesRN = Listes.SourcesRn, sourcesRE = Listes.SourcesRe,
                typesFinancement = Listes.TypesFinancement, roles = Listes.Roles, typesOrganisation = Listes.TypesOrganisation,
                portees = Listes.Portees, periodes = Listes.Periodes, naturesMarche = Listes.NaturesMarche,
                modesPassation = Listes.ModesPassation, niveauxCadre = Listes.NiveauxCadre, phases = Listes.Phases,
            },
            resume = new
            {
                objectifGeneral = d.ObjectifGeneral,
            },
        }, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }

    private async Task<NouvelleAnnexe?> LireAnnexeAsync(IFormFile fichier, string categorie, string? description, ContexteUtilisateur u, CancellationToken ct)
    {
        var nom = Path.GetFileName(fichier.FileName);
        var ext = Path.GetExtension(nom);
        if (!LimitesAnnexes.Extensions.TryGetValue(ext, out var mime))
        {
            ModelState.AddModelError(string.Empty, $"« {nom} » : type de fichier non accepté. Formats acceptés : {LimitesAnnexes.Accept}.");
            return null;
        }
        if (fichier.Length > LimitesAnnexes.TailleMaxOctets)
        {
            ModelState.AddModelError(string.Empty, $"« {nom} » dépasse la taille maximale de 20 Mo.");
            return null;
        }
        if (nom.Length > 255)
        {
            ModelState.AddModelError(string.Empty, $"Le nom du fichier « {nom[..40]}… » est trop long.");
            return null;
        }
        using var ms = new MemoryStream((int)fichier.Length);
        await fichier.CopyToAsync(ms, ct);
        return new NouvelleAnnexe(categorie, nom, mime, ms.ToArray(),
                                  string.IsNullOrWhiteSpace(description) ? null : description.Trim(), u.NomAffiche);
    }
}
