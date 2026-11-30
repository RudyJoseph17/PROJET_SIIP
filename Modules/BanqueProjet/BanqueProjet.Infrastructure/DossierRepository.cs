using System.Data;
using BanqueProjet.Application.Contracts;
using BanqueProjet.Application.Domain;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using static BanqueProjet.Infrastructure.PackageOracle;

namespace BanqueProjet.Infrastructure;

/// <summary>Dossiers de projet : lecture EF Core (V_BP_*), écriture par PKG_BP_DOSSIER.</summary>
public sealed class DossierRepository : IDossierRepository
{
    private const string Pkg = "PKG_BP_DOSSIER.";
    private readonly BanqueProjetDbContext _db;
    private readonly PackageOracle _pkg;

    public DossierRepository(BanqueProjetDbContext db)
    {
        _db = db;
        _pkg = new PackageOracle(db);
    }

    // ---------------------------------------------------------------- Lecture

    public Task<List<DossierProjet>> ListerAsync(IEnumerable<string>? statuts = null, CancellationToken ct = default)
    {
        var q = _db.Dossiers.AsQueryable();
        var liste = statuts?.ToList();
        if (liste is { Count: > 0 }) q = q.Where(d => liste.Contains(d.Statut));
        return q.OrderByDescending(d => d.DateModification).ToListAsync(ct);
    }

    public async Task<DossierProjet?> ObtenirAsync(int idDossier, CancellationToken ct = default)
    {
        var d = await _db.Dossiers.FirstOrDefaultAsync(x => x.IdDossier == idDossier, ct);
        if (d is null) return null;
        d.Objectifs = await _db.Objectifs.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        d.Effets = await _db.Effets.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        d.Extrants = await _db.Extrants.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        d.Sites = await _db.Sites.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        d.Emplois = await _db.Emplois.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        d.Activites = await _db.Activites.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        d.Couts = await _db.Couts.Where(x => x.IdDossier == idDossier).OrderBy(x => x.NoActivite).ThenBy(x => x.Ordre).ToListAsync(ct);
        d.Recurrents = await _db.Recurrents.Where(x => x.IdDossier == idDossier).ToListAsync(ct);
        d.Phases = await _db.Phases.Where(x => x.IdDossier == idDossier).ToListAsync(ct);
        d.Sources = await _db.Sources.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        d.Parties = await _db.Parties.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        d.Cadre = await _db.Cadre.Where(x => x.IdDossier == idDossier).ToListAsync(ct);
        d.Marches = await _db.Marches.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        d.Annexes = await _db.Annexes.Where(x => x.IdDossier == idDossier).OrderBy(x => x.DateAjout).ToListAsync(ct);
        d.Journal = await _db.Historique.Where(x => x.IdDossier == idDossier).OrderBy(x => x.DateAction).ThenBy(x => x.IdHistorique).ToListAsync(ct);
        return d;
    }

    public Task<List<ProjetEligible>> ListerProjetsEligiblesAsync(string? promoteurId, CancellationToken ct = default)
    {
        var q = _db.ProjetsEligibles.AsQueryable();
        if (promoteurId is not null) q = q.Where(p => p.PromoteurId == promoteurId);
        return q.OrderByDescending(p => p.DateValidationProjet).ToListAsync(ct);
    }

    public async Task<ContenuAnnexe?> LireAnnexeAsync(int idDossier, int idAnnexe, CancellationToken ct = default)
    {
        var conn = await _pkg.ConnexionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.BindByName = true;
        cmd.InitialLOBFetchSize = -1;
        cmd.CommandText = "SELECT a.nom_fichier, a.type_mime, a.contenu FROM tb_bp_annexe a " +
                          "WHERE a.id_annexe = :id_annexe AND a.id_dossier = :id_dossier";
        cmd.Parameters.Add("id_annexe", OracleDbType.Int32, idAnnexe, ParameterDirection.Input);
        cmd.Parameters.Add("id_dossier", OracleDbType.Int32, idDossier, ParameterDirection.Input);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        var contenu = r.IsDBNull(2) ? Array.Empty<byte>() : (byte[])r.GetValue(2);
        return new ContenuAnnexe(r.GetString(0), r.IsDBNull(1) ? "application/octet-stream" : r.GetString(1), contenu);
    }

    // --------------------------------------------------------------- Écriture

    public Task<int> CreerAsync(int idFiche, string promoteurId, string promoteurNom, string? ministere, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CREER_DOSSIER");
            In(cmd, "p_id_fiche", OracleDbType.Int32, idFiche);
            In(cmd, "p_promoteur_id", OracleDbType.Varchar2, promoteurId);
            In(cmd, "p_promoteur_nom", OracleDbType.Varchar2, promoteurNom);
            In(cmd, "p_ministere", OracleDbType.Varchar2, ministere);
            var id = cmd.Parameters.Add("p_id_dossier", OracleDbType.Decimal, ParameterDirection.Output);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task EnregistrerAsync(int idDossier, DossierSaisie s, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "MAJ_DOSSIER");
            In(cmd, "p_id_dossier", OracleDbType.Int32, idDossier);
            In(cmd, "p_id_grand_chantier", OracleDbType.Int32, s.IdGrandChantier);
            In(cmd, "p_id_programme_psdh", OracleDbType.Int32, s.IdProgrammePsdh);
            In(cmd, "p_id_sous_programme_psdh", OracleDbType.Int32, s.IdSousProgrammePsdh);
            In(cmd, "p_cible_prioritaire", OracleDbType.Varchar2, s.CiblePrioritaire);
            In(cmd, "p_id_programme_budg", OracleDbType.Int32, s.IdProgrammeBudg);
            In(cmd, "p_id_sous_programme_budg", OracleDbType.Int32, s.IdSousProgrammeBudg);
            In(cmd, "p_historique", OracleDbType.Clob, s.Historique);
            In(cmd, "p_justification", OracleDbType.Clob, s.Justification);
            In(cmd, "p_objectif_general", OracleDbType.Clob, s.ObjectifGeneral);
            In(cmd, "p_population_description", OracleDbType.Clob, s.PopulationDescription);
            In(cmd, "p_groupes_vulnerables", OracleDbType.Clob, s.GroupesVulnerables);
            In(cmd, "p_echelon", OracleDbType.Varchar2, s.Echelon);
            In(cmd, "p_type_localisation", OracleDbType.Varchar2, s.TypeLocalisation);
            In(cmd, "p_gps", OracleDbType.Varchar2, s.Gps);
            In(cmd, "p_duree_mois", OracleDbType.Int32, s.DureeMois);
            In(cmd, "p_biens_services_locaux", OracleDbType.Clob, s.BiensServicesLocaux);
            In(cmd, "p_benefices_indirects", OracleDbType.Clob, s.BeneficesIndirects);
            In(cmd, "p_genre", OracleDbType.Clob, s.Genre);
            In(cmd, "p_aucun_recurrent", OracleDbType.Int32, s.AucunRecurrent ? 1 : 0);
            In(cmd, "p_structure_execution", OracleDbType.Clob, s.StructureExecution);
            In(cmd, "p_structure_post_projet", OracleDbType.Clob, s.StructurePostProjet);
            In(cmd, "p_accords_prealables", OracleDbType.Varchar2, s.AccordsPrealables);
            In(cmd, "p_lois_decrets", OracleDbType.Clob, s.LoisDecrets);
            In(cmd, "p_aspects_juridiques", OracleDbType.Clob, s.AspectsJuridiques);
            In(cmd, "p_aucun_marche", OracleDbType.Int32, s.AucunMarche ? 1 : 0);
            In(cmd, "p_conclusion_rappel", OracleDbType.Clob, s.ConclusionRappel);
            In(cmd, "p_conclusion_motifs", OracleDbType.Clob, s.ConclusionMotifs);
            In(cmd, "p_collections", OracleDbType.Clob, s.CollectionsJson());
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task SupprimerAsync(int idDossier, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "SUPPRIMER_DOSSIER");
            In(cmd, "p_id_dossier", OracleDbType.Int32, idDossier);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task<int> AjouterAnnexeAsync(int idDossier, NouvelleAnnexe a, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "AJOUTER_ANNEXE");
            In(cmd, "p_id_dossier", OracleDbType.Int32, idDossier);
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

    public Task SupprimerAnnexeAsync(int idDossier, int idAnnexe, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "SUPPRIMER_ANNEXE");
            In(cmd, "p_id_dossier", OracleDbType.Int32, idDossier);
            In(cmd, "p_id_annexe", OracleDbType.Int32, idAnnexe);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task ChangerStatutAsync(int idDossier, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CHANGER_STATUT");
            In(cmd, "p_id_dossier", OracleDbType.Int32, idDossier);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteurId);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteurNom);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);
}
