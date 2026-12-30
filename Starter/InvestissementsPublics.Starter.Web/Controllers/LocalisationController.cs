using IdentificationProjet.Application.Contracts;
using IdentificationProjet.Application.Domain;
using InvestissementsPublics.Starter.Web.Models.Referentiels;
using InvestissementsPublics.Starter.Web.Securite;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Caching.Memory;
using Shared.Domain.Entities;
using CacheBanque = BanqueProjet.Web.Areas.BanqueProjet.Controllers.ModuleControllerBase;
using CacheIdentification = IdentificationProjet.Web.Areas.IdentificationProjet.Controllers.ModuleControllerBase;

namespace InvestissementsPublics.Starter.Web.Controllers
{
    /// <summary>
    /// Administration > Référentiels > Localisation : découpage territorial (département > arrondissement >
    /// commune > section communale) utilisé par les fiches d'identification et la Banque de projets.
    /// Pas de suppression : un lieu est archivé (plus proposé à la saisie, conservé par les projets déjà
    /// localisés) ou réactivé. Écritures et historique : package Oracle PKG_IP_LIEU.
    /// </summary>
    [AdministrationUniquement]
    [ReferentielNonInstalle(Localisation = true)]
    public class LocalisationController : Controller
    {
        private readonly ILieuRepository _lieux;
        private readonly IMemoryCache _cache;
        private readonly UserManager<ApplicationUser> _users;

        public LocalisationController(ILieuRepository lieux, IMemoryCache cache, UserManager<ApplicationUser> users)
        {
            _lieux = lieux;
            _cache = cache;
            _users = users;
        }

        // GET /Localisation?dep=8&arr=130&com=1102&q=kenscoff
        public async Task<IActionResult> Index(int? dep, int? arr, int? com, string? q, CancellationToken ct)
        {
            var tous = await _lieux.ListerAsync(ct);
            var parId = tous.ToDictionary(l => l.IdLieu);

            // Sélection cohérente : chaque niveau choisi doit appartenir au précédent
            LieuAdmin? Choisir(int? id, string niveau, int? parent) =>
                id is int i && parId.TryGetValue(i, out var l) && l.Niveau == niveau && l.IdParent == parent ? l : null;
            var d = Choisir(dep, NiveauLieu.Departement, null);
            var a = d is null ? null : Choisir(arr, NiveauLieu.Arrondissement, d.IdLieu);
            var c = a is null ? null : Choisir(com, NiveauLieu.Commune, a.IdLieu);

            var vm = new LocalisationIndexViewModel
            {
                Departement = d?.IdLieu, Arrondissement = a?.IdLieu, Commune = c?.IdLieu,
                Chemin = new[] { d, a, c }.Where(x => x is not null).Cast<LieuAdmin>().ToList(),
                Recherche = q,
            };
            var parents = new LieuAdmin?[] { null, d, a, c };
            for (var i = 0; i < NiveauLieu.Tous.Count; i++)
            {
                var niveau = NiveauLieu.Tous[i];
                var parent = parents[i];
                var disponible = i == 0 || parent is not null;
                vm.Colonnes.Add(new LocalisationColonneViewModel
                {
                    Niveau = niveau,
                    IdParent = parent?.IdLieu,
                    Disponible = disponible,
                    ParentArchive = parent is { Actif: false },
                    Selection = i < 3 ? parents[i + 1]?.IdLieu : null,
                    Lieux = disponible
                        ? tous.Where(l => l.Niveau == niveau && l.IdParent == parent?.IdLieu).OrderBy(l => l.Ordre).ThenBy(l => l.Libelle).ToList()
                        : new(),
                });
                vm.Totaux[niveau] = (tous.Count(l => l.Niveau == niveau && l.Actif), tous.Count(l => l.Niveau == niveau && !l.Actif));
            }

            if (!string.IsNullOrWhiteSpace(q) && q.Trim().Length >= 2)
            {
                var cle = SansAccents(q.Trim());
                vm.Resultats = tous.Where(l => SansAccents(l.Libelle).Contains(cle, StringComparison.OrdinalIgnoreCase))
                                   .OrderBy(l => NiveauLieu.Tous.ToList().IndexOf(l.Niveau)).ThenBy(l => l.Libelle)
                                   .Take(30)
                                   .Select(l => Chemin(l, parId))
                                   .ToList();
            }
            return View(vm);
        }

        // GET /Localisation/Creer?niveau=COMMUNE&parent=130
        public async Task<IActionResult> Creer(string niveau, int? parent, CancellationToken ct)
        {
            if (!NiveauLieu.Tous.Contains(niveau)) return NotFound();
            var vm = new LieuFormViewModel { Niveau = niveau, IdParent = parent };
            return View("Lieu", await CompleterAsync(vm, ct));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Creer(LieuFormViewModel vm, CancellationToken ct)
        {
            if (!NiveauLieu.Tous.Contains(vm.Niveau)) return NotFound();
            if (NiveauLieu.Parent(vm.Niveau) is not null && vm.IdParent is null)
                ModelState.AddModelError(nameof(vm.IdParent), "Choisissez le niveau supérieur.");
            if (!ModelState.IsValid) return View("Lieu", await CompleterAsync(vm, ct));
            try
            {
                var id = await _lieux.CreerAsync(vm.Niveau, vm.Libelle, vm.IdParent, vm.Ordre, await ActeurAsync(), ct);
                ViderCache();
                TempData["Success"] = $"{NiveauLieu.Libelle(vm.Niveau)} « {vm.Libelle.Trim()} » ajouté{(vm.Niveau is "COMMUNE" or "SECTION" ? "e" : "")}.";
                return RedirectToAction(nameof(Index), await RouteAsync(id, ct));
            }
            catch (RegleMetierException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Lieu", await CompleterAsync(vm, ct));
            }
        }

        public async Task<IActionResult> Modifier(int id, CancellationToken ct)
        {
            var l = await _lieux.TrouverAsync(id, ct);
            if (l is null) return NotFound();
            var vm = new LieuFormViewModel { Id = id, Niveau = l.Niveau, IdParent = l.IdParent, Libelle = l.Libelle, Ordre = l.Ordre };
            return View("Lieu", await CompleterAsync(vm, ct));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Modifier(int id, LieuFormViewModel vm, CancellationToken ct)
        {
            var l = await _lieux.TrouverAsync(id, ct);
            if (l is null) return NotFound();
            vm.Id = id;
            vm.Niveau = l.Niveau;
            if (NiveauLieu.Parent(vm.Niveau) is not null && vm.IdParent is null)
                ModelState.AddModelError(nameof(vm.IdParent), "Choisissez le niveau supérieur.");
            if (!ModelState.IsValid) return View("Lieu", await CompleterAsync(vm, ct));
            try
            {
                await _lieux.ModifierAsync(id, vm.Libelle, NiveauLieu.Parent(vm.Niveau) is null ? null : vm.IdParent, vm.Ordre, await ActeurAsync(), ct);
                ViderCache();
                TempData["Success"] = "Modifications enregistrées. Les projets déjà localisés conservent leur localisation.";
                return RedirectToAction(nameof(Index), await RouteAsync(id, ct));
            }
            catch (RegleMetierException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Lieu", await CompleterAsync(vm, ct));
            }
        }

        /// <summary>Désactiver (archiver) ou réactiver un lieu.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Statut(int id, bool actif, CancellationToken ct)
        {
            var l = await _lieux.TrouverAsync(id, ct);
            if (l is null) return NotFound();
            try
            {
                await _lieux.ChangerStatutAsync(id, actif, await ActeurAsync(), ct);
                ViderCache();
                TempData["Success"] = actif
                    ? $"« {l.Libelle} » réactivé : il est de nouveau proposé à la saisie."
                    : $"« {l.Libelle} » désactivé (archivé) : il n'est plus proposé à la saisie"
                      + (l.NbEnfants > 0 ? ", ni ses sous-niveaux" : "")
                      + ". Les projets déjà localisés le conservent.";
            }
            catch (RegleMetierException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index), await RouteAsync(id, ct));
        }

        // ================================================================ utilitaires

        private async Task<LieuFormViewModel> CompleterAsync(LieuFormViewModel vm, CancellationToken ct)
        {
            var tous = await _lieux.ListerAsync(ct);
            var parId = tous.ToDictionary(l => l.IdLieu);

            if (vm.Id is int id && parId.TryGetValue(id, out var l))
            {
                vm.Actif = l.Actif;
                vm.NbEnfants = l.NbEnfants;
                vm.NbFiches = l.NbFiches;
                vm.Chemin = Chemin(l, parId);
                vm.Historique = await _lieux.HistoriqueAsync(id, ct);
            }
            else if (vm.IdParent is int p && parId.TryGetValue(p, out var parent))
            {
                vm.Chemin = Chemin(parent, parId);
            }

            var niveauParent = NiveauLieu.Parent(vm.Niveau);
            if (niveauParent is not null)
            {
                // Niveaux supérieurs actifs (plus l'actuel), groupés par leur propre niveau supérieur
                var groupes = new Dictionary<int, SelectListGroup>();
                vm.ParentsDisponibles = tous
                    .Where(x => x.Niveau == niveauParent && (x.Actif || x.IdLieu == vm.IdParent))
                    .Select(x => new { Lieu = x, Groupe = x.IdParent is int g && parId.TryGetValue(g, out var gp) ? gp : null })
                    .OrderBy(x => x.Groupe?.IdParent).ThenBy(x => x.Groupe?.Ordre).ThenBy(x => x.Groupe?.Libelle)
                    .ThenBy(x => x.Lieu.Ordre).ThenBy(x => x.Lieu.Libelle)
                    .Select(x => new SelectListItem
                    {
                        Value = x.Lieu.IdLieu.ToString(),
                        Text = x.Lieu.Libelle + (x.Lieu.Actif ? "" : " (archivé)"),
                        Selected = x.Lieu.IdLieu == vm.IdParent,
                        Group = x.Groupe is null ? null : groupes.TryGetValue(x.Groupe.IdLieu, out var sg) ? sg
                              : groupes[x.Groupe.IdLieu] = new SelectListGroup { Name = string.Join(" › ", Chemin(x.Groupe, parId).Select(c => c.Libelle)) },
                    })
                    .ToList();
            }
            return vm;
        }

        /// <summary>Paramètres de l'écran principal pour afficher la colonne d'un lieu.</summary>
        private async Task<object> RouteAsync(int idLieu, CancellationToken ct)
        {
            var tous = (await _lieux.ListerAsync(ct)).ToDictionary(l => l.IdLieu);
            if (!tous.TryGetValue(idLieu, out var l)) return new { };
            var chemin = Chemin(l, tous);
            // On ouvre le niveau supérieur du lieu (le lieu apparaît dans sa colonne)
            var ids = chemin.Take(chemin.Count - 1).Select(x => (int?)x.IdLieu).ToList();
            return new
            {
                dep = ids.ElementAtOrDefault(0),
                arr = ids.ElementAtOrDefault(1),
                com = ids.ElementAtOrDefault(2),
            };
        }

        private static List<LieuAdmin> Chemin(LieuAdmin l, IReadOnlyDictionary<int, LieuAdmin> parId)
        {
            var chemin = new List<LieuAdmin>();
            for (LieuAdmin? x = l; x is not null; x = x.IdParent is int p && parId.TryGetValue(p, out var px) ? px : null)
            {
                chemin.Insert(0, x);
                if (chemin.Count > 4) break;   // sécurité : jamais plus de 4 niveaux
            }
            return chemin;
        }

        private async Task<Acteur> ActeurAsync()
        {
            var u = await _users.GetUserAsync(User);
            var nom = u is null ? null : $"{u.Prenom} {u.Nom}".Trim();
            return new Acteur(u?.Id ?? _users.GetUserId(User) ?? "", string.IsNullOrWhiteSpace(nom) ? User.Identity?.Name ?? "" : nom);
        }

        /// <summary>Les listes en cascade des modules relisent le référentiel à la prochaine ouverture d'un formulaire.</summary>
        private void ViderCache()
        {
            _cache.Remove(CacheIdentification.CleCacheLieux);
            _cache.Remove(CacheBanque.CleCacheLieux);
        }

        private static string SansAccents(string s)
        {
            var d = s.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(d.Length);
            foreach (var ch in d)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(ch);
            return sb.ToString();
        }
    }
}
