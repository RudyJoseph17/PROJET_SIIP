using System.Data;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using Programmation.Application.Contracts;
using Programmation.Application.Domain;
using static Programmation.Infrastructure.PackageOracle;

namespace Programmation.Infrastructure;

/// <summary>Programmations : lecture EF Core (V_PR_*), écriture par PKG_PR_PROGRAMMATION.</summary>
public sealed class ProgrammationRepository : IProgrammationRepository
{
    private const string Pkg = "PKG_PR_PROGRAMMATION.";
    private readonly ProgrammationDbContext _db;
    private readonly PackageOracle _pkg;

    public ProgrammationRepository(ProgrammationDbContext db)
    {
        _db = db;
        _pkg = new PackageOracle(db);
    }

    // ---------------------------------------------------------------- Lecture

    public Task<List<ProgrammationAnnuelle>> ListerAsync(string? exercice = null, CancellationToken ct = default)
    {
        var q = _db.Programmations.AsQueryable();
        if (exercice is not null) q = q.Where(p => p.Exercice == exercice);
        return q.OrderByDescending(p => p.DateModification).ToListAsync(ct);
    }

    public async Task<ProgrammationAnnuelle?> ObtenirAsync(int id, CancellationToken ct = default)
    {
        var p = await _db.Programmations.FirstOrDefaultAsync(x => x.IdProgrammation == id, ct);
        if (p is null) return null;
        p.Activites = await _db.Activites.Where(x => x.IdProgrammation == id).OrderBy(x => x.NoActivite).ToListAsync(ct);
        p.Moyens = await _db.Moyens.Where(x => x.IdProgrammation == id).OrderBy(x => x.Ordre).ToListAsync(ct);
        p.Calendrier = await _db.Calendrier.Where(x => x.IdProgrammation == id).ToListAsync(ct);
        p.Roles = await _db.Roles.Where(x => x.IdProgrammation == id).OrderBy(x => x.Ordre).ToListAsync(ct);
        p.Agents = await _db.Agents.Where(x => x.IdProgrammation == id).OrderBy(x => x.Ordre).ToListAsync(ct);
        p.Risques = await _db.Risques.Where(x => x.IdProgrammation == id).OrderBy(x => x.Ordre).ToListAsync(ct);
        p.Annexes = await _db.Annexes.Where(x => x.IdProgrammation == id).OrderBy(x => x.DateAjout).ToListAsync(ct);
        p.Journal = await _db.Historique.Where(x => x.IdProgrammation == id).OrderBy(x => x.DateAction).ThenBy(x => x.IdHistorique).ToListAsync(ct);
        return p;
    }

    public Task<List<ProgrammationAnnuelle>> ListerVersionsAsync(int idDossier, string exercice, CancellationToken ct = default) =>
        _db.Programmations.Where(p => p.IdDossier == idDossier && p.Exercice == exercice)
                          .OrderByDescending(p => p.NumVersion).ToListAsync(ct);

    public Task<List<ProjetInscrit>> ListerProjetsAsync(string? promoteurId, CancellationToken ct = default)
    {
        var q = _db.Projets.AsQueryable();
        if (promoteurId is not null) q = q.Where(p => p.PromoteurId == promoteurId);
        return q.OrderByDescending(p => p.DateInscription).ToListAsync(ct);
    }

    public async Task<ProjetInscrit?> ObtenirProjetAsync(int idDossier, CancellationToken ct = default)
    {
        var p = await _db.Projets.FirstOrDefaultAsync(x => x.IdDossier == idDossier, ct);
        if (p is null) return null;
        p.Activites = await _db.ActivitesProjet.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        p.Parties = await _db.PartiesProjet.Where(x => x.IdDossier == idDossier).OrderBy(x => x.Ordre).ToListAsync(ct);
        return p;
    }

    public Task<AnnexePr?> ObtenirAnnexeAsync(int idAnnexe, CancellationToken ct = default) =>
        _db.Annexes.FirstOrDefaultAsync(a => a.IdAnnexe == idAnnexe, ct);

    public async Task<ContenuAnnexe?> LireAnnexeAsync(int idAnnexe, CancellationToken ct = default)
    {
        var conn = await _pkg.ConnexionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.BindByName = true;
        cmd.InitialLOBFetchSize = -1;
        cmd.CommandText = "SELECT a.nom_fichier, a.type_mime, a.contenu FROM tb_pr_annexe a WHERE a.id_annexe = :id_annexe";
        cmd.Parameters.Add("id_annexe", OracleDbType.Int32, idAnnexe, ParameterDirection.Input);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        var contenu = r.IsDBNull(2) ? Array.Empty<byte>() : (byte[])r.GetValue(2);
        return new ContenuAnnexe(r.GetString(0), r.IsDBNull(1) ? "application/octet-stream" : r.GetString(1), contenu);
    }

    // --------------------------------------------------------------- Écriture

    public Task<int> CreerAsync(NouvelleProgrammation n, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CREER_PROGRAMMATION");
            In(cmd, "p_id_dossier", OracleDbType.Int32, n.IdDossier);
            In(cmd, "p_exercice", OracleDbType.Varchar2, n.Exercice);
            In(cmd, "p_promoteur_id", OracleDbType.Varchar2, n.PromoteurId);
            In(cmd, "p_promoteur_nom", OracleDbType.Varchar2, n.PromoteurNom);
            In(cmd, "p_ministere", OracleDbType.Varchar2, n.Ministere);
            In(cmd, "p_resp_nom", OracleDbType.Varchar2, n.RespNom);
            In(cmd, "p_resp_prenom", OracleDbType.Varchar2, n.RespPrenom);
            In(cmd, "p_resp_courriel", OracleDbType.Varchar2, n.RespCourriel);
            In(cmd, "p_resp_telephone", OracleDbType.Varchar2, n.RespTelephone);
            var id = cmd.Parameters.Add("p_id_programmation", OracleDbType.Decimal, ParameterDirection.Output);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task EnregistrerAsync(int id, ProgrammationSaisie s, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "MAJ_PROGRAMMATION");
            In(cmd, "p_id_programmation", OracleDbType.Int32, id);
            In(cmd, "p_code_externe", OracleDbType.Varchar2, s.CodeExterne);
            In(cmd, "p_resp_nom", OracleDbType.Varchar2, s.RespNom);
            In(cmd, "p_resp_prenom", OracleDbType.Varchar2, s.RespPrenom);
            In(cmd, "p_resp_titre", OracleDbType.Varchar2, s.RespTitre);
            In(cmd, "p_resp_tel_bureau", OracleDbType.Varchar2, s.RespTelBureau);
            In(cmd, "p_resp_cellulaire", OracleDbType.Varchar2, s.RespCellulaire);
            In(cmd, "p_resp_courriel", OracleDbType.Varchar2, s.RespCourriel);
            In(cmd, "p_motif_version", OracleDbType.Clob, s.MotifVersion);
            In(cmd, "p_contexte", OracleDbType.Clob, s.Contexte);
            In(cmd, "p_progres", OracleDbType.Clob, s.Progres);
            In(cmd, "p_obstacles", OracleDbType.Clob, s.Obstacles);
            In(cmd, "p_objectif_exercice", OracleDbType.Clob, s.ObjectifExercice);
            In(cmd, "p_comite", OracleDbType.Clob, s.Comite);
            In(cmd, "p_cadres_reference", OracleDbType.Clob, s.CadresReference);
            In(cmd, "p_methodes_suivi", OracleDbType.Clob, s.MethodesSuivi);
            In(cmd, "p_justification_ecart", OracleDbType.Clob, s.JustificationEcart);
            In(cmd, "p_collections", OracleDbType.Clob, s.CollectionsJson());
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task SupprimerAsync(int id, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "SUPPRIMER_PROGRAMMATION");
            In(cmd, "p_id_programmation", OracleDbType.Int32, id);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task ChangerStatutAsync(int id, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CHANGER_STATUT");
            In(cmd, "p_id_programmation", OracleDbType.Int32, id);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteurId);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteurNom);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task<int> NouvelleVersionAsync(int id, string type, string? motif, string acteurId, string acteurNom, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "NOUVELLE_VERSION");
            In(cmd, "p_id_programmation", OracleDbType.Int32, id);
            In(cmd, "p_type", OracleDbType.Varchar2, type);
            In(cmd, "p_motif", OracleDbType.Clob, motif);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteurId);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteurNom);
            var nouvelle = cmd.Parameters.Add("p_id_nouvelle", OracleDbType.Decimal, ParameterDirection.Output);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)nouvelle.Value).ToInt32();
        }, ct);

    public Task<int> AjouterAnnexeAsync(int? idProgrammation, int? idDecaissement, NouvelleAnnexe a, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "AJOUTER_ANNEXE");
            In(cmd, "p_id_programmation", OracleDbType.Int32, idProgrammation);
            In(cmd, "p_id_decaissement", OracleDbType.Int32, idDecaissement);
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

    public Task SupprimerAnnexeAsync(int? idProgrammation, int? idDecaissement, int idAnnexe, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "SUPPRIMER_ANNEXE");
            In(cmd, "p_id_programmation", OracleDbType.Int32, idProgrammation);
            In(cmd, "p_id_decaissement", OracleDbType.Int32, idDecaissement);
            In(cmd, "p_id_annexe", OracleDbType.Int32, idAnnexe);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);
}
