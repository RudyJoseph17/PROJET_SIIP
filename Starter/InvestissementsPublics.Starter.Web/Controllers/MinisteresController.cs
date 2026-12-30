using InvestissementsPublics.Starter.Web.Models.Referentiels;
using InvestissementsPublics.Starter.Web.Securite;
using InvestissementsPublics.Starter.Web.Service;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Infrastructure;

namespace InvestissementsPublics.Starter.Web.Controllers
{
    /// <summary>
    /// Administration > Référentiels > Ministères et entités : listes proposées à l'enregistrement des
    /// utilisateurs. Pas de suppression : un élément est désactivé (archivé) puis éventuellement réactivé.
    /// Les comptes gardent le nom recopié à l'enregistrement ; chaque modification est historisée.
    /// </summary>
    [AdministrationUniquement]
    [ReferentielNonInstalle]
    public class MinisteresController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;
        private readonly IImportOrganismes _import;

        public MinisteresController(ApplicationDbContext db, UserManager<ApplicationUser> users, IImportOrganismes import)
        {
            _import = import;
            _db = db;
            _users = users;
        }

        // GET /Ministeres?id=3&archives=true
        public async Task<IActionResult> Index(int? id, bool archives = false, CancellationToken ct = default)
        {
            var ministeres = await _db.Ministeres.AsNoTracking().Include(m => m.Entites)
                .OrderBy(m => m.Ordre).ThenBy(m => m.Nom).ToListAsync(ct);
            var parMinistere = await _users.Users.AsNoTracking().Where(u => u.Ministere != null)
                .GroupBy(u => new { u.Ministere, u.Entite })
                .Select(g => new { g.Key.Ministere, g.Key.Entite, Nb = g.Count() })
                .ToListAsync(ct);

            MinistereLigneViewModel Ligne(Ministere m) => new()
            {
                Id = m.IdMinistere, Nom = m.Nom, Sigle = m.Sigle, Ordre = m.Ordre, Actif = m.Actif,
                NbEntites = m.Entites.Count, NbEntitesActives = m.Entites.Count(e => e.Actif),
                NbUtilisateurs = parMinistere.Where(x => x.Ministere == m.Nom).Sum(x => x.Nb),
            };

            var selection = ministeres.FirstOrDefault(m => m.IdMinistere == id)
                            ?? ministeres.FirstOrDefault(m => archives || m.Actif);
            if (selection is { Actif: false }) archives = true;   // lien direct vers un élément archivé
            var vm = new MinisteresIndexViewModel
            {
                AfficherArchives = archives,
                Ministeres = ministeres.Where(m => archives || m.Actif).Select(Ligne).ToList(),
                Selection = selection is null ? null : Ligne(selection),
                NbActifs = ministeres.Count(m => m.Actif),
                NbArchives = ministeres.Count(m => !m.Actif),
                Entites = selection?.Entites.OrderBy(e => e.Ordre).ThenBy(e => e.Nom).Select(e => new EntiteLigneViewModel
                {
                    Id = e.IdEntite, Nom = e.Nom, Sigle = e.Sigle, Ordre = e.Ordre, Actif = e.Actif,
                    NbUtilisateurs = parMinistere.Where(x => x.Ministere == selection.Nom && x.Entite == e.Nom).Sum(x => x.Nb),
                }).ToList() ?? new(),
            };
            return View(vm);
        }

        // ================================================================== Ministère

        public async Task<IActionResult> Creer(CancellationToken ct) =>
            View("Ministere", new OrganismeFormViewModel { Ordre = await OrdreSuivantMinistereAsync(ct) });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Creer(OrganismeFormViewModel vm, CancellationToken ct)
        {
            Normaliser(vm);
            if (ModelState.IsValid && await _db.Ministeres.AnyAsync(m => m.Nom.ToUpper() == vm.Nom.ToUpper(), ct))
                ModelState.AddModelError(nameof(vm.Nom), "Un ministère / une institution porte déjà ce nom (il est peut-être archivé).");
            if (!ModelState.IsValid) return View("Ministere", vm);

            var m = new Ministere { Nom = vm.Nom, Sigle = vm.Sigle, Ordre = vm.Ordre ?? await OrdreSuivantMinistereAsync(ct), Actif = true };
            _db.Ministeres.Add(m);
            await _db.SaveChangesAsync(ct);
            Journaliser(HistoriqueOrganisme.TypeMinistere, m.IdMinistere, "CREATION", null, Libelle(m.Nom, m.Sigle));
            await _db.SaveChangesAsync(ct);

            TempData["Success"] = $"« {m.Nom} » ajouté.";
            return RedirectToAction(nameof(Index), new { id = m.IdMinistere });
        }

        public async Task<IActionResult> Modifier(int id, CancellationToken ct)
        {
            var m = await _db.Ministeres.AsNoTracking().FirstOrDefaultAsync(x => x.IdMinistere == id, ct);
            if (m is null) return NotFound();
            return View("Ministere", await CompleterAsync(new OrganismeFormViewModel
            {
                Id = m.IdMinistere, Nom = m.Nom, Sigle = m.Sigle, Ordre = m.Ordre, Actif = m.Actif,
            }, ct));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Modifier(int id, OrganismeFormViewModel vm, CancellationToken ct)
        {
            var m = await _db.Ministeres.FirstOrDefaultAsync(x => x.IdMinistere == id, ct);
            if (m is null) return NotFound();
            vm.Id = id;
            vm.Actif = m.Actif;
            Normaliser(vm);
            if (ModelState.IsValid && await _db.Ministeres.AnyAsync(x => x.IdMinistere != id && x.Nom.ToUpper() == vm.Nom.ToUpper(), ct))
                ModelState.AddModelError(nameof(vm.Nom), "Un ministère / une institution porte déjà ce nom (il est peut-être archivé).");
            if (!ModelState.IsValid) return View("Ministere", await CompleterAsync(vm, ct));

            if (m.Nom != vm.Nom) Journaliser(HistoriqueOrganisme.TypeMinistere, id, "RENOMMAGE", m.Nom, vm.Nom);
            if ((m.Sigle ?? "") != (vm.Sigle ?? "")) Journaliser(HistoriqueOrganisme.TypeMinistere, id, "SIGLE", m.Sigle, vm.Sigle);
            if (vm.Ordre is not null && m.Ordre != vm.Ordre) Journaliser(HistoriqueOrganisme.TypeMinistere, id, "ORDRE", m.Ordre.ToString(), vm.Ordre.ToString());
            m.Nom = vm.Nom;
            m.Sigle = vm.Sigle;
            m.Ordre = vm.Ordre ?? m.Ordre;
            await _db.SaveChangesAsync(ct);

            TempData["Success"] = "Modifications enregistrées. Les comptes existants gardent le nom enregistré.";
            return RedirectToAction(nameof(Index), new { id });
        }

        /// <summary>Désactiver (archiver) ou réactiver un ministère / une institution.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Statut(int id, bool actif, CancellationToken ct)
        {
            var m = await _db.Ministeres.FirstOrDefaultAsync(x => x.IdMinistere == id, ct);
            if (m is null) return NotFound();
            if (m.Actif != actif)
            {
                m.Actif = actif;
                Journaliser(HistoriqueOrganisme.TypeMinistere, id, actif ? "REACTIVATION" : "ARCHIVAGE", null, null);
                await _db.SaveChangesAsync(ct);
            }
            TempData["Success"] = actif
                ? $"« {m.Nom} » réactivé : il est de nouveau proposé à l'enregistrement des utilisateurs."
                : $"« {m.Nom} » désactivé (archivé) : il n'est plus proposé, ni ses entités. Les comptes existants le conservent.";
            return RedirectToAction(nameof(Index), new { id, archives = !actif ? true : (bool?)null });
        }

        // ==================================================================== Entité

        public async Task<IActionResult> CreerEntite(int ministere, CancellationToken ct)
        {
            if (!await _db.Ministeres.AnyAsync(m => m.IdMinistere == ministere, ct)) return NotFound();
            return View("Entite", await CompleterAsync(new OrganismeFormViewModel
            {
                EstEntite = true, IdMinistere = ministere, Ordre = await OrdreSuivantEntiteAsync(ct),
            }, ct));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreerEntite(OrganismeFormViewModel vm, CancellationToken ct)
        {
            vm.EstEntite = true;
            Normaliser(vm);
            await VerifierEntiteAsync(vm, null, ct);
            if (!ModelState.IsValid) return View("Entite", await CompleterAsync(vm, ct));

            var e = new Entite { IdMinistere = vm.IdMinistere!.Value, Nom = vm.Nom, Sigle = vm.Sigle, Ordre = vm.Ordre ?? await OrdreSuivantEntiteAsync(ct), Actif = true };
            _db.Entites.Add(e);
            await _db.SaveChangesAsync(ct);
            Journaliser(HistoriqueOrganisme.TypeEntite, e.IdEntite, "CREATION", null, Libelle(e.Nom, e.Sigle));
            await _db.SaveChangesAsync(ct);

            TempData["Success"] = $"Entité « {e.Nom} » ajoutée.";
            return RedirectToAction(nameof(Index), new { id = e.IdMinistere });
        }

        public async Task<IActionResult> ModifierEntite(int id, CancellationToken ct)
        {
            var e = await _db.Entites.AsNoTracking().FirstOrDefaultAsync(x => x.IdEntite == id, ct);
            if (e is null) return NotFound();
            return View("Entite", await CompleterAsync(new OrganismeFormViewModel
            {
                EstEntite = true, Id = e.IdEntite, IdMinistere = e.IdMinistere, Nom = e.Nom, Sigle = e.Sigle, Ordre = e.Ordre, Actif = e.Actif,
            }, ct));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ModifierEntite(int id, OrganismeFormViewModel vm, CancellationToken ct)
        {
            var e = await _db.Entites.Include(x => x.Ministere).FirstOrDefaultAsync(x => x.IdEntite == id, ct);
            if (e is null) return NotFound();
            vm.Id = id;
            vm.EstEntite = true;
            vm.Actif = e.Actif;
            Normaliser(vm);
            await VerifierEntiteAsync(vm, e, ct);
            if (!ModelState.IsValid) return View("Entite", await CompleterAsync(vm, ct));

            if (e.Nom != vm.Nom) Journaliser(HistoriqueOrganisme.TypeEntite, id, "RENOMMAGE", e.Nom, vm.Nom);
            if ((e.Sigle ?? "") != (vm.Sigle ?? "")) Journaliser(HistoriqueOrganisme.TypeEntite, id, "SIGLE", e.Sigle, vm.Sigle);
            if (vm.Ordre is not null && e.Ordre != vm.Ordre) Journaliser(HistoriqueOrganisme.TypeEntite, id, "ORDRE", e.Ordre.ToString(), vm.Ordre.ToString());
            if (e.IdMinistere != vm.IdMinistere)
            {
                var nouveau = await _db.Ministeres.AsNoTracking().FirstAsync(m => m.IdMinistere == vm.IdMinistere, ct);
                Journaliser(HistoriqueOrganisme.TypeEntite, id, "RATTACHEMENT", e.Ministere?.Nom, nouveau.Nom);
            }
            e.Nom = vm.Nom;
            e.Sigle = vm.Sigle;
            e.Ordre = vm.Ordre ?? e.Ordre;
            e.IdMinistere = vm.IdMinistere!.Value;
            await _db.SaveChangesAsync(ct);

            TempData["Success"] = "Modifications enregistrées. Les comptes existants gardent le nom enregistré.";
            return RedirectToAction(nameof(Index), new { id = e.IdMinistere });
        }

        /// <summary>Désactiver (archiver) ou réactiver une entité.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> StatutEntite(int id, bool actif, CancellationToken ct)
        {
            var e = await _db.Entites.FirstOrDefaultAsync(x => x.IdEntite == id, ct);
            if (e is null) return NotFound();
            if (e.Actif != actif)
            {
                e.Actif = actif;
                Journaliser(HistoriqueOrganisme.TypeEntite, id, actif ? "REACTIVATION" : "ARCHIVAGE", null, null);
                await _db.SaveChangesAsync(ct);
            }
            TempData["Success"] = actif
                ? $"Entité « {e.Nom} » réactivée."
                : $"Entité « {e.Nom} » désactivée (archivée) : elle n'est plus proposée. Les comptes existants la conservent.";
            return RedirectToAction(nameof(Index), new { id = e.IdMinistere });
        }

        // ================================================================ import CSV

        public IActionResult Importer() => View(new ImportOrganismesViewModel());

        /// <summary>Étape 1 : analyse du fichier et aperçu, sans rien enregistrer.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Importer(IFormFile? fichier, CancellationToken ct)
        {
            var vm = new ImportOrganismesViewModel { NomFichier = fichier?.FileName };
            // Le message du champ obligatoire est remplacé par le nôtre
            ModelState.Clear();
            if (fichier is null || fichier.Length == 0)
                ModelState.AddModelError("", "Choisissez un fichier CSV non vide.");
            else if (fichier.Length > ImportOrganismes.TailleMax)
                ModelState.AddModelError("", "Fichier trop volumineux (1 Mo au maximum).");
            if (!ModelState.IsValid) return View(vm);

            using var memoire = new MemoryStream();
            await fichier!.CopyToAsync(memoire, ct);
            return await ApercuAsync(vm, memoire.ToArray(), ct);
        }

        /// <summary>Étape 2 : enregistrement du fichier vérifié (renvoyé par l'aperçu, et analysé de nouveau).</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmerImport(string? contenu, CancellationToken ct)
        {
            byte[] octets;
            try { octets = Convert.FromBase64String(contenu ?? ""); }
            catch (FormatException) { return BadRequest(); }
            if (octets.Length is 0 or > ImportOrganismes.TailleMax) return BadRequest();

            ResultatImport r;
            try
            {
                r = await _import.ImporterAsync(octets, _users.GetUserId(User), User.Identity?.Name, ct);
            }
            catch (DbUpdateException ex) when (!ReferentielOrganismes.TableAbsente(ex))
            {
                TempData["Error"] = "Import annulé, rien n'a été enregistré : la base a refusé les données (le référentiel a peut-être été modifié entre-temps). Vérifiez de nouveau le fichier.";
                return RedirectToAction(nameof(Importer));
            }
            if (r.ErreurFichier is not null) return BadRequest();

            TempData["Success"] = $"Import terminé : {r.NbMinisteres} ministère(s) et {r.NbEntites} entité(s) ajoutés.";
            if (r.NbErreurs > 0) TempData["Warning"] = $"{r.NbErreurs} ligne(s) en erreur n'ont pas été importées.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Modèle CSV à remplir (UTF-8 avec BOM et « ; » : s'ouvre directement dans Excel en français).</summary>
        public IActionResult ModeleImport()
        {
            const string modele = "Ministere;Sigle ministere;Entite;Sigle entite\r\n";
            var utf8 = System.Text.Encoding.UTF8;
            return File(utf8.GetPreamble().Concat(utf8.GetBytes(modele)).ToArray(), "text/csv", "modele_ministeres_entites.csv");
        }

        private async Task<IActionResult> ApercuAsync(ImportOrganismesViewModel vm, byte[] octets, CancellationToken ct)
        {
            var r = await _import.AnalyserAsync(octets, ct);
            if (r.ErreurFichier is not null) ModelState.AddModelError("", r.ErreurFichier);
            else
            {
                vm.Resultat = r;
                vm.Contenu = Convert.ToBase64String(octets);
            }
            return View(nameof(Importer), vm);
        }

        // ================================================================ utilitaires

        private static void Normaliser(OrganismeFormViewModel vm)
        {
            vm.Nom = string.Join(' ', (vm.Nom ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
            vm.Sigle = string.IsNullOrWhiteSpace(vm.Sigle) ? null : vm.Sigle.Trim();
        }

        private async Task VerifierEntiteAsync(OrganismeFormViewModel vm, Entite? actuelle, CancellationToken ct)
        {
            if (vm.IdMinistere is null)
            {
                ModelState.AddModelError(nameof(vm.IdMinistere), "Choisissez le ministère / l'institution de rattachement.");
                return;
            }
            var m = await _db.Ministeres.AsNoTracking().FirstOrDefaultAsync(x => x.IdMinistere == vm.IdMinistere, ct);
            if (m is null)
                ModelState.AddModelError(nameof(vm.IdMinistere), "Ministère introuvable.");
            else if (!m.Actif && actuelle?.IdMinistere != m.IdMinistere)
                ModelState.AddModelError(nameof(vm.IdMinistere), "Ce ministère est archivé : réactivez-le d'abord.");
            if (ModelState.IsValid && await _db.Entites.AnyAsync(x => x.IdMinistere == vm.IdMinistere && x.IdEntite != (vm.Id ?? 0)
                                                                     && x.Nom.ToUpper() == vm.Nom.ToUpper(), ct))
                ModelState.AddModelError(nameof(vm.Nom), "Ce ministère a déjà une entité portant ce nom (elle est peut-être archivée).");
        }

        private async Task<OrganismeFormViewModel> CompleterAsync(OrganismeFormViewModel vm, CancellationToken ct)
        {
            if (vm.EstEntite)
            {
                vm.MinisteresDisponibles = await _db.Ministeres.AsNoTracking()
                    .Where(m => m.Actif || m.IdMinistere == vm.IdMinistere)
                    .OrderBy(m => m.Ordre).ThenBy(m => m.Nom).ToListAsync(ct);
            }
            if (vm.Id is not null)
            {
                var type = vm.EstEntite ? HistoriqueOrganisme.TypeEntite : HistoriqueOrganisme.TypeMinistere;
                vm.Historique = await _db.HistoriqueOrganismes.AsNoTracking()
                    .Where(h => h.TypeElement == type && h.IdElement == vm.Id)
                    .OrderByDescending(h => h.DateAction).ThenByDescending(h => h.IdHistorique)
                    .ToListAsync(ct);
                if (vm.EstEntite)
                {
                    var e = await _db.Entites.AsNoTracking().Include(x => x.Ministere).FirstAsync(x => x.IdEntite == vm.Id, ct);
                    vm.NbUtilisateurs = await _users.Users.CountAsync(u => u.Ministere == e.Ministere!.Nom && u.Entite == e.Nom, ct);
                }
                else
                {
                    var nom = await _db.Ministeres.Where(x => x.IdMinistere == vm.Id).Select(x => x.Nom).FirstAsync(ct);
                    vm.NbUtilisateurs = await _users.Users.CountAsync(u => u.Ministere == nom, ct);
                }
            }
            return vm;
        }

        private async Task<int> OrdreSuivantMinistereAsync(CancellationToken ct) =>
            (await _db.Ministeres.MaxAsync(m => (int?)m.Ordre, ct) ?? 0) + 1;

        private async Task<int> OrdreSuivantEntiteAsync(CancellationToken ct) =>
            (await _db.Entites.MaxAsync(e => (int?)e.Ordre, ct) ?? 0) + 1;

        private static string Libelle(string nom, string? sigle) => string.IsNullOrWhiteSpace(sigle) ? nom : $"{nom} ({sigle})";

        private void Journaliser(string type, int idElement, string action, string? ancien, string? nouveau)
        {
            _db.HistoriqueOrganismes.Add(new HistoriqueOrganisme
            {
                TypeElement = type,
                IdElement = idElement,
                Action = action,
                AncienneValeur = Tronquer(ancien),
                NouvelleValeur = Tronquer(nouveau),
                ActeurId = _users.GetUserId(User),
                ActeurNom = User.Identity?.Name,
                DateAction = DateTime.Now,
            });
        }

        private static string? Tronquer(string? s) => s is null ? null : s.Length <= 400 ? s : s[..400];
    }
}
