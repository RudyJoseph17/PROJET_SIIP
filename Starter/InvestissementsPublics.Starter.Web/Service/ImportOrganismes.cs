using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Infrastructure;

namespace InvestissementsPublics.Starter.Web.Service
{
    public enum StatutLigneImport { Nouveau, Existant, Erreur }

    /// <summary>Une ligne du fichier CSV et ce que l'import en fera.</summary>
    public sealed class LigneImport
    {
        public int Numero { get; init; }
        public string Ministere { get; set; } = "";
        public string? SigleMinistere { get; set; }
        public string? Entite { get; set; }
        public string? SigleEntite { get; set; }
        public StatutLigneImport Statut { get; set; } = StatutLigneImport.Existant;
        public List<string> Messages { get; } = new();
    }

    public sealed class ResultatImport
    {
        /// <summary>Fichier inexploitable (colonne absente, fichier vide…) : aucune ligne analysée.</summary>
        public string? ErreurFichier { get; set; }
        public List<string> ColonnesIgnorees { get; } = new();
        public List<LigneImport> Lignes { get; } = new();
        public int NbMinisteres { get; set; }
        public int NbEntites { get; set; }
        public int NbExistants => Lignes.Count(l => l.Statut == StatutLigneImport.Existant);
        public int NbErreurs => Lignes.Count(l => l.Statut == StatutLigneImport.Erreur);
        public bool RienAImporter => NbMinisteres + NbEntites == 0;
    }

    /// <summary>
    /// Import CSV des ministères et de leurs entités (une ligne par entité). L'import ne fait qu'AJOUTER :
    /// un élément déjà présent n'est ni renommé, ni réactivé, ni supprimé ; relancer le même fichier est sans effet.
    /// </summary>
    public interface IImportOrganismes
    {
        /// <summary>Analyse le fichier sans rien enregistrer.</summary>
        Task<ResultatImport> AnalyserAsync(byte[] fichier, CancellationToken ct = default);

        /// <summary>Analyse de nouveau le fichier puis enregistre les lignes valides, en une seule transaction.</summary>
        Task<ResultatImport> ImporterAsync(byte[] fichier, string? acteurId, string? acteurNom, CancellationToken ct = default);
    }

    public sealed class ImportOrganismes : IImportOrganismes
    {
        public const int TailleMax = 1024 * 1024;
        private const int NomMax = 250, SigleMax = 50;
        private readonly ApplicationDbContext _db;

        public ImportOrganismes(ApplicationDbContext db) => _db = db;

        public async Task<ResultatImport> AnalyserAsync(byte[] fichier, CancellationToken ct = default) =>
            (await PreparerAsync(fichier, ct)).Resultat;

        public async Task<ResultatImport> ImporterAsync(byte[] fichier, string? acteurId, string? acteurNom, CancellationToken ct = default)
        {
            var (resultat, ministeres, entites) = await PreparerAsync(fichier, ct);
            if (resultat.RienAImporter) return resultat;

            // Deux enregistrements (l'historique a besoin des identifiants générés), une seule transaction
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);
            _db.Ministeres.AddRange(ministeres);
            _db.Entites.AddRange(entites);
            await _db.SaveChangesAsync(ct);

            var date = DateTime.Now;
            HistoriqueOrganisme Creation(string type, int id, string nom, string? sigle) => new()
            {
                TypeElement = type, IdElement = id, Action = "CREATION",
                NouvelleValeur = (sigle is null ? nom : $"{nom} ({sigle})") + " — import CSV",
                ActeurId = acteurId, ActeurNom = acteurNom, DateAction = date,
            };
            _db.HistoriqueOrganismes.AddRange(ministeres.Select(m => Creation(HistoriqueOrganisme.TypeMinistere, m.IdMinistere, m.Nom, m.Sigle)));
            _db.HistoriqueOrganismes.AddRange(entites.Select(e => Creation(HistoriqueOrganisme.TypeEntite, e.IdEntite, e.Nom, e.Sigle)));
            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return resultat;
        }

        // ================================================================== analyse

        private async Task<(ResultatImport Resultat, List<Ministere> Ministeres, List<Entite> Entites)> PreparerAsync(byte[] fichier, CancellationToken ct)
        {
            var nouveauxMinisteres = new List<Ministere>();
            var nouvellesEntites = new List<Entite>();
            var resultat = Lire(fichier);
            if (resultat.ErreurFichier is not null) return (resultat, nouveauxMinisteres, nouvellesEntites);

            var ministeres = await _db.Ministeres.Include(m => m.Entites).OrderBy(m => m.IdMinistere).ToListAsync(ct);
            var ordreMinistere = ministeres.Select(m => m.Ordre).DefaultIfEmpty(0).Max();
            var ordreEntite = ministeres.SelectMany(m => m.Entites).Select(e => e.Ordre).DefaultIfEmpty(0).Max();

            foreach (var ligne in resultat.Lignes.Where(l => l.Statut != StatutLigneImport.Erreur))
            {
                var m = ministeres.FirstOrDefault(x => Cle(x.Nom) == Cle(ligne.Ministere));
                if (m is null && ligne.SigleMinistere is not null)
                {
                    // Même sigle, nom écrit autrement : même ministère (évite un doublon)
                    m = ministeres.FirstOrDefault(x => Cle(x.Sigle) == Cle(ligne.SigleMinistere));
                    if (m is not null) ligne.Messages.Add($"Reconnu par son sigle : « {m.Nom} » (nom conservé).");
                }
                else if (m is not null && ligne.SigleMinistere is not null && Cle(m.Sigle) != Cle(ligne.SigleMinistere))
                    ligne.Messages.Add($"Sigle du ministère différent de celui en place ({m.Sigle ?? "aucun"}), qui est conservé.");

                if (m is { Actif: false })
                {
                    if (ligne.Entite is not null && !m.Entites.Any(x => Cle(x.Nom) == Cle(ligne.Entite)))
                    {
                        Erreur(ligne, "Ce ministère est archivé : réactivez-le avant d'y ajouter des entités.");
                        continue;
                    }
                    ligne.Messages.Add("Ministère archivé : il le reste.");
                }

                if (m is null)
                {
                    m = new Ministere { Nom = ligne.Ministere, Sigle = ligne.SigleMinistere, Ordre = ++ordreMinistere, Actif = true };
                    ministeres.Add(m);
                    nouveauxMinisteres.Add(m);
                    ligne.Statut = StatutLigneImport.Nouveau;
                    ligne.Messages.Add("Nouveau ministère.");
                }
                if (ligne.Entite is null) continue;

                var e = m.Entites.FirstOrDefault(x => Cle(x.Nom) == Cle(ligne.Entite));
                if (e is not null)
                {
                    if (nouvellesEntites.Contains(e)) ligne.Messages.Add("Entité répétée dans le fichier : ignorée.");
                    else if (!e.Actif) ligne.Messages.Add("Entité archivée : elle le reste.");
                    continue;
                }
                var memeSigle = ligne.SigleEntite is null ? null : m.Entites.FirstOrDefault(x => Cle(x.Sigle) == Cle(ligne.SigleEntite));
                if (memeSigle is not null) ligne.Messages.Add($"Doublon possible : même sigle que « {memeSigle.Nom} ».");

                e = new Entite { Ministere = m, Nom = ligne.Entite, Sigle = ligne.SigleEntite, Ordre = ++ordreEntite, Actif = true };
                m.Entites.Add(e);
                nouvellesEntites.Add(e);
                ligne.Statut = StatutLigneImport.Nouveau;
                ligne.Messages.Add("Nouvelle entité.");
            }
            resultat.NbMinisteres = nouveauxMinisteres.Count;
            resultat.NbEntites = nouvellesEntites.Count;
            return (resultat, nouveauxMinisteres, nouvellesEntites);
        }

        private static void Erreur(LigneImport ligne, string message)
        {
            ligne.Statut = StatutLigneImport.Erreur;
            ligne.Messages.Add(message);
        }

        // ================================================================== lecture du fichier

        private static ResultatImport Lire(byte[] fichier)
        {
            var resultat = new ResultatImport();
            var texte = Decoder(fichier);
            if (texte.Contains('\0'))
            {
                resultat.ErreurFichier = "Ce fichier n'est pas un CSV. Dans Excel : Enregistrer sous > CSV UTF-8 (délimité par des virgules).";
                return resultat;
            }
            var lignes = Decouper(texte);
            if (lignes.Count == 0)
            {
                resultat.ErreurFichier = "Le fichier est vide.";
                return resultat;
            }

            // En-têtes : ordre des colonnes libre, accents et majuscules indifférents
            int colMinistere = -1, colSigleMinistere = -1, colEntite = -1, colSigleEntite = -1;
            var entetes = lignes[0].Champs;
            for (var i = 0; i < entetes.Length; i++)
            {
                var mots = Cle(entetes[i]).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                bool Mot(params string[] racines) => mots.Any(x => racines.Any(r => x == r || x == r + "S"));
                var sigle = Mot("SIGLE", "ACRONYME");
                var entite = Mot("ENTITE", "ORGANISME", "DIRECTION");
                var ministere = Mot("MINISTERE", "INSTITUTION");
                var technique = Mot("ID", "CODE", "NUMERO", "NO", "ORDRE");
                // « Sigle » seul : celui de la colonne de nom qui précède
                if (sigle && !entite && !ministere) { entite = colEntite >= 0; ministere = !entite; }

                if (!technique && sigle && entite && colSigleEntite < 0) colSigleEntite = i;
                else if (!technique && sigle && ministere && !entite && colSigleMinistere < 0) colSigleMinistere = i;
                else if (!technique && !sigle && entite && colEntite < 0) colEntite = i;
                else if (!technique && !sigle && ministere && !entite && colMinistere < 0) colMinistere = i;
                else if (mots.Length > 0) resultat.ColonnesIgnorees.Add(entetes[i].Trim());
            }
            if (colMinistere < 0)
            {
                resultat.ErreurFichier = "Colonne « Ministere » introuvable. La première ligne doit contenir les en-têtes : Ministere ; Sigle ministere ; Entite ; Sigle entite.";
                return resultat;
            }

            LigneImport? precedente = null;
            foreach (var (numero, champs) in lignes.Skip(1))
            {
                string? Champ(int col) => col >= 0 && col < champs.Length ? Nettoyer(champs[col]) : null;
                var ligne = new LigneImport
                {
                    Numero = numero, Ministere = Champ(colMinistere) ?? "", SigleMinistere = Champ(colSigleMinistere),
                    Entite = Champ(colEntite), SigleEntite = Champ(colSigleEntite),
                };
                if (ligne.Ministere == "" && ligne.SigleMinistere is null && ligne.Entite is null && ligne.SigleEntite is null) continue;
                resultat.Lignes.Add(ligne);

                if (ligne.Ministere == "" && ligne.SigleMinistere is null && precedente is not null)
                {
                    // Ministère indiqué seulement sur la première ligne de son groupe (cellules fusionnées d'Excel)
                    ligne.Ministere = precedente.Ministere;
                    ligne.SigleMinistere = precedente.SigleMinistere;
                }
                else precedente = ligne;

                if (champs.Length > entetes.Length && champs.Skip(entetes.Length).Any(c => Nettoyer(c) is not null))
                    Erreur(ligne, "Plus de valeurs que de colonnes : un nom contenant le séparateur doit être entre guillemets.");
                if (ligne.Ministere == "") Erreur(ligne, "Le nom du ministère est obligatoire.");
                if (ligne.Entite is null && ligne.SigleEntite is not null) Erreur(ligne, "Sigle d'entité sans nom d'entité.");
                if (ligne.Ministere.Length > NomMax || ligne.Entite?.Length > NomMax) Erreur(ligne, $"Nom trop long ({NomMax} caractères au maximum).");
                if (ligne.SigleMinistere?.Length > SigleMax || ligne.SigleEntite?.Length > SigleMax) Erreur(ligne, $"Sigle trop long ({SigleMax} caractères au maximum).");
            }
            if (resultat.Lignes.Count == 0) resultat.ErreurFichier = "Le fichier ne contient que la ligne d'en-têtes.";
            return resultat;
        }

        /// <summary>UTF-8 (avec ou sans BOM), UTF-16 avec BOM, sinon Windows-1252 (« CSV » d'Excel en français).</summary>
        private static string Decoder(byte[] octets)
        {
            try
            {
                using var lecteur = new StreamReader(new MemoryStream(octets), new UTF8Encoding(false, throwOnInvalidBytes: true), true);
                return lecteur.ReadToEnd();
            }
            catch (DecoderFallbackException)
            {
                return CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetString(octets);
            }
        }

        /// <summary>Découpe le CSV (guillemets, "" et retours à la ligne entre guillemets admis). Séparateur ; , ou tabulation.</summary>
        private static List<(int Numero, string[] Champs)> Decouper(string texte)
        {
            var lignes = new List<(int, string[])>();
            var numero = 1;
            var debut = 0;
            char? impose = null;
            if (texte.StartsWith("sep=", StringComparison.OrdinalIgnoreCase) && texte.Length > 4)
            {
                impose = texte[4];
                debut = texte.IndexOf('\n') + 1;
                if (debut == 0) return lignes;
                numero = 2;
            }
            while (debut < texte.Length && texte[debut] is '\r' or '\n')
                if (texte[debut++] == '\n') numero++;

            var finEntete = texte.IndexOfAny(new[] { '\r', '\n' }, debut);
            var entete = finEntete < 0 ? texte[debut..] : texte[debut..finEntete];
            var separateur = impose ?? new[] { ';', ',', '\t' }.MaxBy(s => entete.Count(c => c == s));

            var champs = new List<string>();
            var champ = new StringBuilder();
            var guillemets = false;
            var numeroDebut = numero;
            void FinLigne()
            {
                champs.Add(champ.ToString());
                champ.Clear();
                if (champs.Any(c => !string.IsNullOrWhiteSpace(c))) lignes.Add((numeroDebut, champs.ToArray()));
                champs.Clear();
            }
            for (var i = debut; i < texte.Length; i++)
            {
                var c = texte[i];
                var finDeLigne = c == '\n' || c == '\r' && !(i + 1 < texte.Length && texte[i + 1] == '\n');
                if (finDeLigne) numero++;
                if (guillemets)
                {
                    if (c != '"') champ.Append(c);
                    else if (i + 1 < texte.Length && texte[i + 1] == '"') { champ.Append('"'); i++; }
                    else guillemets = false;
                }
                else if (c == '"' && string.IsNullOrWhiteSpace(champ.ToString())) { champ.Clear(); guillemets = true; }
                else if (c == separateur) { champs.Add(champ.ToString()); champ.Clear(); }
                else if (finDeLigne) { FinLigne(); numeroDebut = numero; }
                else if (c != '\r') champ.Append(c);
            }
            FinLigne();
            return lignes;
        }

        private static string? Nettoyer(string s)
        {
            s = string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return s == "" ? null : s;
        }

        /// <summary>Clé de comparaison : majuscules, sans accents ni ponctuation (« Ministère de l’Économie » = « MINISTERE DE L'ECONOMIE »).</summary>
        private static string Cle(string? s)
        {
            var cle = new StringBuilder();
            foreach (var c in (s ?? "").Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(c)) cle.Append(char.ToUpperInvariant(c));
                else if (cle.Length > 0 && cle[^1] != ' ') cle.Append(' ');
            }
            return cle.ToString().TrimEnd();
        }
    }
}
