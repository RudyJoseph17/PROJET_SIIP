using System.Data;
using IdentificationProjet.Application.Contracts;
using IdentificationProjet.Application.Domain;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using static IdentificationProjet.Infrastructure.PackageOracle;

namespace IdentificationProjet.Infrastructure;

/// <summary>Référentiel géographique : lecture EF Core (vues), écriture par PKG_IP_LIEU.</summary>
public sealed class LieuRepository : ILieuRepository
{
    private const string Pkg = "PKG_IP_LIEU.";
    private readonly IdentificationProjetDbContext _db;
    private readonly PackageOracle _pkg;

    public LieuRepository(IdentificationProjetDbContext db)
    {
        _db = db;
        _pkg = new PackageOracle(db);
    }

    public Task<List<LieuAdmin>> ListerAsync(CancellationToken ct = default) =>
        _db.LieuxAdmin.OrderBy(l => l.IdParent).ThenBy(l => l.Ordre).ThenBy(l => l.Libelle).ToListAsync(ct);

    public Task<LieuAdmin?> TrouverAsync(int idLieu, CancellationToken ct = default) =>
        _db.LieuxAdmin.FirstOrDefaultAsync(l => l.IdLieu == idLieu, ct);

    public Task<List<HistoriqueLieu>> HistoriqueAsync(int idLieu, CancellationToken ct = default) =>
        _db.HistoriqueLieux.Where(h => h.IdLieu == idLieu)
                           .OrderByDescending(h => h.DateAction).ThenByDescending(h => h.IdHistorique)
                           .ToListAsync(ct);

    public Task<int> CreerAsync(string niveau, string libelle, int? idParent, int? ordre, Acteur acteur, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CREER");
            In(cmd, "p_niveau", OracleDbType.Varchar2, niveau);
            In(cmd, "p_libelle", OracleDbType.Varchar2, libelle);
            In(cmd, "p_id_parent", OracleDbType.Int32, idParent);
            In(cmd, "p_ordre", OracleDbType.Int32, ordre);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteur.Id);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteur.Nom);
            var id = cmd.Parameters.Add("p_id_lieu", OracleDbType.Decimal, ParameterDirection.Output);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task ModifierAsync(int idLieu, string libelle, int? idParent, int? ordre, Acteur acteur, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "MODIFIER");
            In(cmd, "p_id_lieu", OracleDbType.Int32, idLieu);
            In(cmd, "p_libelle", OracleDbType.Varchar2, libelle);
            In(cmd, "p_id_parent", OracleDbType.Int32, idParent);
            In(cmd, "p_ordre", OracleDbType.Int32, ordre);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteur.Id);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteur.Nom);
            await cmd.ExecuteNonQueryAsync(ct);
            return true;
        }, ct);

    public Task ChangerStatutAsync(int idLieu, bool actif, Acteur acteur, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CHANGER_STATUT");
            In(cmd, "p_id_lieu", OracleDbType.Int32, idLieu);
            In(cmd, "p_actif", OracleDbType.Int32, actif ? 1 : 0);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteur.Id);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteur.Nom);
            await cmd.ExecuteNonQueryAsync(ct);
            return true;
        }, ct);
}
