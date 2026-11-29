using System.Data;
using BanqueProjet.Application.Contracts;
using BanqueProjet.Application.Domain;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using static BanqueProjet.Infrastructure.PackageOracle;

namespace BanqueProjet.Infrastructure;

/// <summary>Grilles d'analyse : lecture EF Core (V_BP_GRILLE*), écriture par PKG_BP_DOSSIER.</summary>
public sealed class GrilleRepository : IGrilleRepository
{
    private const string Pkg = "PKG_BP_DOSSIER.";
    private readonly BanqueProjetDbContext _db;
    private readonly PackageOracle _pkg;

    public GrilleRepository(BanqueProjetDbContext db)
    {
        _db = db;
        _pkg = new PackageOracle(db);
    }

    public Task<List<GrilleDossier>> ListerAsync(int? idDossier = null, CancellationToken ct = default)
    {
        var q = _db.Grilles.AsQueryable();
        if (idDossier is not null) q = q.Where(g => g.IdDossier == idDossier);
        return q.OrderByDescending(g => g.DateReceptionDip).ThenByDescending(g => g.Numero).ToListAsync(ct);
    }

    public async Task<GrilleDossier?> ObtenirAsync(int idGrille, CancellationToken ct = default)
    {
        var g = await _db.Grilles.FirstOrDefaultAsync(x => x.IdGrille == idGrille, ct);
        if (g is null) return null;
        g.Reponses = await _db.Reponses.Where(r => r.IdGrille == idGrille).OrderBy(r => r.Numero).ToListAsync(ct);
        return g;
    }

    public Task EnregistrerAsync(SaisieGrille s, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            foreach (var r in s.Reponses)
            {
                await using var cmd = Proc(tx, Pkg + "REPONDRE");
                In(cmd, "p_id_grille", OracleDbType.Int32, s.IdGrille);
                In(cmd, "p_numero", OracleDbType.Int32, r.Numero);
                In(cmd, "p_reponse", OracleDbType.Varchar2, r.Reponse);
                In(cmd, "p_commentaire", OracleDbType.Varchar2, r.Commentaire);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            await using (var cmd = Proc(tx, Pkg + "MAJ_GRILLE"))
            {
                In(cmd, "p_id_grille", OracleDbType.Int32, s.IdGrille);
                In(cmd, "p_commentaires_description", OracleDbType.Clob, s.CommentairesDescription);
                In(cmd, "p_commentaires_generaux", OracleDbType.Clob, s.CommentairesGeneraux);
                In(cmd, "p_decision", OracleDbType.Varchar2, s.Decision);
                In(cmd, "p_recommandations", OracleDbType.Clob, s.Recommandations);
                await cmd.ExecuteNonQueryAsync(ct);
            }
            return 0;
        }, ct);

    public Task ExecuterActionAsync(int idGrille, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "ACTION_GRILLE");
            In(cmd, "p_id_grille", OracleDbType.Int32, idGrille);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteurId);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteurNom);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);
}

/// <summary>Référentiels, nomenclature, questions et lieux : lecture EF Core, écriture par PKG_BP_REFERENTIEL.</summary>
public sealed class ReferentielRepository : IReferentielRepository
{
    private const string Pkg = "PKG_BP_REFERENTIEL.";
    private readonly BanqueProjetDbContext _db;
    private readonly PackageOracle _pkg;

    public ReferentielRepository(BanqueProjetDbContext db)
    {
        _db = db;
        _pkg = new PackageOracle(db);
    }

    public Task<List<ElementReferentiel>> ListerAsync(string? domaine = null, CancellationToken ct = default)
    {
        var q = _db.Referentiels.AsQueryable();
        if (domaine is not null) q = q.Where(r => r.Domaine == domaine);
        return q.OrderBy(r => r.Ordre).ThenBy(r => r.Code).ThenBy(r => r.Libelle).ToListAsync(ct);
    }

    public Task<ElementReferentiel?> ObtenirAsync(int idReferentiel, CancellationToken ct = default) =>
        _db.Referentiels.FirstOrDefaultAsync(r => r.IdReferentiel == idReferentiel, ct);

    public Task<int> EnregistrerAsync(ElementReferentiel e, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "ENREGISTRER");
            var id = cmd.Parameters.Add("p_id_referentiel", OracleDbType.Decimal,
                e.IdReferentiel > 0 ? e.IdReferentiel : DBNull.Value, ParameterDirection.InputOutput);
            In(cmd, "p_domaine", OracleDbType.Varchar2, e.Domaine);
            In(cmd, "p_niveau", OracleDbType.Varchar2, e.Niveau);
            In(cmd, "p_code", OracleDbType.Varchar2, e.Code);
            In(cmd, "p_libelle", OracleDbType.Varchar2, e.Libelle);
            In(cmd, "p_id_parent", OracleDbType.Int32, e.IdParent);
            In(cmd, "p_ministere", OracleDbType.Varchar2, e.Ministere);
            In(cmd, "p_ordre", OracleDbType.Int32, e.Ordre);
            In(cmd, "p_actif", OracleDbType.Int32, e.Actif ? 1 : 0);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task SupprimerAsync(int idReferentiel, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "SUPPRIMER");
            In(cmd, "p_id_referentiel", OracleDbType.Int32, idReferentiel);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task<List<Rubrique>> ListerRubriquesAsync(CancellationToken ct = default) =>
        _db.Rubriques.Where(r => r.Actif).OrderBy(r => r.Ordre).ToListAsync(ct);

    public Task<List<QuestionGrille>> ListerQuestionsAsync(CancellationToken ct = default) =>
        _db.Questions.OrderBy(q => q.Numero).ToListAsync(ct);

    public Task<int> EnregistrerQuestionAsync(QuestionGrille q, bool nouvelle, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "ENREGISTRER_QUESTION");
            var num = cmd.Parameters.Add("p_numero", OracleDbType.Decimal, nouvelle ? DBNull.Value : q.Numero, ParameterDirection.InputOutput);
            In(cmd, "p_partie", OracleDbType.Varchar2, q.Partie);
            In(cmd, "p_libelle", OracleDbType.Varchar2, q.Libelle);
            In(cmd, "p_actif", OracleDbType.Int32, q.Actif ? 1 : 0);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)num.Value).ToInt32();
        }, ct);

    public Task<List<Lieu>> ListerLieuxAsync(CancellationToken ct = default) =>
        _db.Lieux.OrderBy(l => l.Ordre).ToListAsync(ct);
}
