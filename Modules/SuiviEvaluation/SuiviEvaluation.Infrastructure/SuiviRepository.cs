using System.Data;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using SuiviEvaluation.Application.Calculs;
using SuiviEvaluation.Application.Contracts;
using SuiviEvaluation.Application.Domain;
using static SuiviEvaluation.Infrastructure.PackageOracle;

namespace SuiviEvaluation.Infrastructure;

/// <summary>Suivi-évaluation : lecture EF Core (V_SE_*, V_PR_*, V_BP_*), écriture par PKG_SE_SUIVI.</summary>
public sealed class SuiviRepository : ISuiviRepository
{
    private const string Pkg = "PKG_SE_SUIVI.";
    private readonly SuiviDbContext _db;
    private readonly PackageOracle _pkg;

    public SuiviRepository(SuiviDbContext db)
    {
        _db = db;
        _pkg = new PackageOracle(db);
    }

    // ---------------------------------------------------------------- Lecture

    public Task<List<ProjetSuivi>> ListerProjetsAsync(CancellationToken ct = default) =>
        _db.Projets.OrderBy(p => p.CodeDossier).ToListAsync(ct);

    public Task<List<ExerciceVote>> ListerExercicesAsync(CancellationToken ct = default) =>
        _db.Exercices.OrderBy(x => x.IdDossier).ThenBy(x => x.Exercice).ToListAsync(ct);

    public async Task<DonneesProjet?> ChargerProjetAsync(int idDossier, CancellationToken ct = default)
    {
        var projet = await _db.Projets.FirstOrDefaultAsync(p => p.IdDossier == idDossier, ct);
        if (projet is null) return null;

        var exercices = await _db.Exercices.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Exercice).ToListAsync(ct);
        var idsProg = exercices.Where(e => e.IdProgrammation is not null).Select(e => e.IdProgrammation!.Value).ToList();
        var activitesProg = await _db.ActivitesProgrammees.Where(a => idsProg.Contains(a.IdProgrammation)).ToListAsync(ct);
        var moyens = await _db.Moyens.Where(m => idsProg.Contains(m.IdProgrammation)).ToListAsync(ct);
        var calendrier = await _db.Calendrier.Where(c => idsProg.Contains(c.IdProgrammation)).ToListAsync(ct);

        var rapports = await _db.Rapports.Where(r => r.IdDossier == idDossier).OrderBy(r => r.Exercice).ThenBy(r => r.Trimestre).ToListAsync(ct);
        var idsRap = rapports.Select(r => r.IdRapport).ToList();
        var physique = await _db.Physique.Where(p => idsRap.Contains(p.IdRapport)).ToListAsync(ct);
        var balance = await _db.Balance.Where(p => idsRap.Contains(p.IdRapport)).ToListAsync(ct);
        foreach (var r in rapports)
        {
            r.Physique = physique.Where(p => p.IdRapport == r.IdRapport).ToList();
            r.Balance = balance.Where(p => p.IdRapport == r.IdRapport).ToList();
        }

        return new DonneesProjet
        {
            Projet = projet,
            Sources = await _db.SourcesProjet.Where(s => s.IdDossier == idDossier && s.Source != null).ToListAsync(ct),
            Activites = await _db.ActivitesProjet.Where(a => a.IdDossier == idDossier).OrderBy(a => a.Ordre).ToListAsync(ct),
            Rubriques = await _db.RubriquesProjet.Where(r => r.IdDossier == idDossier).ToListAsync(ct),
            Annees = await _db.AnneesProjet.Where(a => a.IdDossier == idDossier).OrderBy(a => a.Annee).ToListAsync(ct),
            Objectifs = await _db.Objectifs.Where(o => o.IdDossier == idDossier).OrderBy(o => o.Ordre).ToListAsync(ct),
            Extrants = await _db.Extrants.Where(o => o.IdDossier == idDossier).OrderBy(o => o.Ordre).ToListAsync(ct),
            Exercices = exercices,
            Programmations = exercices.Where(e => e.IdProgrammation is not null).ToDictionary(e => e.Exercice, e => new ProgrammationExercice
            {
                IdProgrammation = e.IdProgrammation!.Value,
                Exercice = e.Exercice,
                Activites = activitesProg.Where(a => a.IdProgrammation == e.IdProgrammation).OrderBy(a => a.NoActivite).ToList(),
                Moyens = moyens.Where(m => m.IdProgrammation == e.IdProgrammation).OrderBy(m => m.Ordre).ToList(),
                Calendrier = calendrier.Where(c => c.IdProgrammation == e.IdProgrammation).ToList(),
            }),
            Autorisations = await _db.Autorisations.Where(a => a.IdDossier == idDossier).OrderBy(a => a.DateAutorisation).ThenBy(a => a.IdAutorisation).ToListAsync(ct),
            Depenses = await _db.Depenses.Where(d => d.IdDossier == idDossier).OrderBy(d => d.DateDepense).ThenBy(d => d.IdDepense).ToListAsync(ct),
            Cheques = await _db.Cheques.Where(c => c.IdDossier == idDossier).ToListAsync(ct),
            Rapports = rapports,
            Nomenclature = await _db.Rubriques.OrderBy(r => r.Ordre).ToListAsync(ct),
            JournalDemarrage = await JournalAsync(ObjetHistorique.Demarrage, idDossier, ct),
        };
    }

    public Task<List<Rapport>> ListerRapportsAsync(int? idDossier = null, CancellationToken ct = default)
    {
        var q = _db.Rapports.AsQueryable();
        if (idDossier is not null) q = q.Where(r => r.IdDossier == idDossier);
        return q.OrderByDescending(r => r.DateModification).ToListAsync(ct);
    }

    public async Task<Rapport?> ObtenirRapportAsync(int idRapport, CancellationToken ct = default)
    {
        var r = await _db.Rapports.FirstOrDefaultAsync(x => x.IdRapport == idRapport, ct);
        if (r is null) return null;
        r.Textes = await _db.Textes.Where(x => x.IdRapport == idRapport).ToListAsync(ct);
        r.Physique = await _db.Physique.Where(x => x.IdRapport == idRapport).OrderBy(x => x.NoActivite).ToListAsync(ct);
        r.Balance = await _db.Balance.Where(x => x.IdRapport == idRapport).ToListAsync(ct);
        r.Annexes = await _db.Annexes.Where(x => x.IdRapport == idRapport).OrderBy(x => x.DateAjout).ToListAsync(ct);
        r.Journal = await JournalAsync(ObjetHistorique.Rapport, idRapport, ct);
        return r;
    }

    public Task<List<Autorisation>> ListerAutorisationsAsync(string? statut = null, CancellationToken ct = default)
    {
        var q = _db.Autorisations.AsQueryable();
        if (statut is not null) q = q.Where(a => a.Statut == statut);
        return q.OrderBy(a => a.DateSoumission).ToListAsync(ct);
    }

    public Task<Autorisation?> ObtenirAutorisationAsync(int id, CancellationToken ct = default) =>
        _db.Autorisations.FirstOrDefaultAsync(a => a.IdAutorisation == id, ct);

    public Task<List<Depense>> ListerDepensesAsync(string? statut = null, CancellationToken ct = default)
    {
        var q = _db.Depenses.AsQueryable();
        if (statut is not null) q = q.Where(a => a.Statut == statut);
        return q.OrderBy(a => a.DateSoumission).ToListAsync(ct);
    }

    public Task<Depense?> ObtenirDepenseAsync(int id, CancellationToken ct = default) =>
        _db.Depenses.FirstOrDefaultAsync(a => a.IdDepense == id, ct);

    public Task<List<HistoriqueSuivi>> JournalAsync(string objet, int idObjet, CancellationToken ct = default) =>
        _db.Historique.Where(h => h.Objet == objet && h.IdObjet == idObjet)
                      .OrderBy(h => h.DateAction).ThenBy(h => h.IdHistorique).ToListAsync(ct);

    public Task<List<GrilleSuivi>> ListerGrillesAsync(int? idRapport = null, CancellationToken ct = default)
    {
        var q = _db.Grilles.AsQueryable();
        if (idRapport is not null) q = q.Where(g => g.IdRapport == idRapport);
        return q.OrderByDescending(g => g.DateModification).ToListAsync(ct);
    }

    public Task<GrilleSuivi?> ObtenirGrilleAsync(int idGrille, CancellationToken ct = default) =>
        _db.Grilles.FirstOrDefaultAsync(g => g.IdGrille == idGrille, ct);

    public async Task<ContenuAnnexe?> LireAnnexeAsync(int idAnnexe, CancellationToken ct = default)
    {
        var conn = await _pkg.ConnexionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.BindByName = true;
        cmd.InitialLOBFetchSize = -1;
        cmd.CommandText = "SELECT a.nom_fichier, a.type_mime, a.contenu FROM tb_se_annexe a WHERE a.id_annexe = :id_annexe";
        cmd.Parameters.Add("id_annexe", OracleDbType.Int32, idAnnexe, ParameterDirection.Input);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        var contenu = r.IsDBNull(2) ? Array.Empty<byte>() : (byte[])r.GetValue(2);
        return new ContenuAnnexe(r.GetString(0), r.IsDBNull(1) ? "application/octet-stream" : r.GetString(1), contenu);
    }

    // --------------------------------------------------------------- Écriture

    private Task Appeler(string procedure, Action<OracleCommand> parametres, CancellationToken ct) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + procedure);
            parametres(cmd);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    private static void Acteur(OracleCommand cmd, Acteur a)
    {
        In(cmd, "p_acteur_id", OracleDbType.Varchar2, a.Id);
        In(cmd, "p_acteur_nom", OracleDbType.Varchar2, a.Nom);
    }

    public Task SaisirDemarrageAsync(int idDossier, DateTime date, string type, Acteur acteur, bool admin, CancellationToken ct = default) =>
        Appeler("SAISIR_DEMARRAGE", cmd =>
        {
            In(cmd, "p_id_dossier", OracleDbType.Int32, idDossier);
            In(cmd, "p_date", OracleDbType.Date, date.Date);
            In(cmd, "p_type", OracleDbType.Varchar2, type);
            Acteur(cmd, acteur);
            In(cmd, "p_admin", OracleDbType.Int32, admin ? 1 : 0);
        }, ct);

    public Task ActionDemarrageAsync(int idDossier, string action, string? commentaire, Acteur acteur, CancellationToken ct = default) =>
        Appeler("ACTION_DEMARRAGE", cmd =>
        {
            In(cmd, "p_id_dossier", OracleDbType.Int32, idDossier);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            Acteur(cmd, acteur);
        }, ct);

    public Task<int> EnregistrerAutorisationAsync(SaisieAutorisation s, Acteur acteur, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "ENREGISTRER_AUTORISATION");
            var id = cmd.Parameters.Add("p_id_autorisation", OracleDbType.Decimal, (object?)s.IdAutorisation ?? DBNull.Value, ParameterDirection.InputOutput);
            In(cmd, "p_id_dossier", OracleDbType.Int32, s.IdDossier);
            In(cmd, "p_exercice", OracleDbType.Varchar2, s.Exercice);
            In(cmd, "p_date", OracleDbType.Date, s.Date?.Date);
            In(cmd, "p_reference", OracleDbType.Varchar2, s.Reference);
            In(cmd, "p_source", OracleDbType.Varchar2, s.Source);
            In(cmd, "p_montant", OracleDbType.Decimal, s.Montant);
            In(cmd, "p_objet", OracleDbType.Varchar2, s.Objet);
            Acteur(cmd, acteur);
            In(cmd, "p_ministere", OracleDbType.Varchar2, acteur.Ministere);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task ActionAutorisationAsync(int id, string action, string? commentaire, Acteur acteur, CancellationToken ct = default) =>
        Appeler("ACTION_AUTORISATION", cmd =>
        {
            In(cmd, "p_id_autorisation", OracleDbType.Int32, id);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            Acteur(cmd, acteur);
        }, ct);

    public Task SupprimerAutorisationAsync(int id, CancellationToken ct = default) =>
        Appeler("SUPPRIMER_AUTORISATION", cmd => In(cmd, "p_id_autorisation", OracleDbType.Int32, id), ct);

    public Task<int> EnregistrerDepenseAsync(SaisieDepense s, Acteur acteur, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "ENREGISTRER_DEPENSE");
            var id = cmd.Parameters.Add("p_id_depense", OracleDbType.Decimal, (object?)s.IdDepense ?? DBNull.Value, ParameterDirection.InputOutput);
            In(cmd, "p_id_dossier", OracleDbType.Int32, s.IdDossier);
            In(cmd, "p_exercice", OracleDbType.Varchar2, s.Exercice);
            In(cmd, "p_date", OracleDbType.Date, s.Date?.Date);
            In(cmd, "p_reference", OracleDbType.Varchar2, s.Reference);
            In(cmd, "p_description", OracleDbType.Varchar2, s.Description);
            In(cmd, "p_beneficiaire", OracleDbType.Varchar2, s.Beneficiaire);
            In(cmd, "p_no_activite", OracleDbType.Int32, s.NoActivite);
            In(cmd, "p_rubrique", OracleDbType.Varchar2, s.Rubrique);
            In(cmd, "p_source", OracleDbType.Varchar2, s.Source);
            In(cmd, "p_montant", OracleDbType.Decimal, s.Montant);
            Acteur(cmd, acteur);
            In(cmd, "p_ministere", OracleDbType.Varchar2, acteur.Ministere);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task ActionDepenseAsync(int id, string action, string? commentaire, Acteur acteur, CancellationToken ct = default) =>
        Appeler("ACTION_DEPENSE", cmd =>
        {
            In(cmd, "p_id_depense", OracleDbType.Int32, id);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            Acteur(cmd, acteur);
        }, ct);

    public Task SupprimerDepenseAsync(int id, CancellationToken ct = default) =>
        Appeler("SUPPRIMER_DEPENSE", cmd => In(cmd, "p_id_depense", OracleDbType.Int32, id), ct);

    public Task MajChequeAsync(int idDossier, string exercice, string source, decimal montant, Acteur acteur, CancellationToken ct = default) =>
        Appeler("MAJ_CHEQUE", cmd =>
        {
            In(cmd, "p_id_dossier", OracleDbType.Int32, idDossier);
            In(cmd, "p_exercice", OracleDbType.Varchar2, exercice);
            In(cmd, "p_source", OracleDbType.Varchar2, source);
            In(cmd, "p_montant", OracleDbType.Decimal, montant);
            Acteur(cmd, acteur);
        }, ct);

    public Task<int> CreerRapportAsync(int idDossier, string type, string exercice, int? trimestre, Acteur acteur, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CREER_RAPPORT");
            In(cmd, "p_id_dossier", OracleDbType.Int32, idDossier);
            In(cmd, "p_type", OracleDbType.Varchar2, type);
            In(cmd, "p_exercice", OracleDbType.Varchar2, exercice);
            In(cmd, "p_trimestre", OracleDbType.Int32, trimestre);
            In(cmd, "p_promoteur_id", OracleDbType.Varchar2, acteur.Id);
            In(cmd, "p_promoteur_nom", OracleDbType.Varchar2, acteur.Nom);
            In(cmd, "p_ministere", OracleDbType.Varchar2, acteur.Ministere);
            var id = cmd.Parameters.Add("p_id_rapport", OracleDbType.Decimal, ParameterDirection.Output);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task EnregistrerRapportAsync(int idRapport, SaisieRapport s, CancellationToken ct = default) =>
        Appeler("MAJ_RAPPORT", cmd =>
        {
            In(cmd, "p_id_rapport", OracleDbType.Int32, idRapport);
            In(cmd, "p_collections", OracleDbType.Clob, s.CollectionsJson());
        }, ct);

    public Task ActionRapportAsync(int idRapport, string action, string? commentaire, Acteur acteur, CancellationToken ct = default) =>
        Appeler("ACTION_RAPPORT", cmd =>
        {
            In(cmd, "p_id_rapport", OracleDbType.Int32, idRapport);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            Acteur(cmd, acteur);
        }, ct);

    public Task SupprimerRapportAsync(int idRapport, CancellationToken ct = default) =>
        Appeler("SUPPRIMER_RAPPORT", cmd => In(cmd, "p_id_rapport", OracleDbType.Int32, idRapport), ct);

    public Task<int> AjouterAnnexeAsync(int idRapport, NouvelleAnnexe a, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "AJOUTER_ANNEXE");
            In(cmd, "p_id_rapport", OracleDbType.Int32, idRapport);
            In(cmd, "p_categorie", OracleDbType.Varchar2, a.Categorie);
            In(cmd, "p_nom_fichier", OracleDbType.Varchar2, a.NomFichier);
            In(cmd, "p_type_mime", OracleDbType.Varchar2, a.TypeMime);
            In(cmd, "p_contenu", OracleDbType.Blob, a.Contenu);
            In(cmd, "p_description", OracleDbType.Varchar2, a.Description);
            In(cmd, "p_ajoute_par", OracleDbType.Varchar2, a.AjoutePar);
            var id = cmd.Parameters.Add("p_id_annexe", OracleDbType.Decimal, ParameterDirection.Output);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task SupprimerAnnexeAsync(int idRapport, int idAnnexe, CancellationToken ct = default) =>
        Appeler("SUPPRIMER_ANNEXE", cmd =>
        {
            In(cmd, "p_id_rapport", OracleDbType.Int32, idRapport);
            In(cmd, "p_id_annexe", OracleDbType.Int32, idAnnexe);
        }, ct);

    public Task EnregistrerGrilleAsync(SaisieGrille s, CancellationToken ct = default) =>
        Appeler("MAJ_GRILLE", cmd =>
        {
            In(cmd, "p_id_grille", OracleDbType.Int32, s.IdGrille);
            In(cmd, "p_reference", OracleDbType.Clob, s.Reference);
            In(cmd, "p_historique", OracleDbType.Clob, s.Historique);
            In(cmd, "p_formule", OracleDbType.Int32, s.Formule);
            In(cmd, "p_docs_admin", OracleDbType.Varchar2, s.DocsAdmin.Count == 0 ? null : string.Join(",", s.DocsAdmin));
            In(cmd, "p_analyse_admin", OracleDbType.Clob, s.AnalyseAdmin);
            In(cmd, "p_docs_reporting", OracleDbType.Varchar2, s.DocsReporting.Count == 0 ? null : string.Join(",", s.DocsReporting));
            In(cmd, "p_analyse_reporting", OracleDbType.Clob, s.AnalyseReporting);
            In(cmd, "p_conclusion", OracleDbType.Clob, s.Conclusion);
            In(cmd, "p_recommandations", OracleDbType.Clob, s.Recommandations);
            In(cmd, "p_decision", OracleDbType.Varchar2, s.Decision);
        }, ct);

    public Task ActionGrilleAsync(int idGrille, string action, string? commentaire, Acteur acteur, CancellationToken ct = default) =>
        Appeler("ACTION_GRILLE", cmd =>
        {
            In(cmd, "p_id_grille", OracleDbType.Int32, idGrille);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            Acteur(cmd, acteur);
        }, ct);
}
