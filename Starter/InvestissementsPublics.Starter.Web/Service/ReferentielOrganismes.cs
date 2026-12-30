using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using InvestissementsPublics.Starter.Web.Data;
using Shared.Infrastructure;

namespace InvestissementsPublics.Starter.Web.Service
{
    /// <summary>
    /// Listes « Ministère / Institution » et « Entité » de l'enregistrement des utilisateurs, alimentées par
    /// le référentiel (Administration > Référentiels > Ministères et entités). Le NOM choisi est recopié dans
    /// le compte (AspNetUsers.Ministere / Entite) : renommer ou archiver un élément ne modifie pas les comptes.
    /// </summary>
    public interface IReferentielOrganismes
    {
        /// <summary>Ministères actifs et leurs entités actives, dans l'ordre d'affichage.</summary>
        Task<List<Ministere>> ListerActifsAsync(CancellationToken ct = default);

        /// <summary>
        /// JSON des listes en cascade : [{ "n": nom, "s": sigle, "e": [noms des entités] }].
        /// La valeur déjà enregistrée d'un compte, si elle n'est plus proposée, est ajoutée (mention « archivé »).
        /// </summary>
        Task<string> ListesJsonAsync(string? ministereActuel, string? entiteActuelle, CancellationToken ct = default);

        /// <summary>
        /// Vérifie le couple choisi : ministère actif et entité active de ce ministère, sauf s'il est
        /// identique à la valeur déjà enregistrée du compte (conservée même archivée). Renvoie le message d'erreur.
        /// </summary>
        Task<(string? ErreurMinistere, string? ErreurEntite)> VerifierAsync(string ministere, string entite,
            string? ministereActuel, string? entiteActuelle, CancellationToken ct = default);
    }

    public sealed class ReferentielOrganismes : IReferentielOrganismes
    {
        public const string MentionArchive = " (archivé)";
        private readonly ApplicationDbContext _db;

        public ReferentielOrganismes(ApplicationDbContext db) => _db = db;

        public async Task<List<Ministere>> ListerActifsAsync(CancellationToken ct = default)
        {
            List<Ministere> ministeres;
            try
            {
                ministeres = await _db.Ministeres.AsNoTracking()
                    .Where(m => m.Actif)
                    .Include(m => m.Entites.Where(e => e.Actif))
                    .OrderBy(m => m.Ordre).ThenBy(m => m.Nom)
                    .ToListAsync(ct);
            }
            catch (Exception ex) when (TableAbsente(ex))
            {
                // Migration « ReferentielOrganismes » non appliquée : liste initiale (fichier LISTES_ORGANISMES)
                return ListeInitiale();
            }
            foreach (var m in ministeres)
                m.Entites = m.Entites.OrderBy(e => e.Ordre).ThenBy(e => e.Nom).ToList();
            return ministeres;
        }

        /// <summary>
        /// Vrai si l'erreur signale que les tables du référentiel n'existent pas encore
        /// (ORA-00942 : migration EF « ReferentielOrganismes » non appliquée).
        /// </summary>
        public static bool TableAbsente(Exception ex)
        {
            for (var e = ex; e is not null; e = e.InnerException)
                if (e.Message.Contains("ORA-00942") || e.Message.Contains("no such table")) return true;
            return false;
        }

        private static List<Ministere> ListeInitiale() =>
            ReferentielOrganismesInitial.Donnees.Select((m, i) => new Ministere
            {
                Nom = m.Nom, Sigle = m.Sigle, Ordre = i + 1, Actif = true,
                Entites = m.Entites.Select((e, j) => new Entite { Nom = e.Nom, Sigle = e.Sigle, Ordre = j + 1, Actif = true }).ToList(),
            }).ToList();

        public async Task<string> ListesJsonAsync(string? ministereActuel, string? entiteActuelle, CancellationToken ct = default)
        {
            var liste = (await ListerActifsAsync(ct))
                .Select(m => new ListeMinistere(m.Nom, m.Sigle, m.Entites.Select(e => e.Nom).ToList(), false))
                .ToList();

            // Compte existant : sa valeur enregistrée reste disponible même si elle n'est plus au référentiel actif
            if (!string.IsNullOrWhiteSpace(ministereActuel))
            {
                var m = liste.FirstOrDefault(x => x.n == ministereActuel);
                if (m is null)
                {
                    m = new ListeMinistere(ministereActuel, null, new List<string>(), true);
                    liste.Add(m);
                }
                if (!string.IsNullOrWhiteSpace(entiteActuelle) && !m.e.Contains(entiteActuelle))
                {
                    m.e.Add(entiteActuelle);
                    m.ea = entiteActuelle;
                }
            }
            return JsonSerializer.Serialize(liste);
        }

        public async Task<(string? ErreurMinistere, string? ErreurEntite)> VerifierAsync(string ministere, string entite,
            string? ministereActuel, string? entiteActuelle, CancellationToken ct = default)
        {
            ministere = ministere.Trim();
            entite = entite.Trim();
            if (ministere == ministereActuel?.Trim() && entite == entiteActuelle?.Trim()) return (null, null);

            Ministere? m;
            try
            {
                m = await _db.Ministeres.AsNoTracking()
                    .Include(x => x.Entites)
                    .FirstOrDefaultAsync(x => x.Nom == ministere, ct);
            }
            catch (Exception ex) when (TableAbsente(ex))
            {
                m = ListeInitiale().FirstOrDefault(x => x.Nom == ministere);
            }
            if (m is null || !m.Actif && ministere != ministereActuel?.Trim())
                return ("Choisissez un ministère / une institution dans la liste (éléments actifs).", null);

            var e = m.Entites.FirstOrDefault(x => x.Nom == entite);
            if (e is null || !e.Actif && !(ministere == ministereActuel?.Trim() && entite == entiteActuelle?.Trim()))
                return (null, "Choisissez une entité de ce ministère dans la liste (éléments actifs).");
            return (null, null);
        }

        // Format compact attendu par Views/Utilisateurs/_Formulaire.cshtml
        private sealed class ListeMinistere
        {
            public ListeMinistere(string n, string? s, List<string> e, bool a) { this.n = n; this.s = s; this.e = e; this.a = a; }
            public string n { get; }
            public string? s { get; }
            public List<string> e { get; }
            /// <summary>Ministère archivé (valeur conservée du compte).</summary>
            public bool a { get; }
            /// <summary>Entité archivée conservée (valeur du compte).</summary>
            public string? ea { get; set; }
        }
    }
}
