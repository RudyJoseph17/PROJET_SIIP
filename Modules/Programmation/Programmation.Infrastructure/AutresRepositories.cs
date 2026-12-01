using System.Data;
using Microsoft.EntityFrameworkCore;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using Programmation.Application.Contracts;
using Programmation.Application.Domain;
using static Programmation.Infrastructure.PackageOracle;

namespace Programmation.Infrastructure;

/// <summary>Demandes de décaissement : lecture EF Core (V_PR_DECAISSEMENT), écriture par PKG_PR_PROGRAMMATION.</summary>
public sealed class DecaissementRepository : IDecaissementRepository
{
    private const string Pkg = "PKG_PR_PROGRAMMATION.";
    private readonly ProgrammationDbContext _db;
    private readonly PackageOracle _pkg;

    public DecaissementRepository(ProgrammationDbContext db)
    {
        _db = db;
        _pkg = new PackageOracle(db);
    }

    public Task<List<Decaissement>> ListerAsync(CancellationToken ct = default) =>
        _db.Decaissements.OrderByDescending(d => d.DateModification).ToListAsync(ct);

    public async Task<Decaissement?> ObtenirAsync(int id, CancellationToken ct = default)
    {
        var d = await _db.Decaissements.FirstOrDefaultAsync(x => x.IdDecaissement == id, ct);
        if (d is null) return null;
        d.Annexes = await _db.Annexes.Where(x => x.IdDecaissement == id).OrderBy(x => x.DateAjout).ToListAsync(ct);
        d.Journal = await _db.Historique.Where(x => x.IdDecaissement == id).OrderBy(x => x.DateAction).ThenBy(x => x.IdHistorique).ToListAsync(ct);
        return d;
    }

    public Task<int> CreerAsync(int idProgrammation, string acteurId, string acteurNom, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CREER_DECAISSEMENT");
            In(cmd, "p_id_programmation", OracleDbType.Int32, idProgrammation);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteurId);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteurNom);
            var id = cmd.Parameters.Add("p_id_decaissement", OracleDbType.Decimal, ParameterDirection.Output);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task ChangerStatutAsync(int id, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CHANGER_STATUT_DECAISSEMENT");
            In(cmd, "p_id_decaissement", OracleDbType.Int32, id);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteurId);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteurNom);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task SupprimerAsync(int id, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "SUPPRIMER_DECAISSEMENT");
            In(cmd, "p_id_decaissement", OracleDbType.Int32, id);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);
}

/// <summary>Grilles d'analyse : lecture EF Core (V_PR_GRILLE*), écriture par PKG_PR_PROGRAMMATION.</summary>
public sealed class GrilleRepository : IGrilleRepository
{
    private const string Pkg = "PKG_PR_PROGRAMMATION.";
    private readonly ProgrammationDbContext _db;
    private readonly PackageOracle _pkg;

    public GrilleRepository(ProgrammationDbContext db)
    {
        _db = db;
        _pkg = new PackageOracle(db);
    }

    public Task<List<GrilleAnalyse>> ListerAsync(string? domaine = null, int? idObjet = null, CancellationToken ct = default)
    {
        var q = _db.Grilles.AsQueryable();
        if (domaine is not null) q = q.Where(g => g.Domaine == domaine);
        if (idObjet is not null) q = q.Where(g => g.IdProgrammation == idObjet || g.IdDecaissement == idObjet);
        return q.OrderByDescending(g => g.DateReceptionDip).ThenByDescending(g => g.Numero).ToListAsync(ct);
    }

    public async Task<GrilleAnalyse?> ObtenirAsync(int idGrille, CancellationToken ct = default)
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

/// <summary>Campagnes, montants votés, critères des grilles : lecture EF Core, écriture par PKG_PR_BUDGET.</summary>
public sealed class BudgetRepository : IBudgetRepository
{
    private const string Pkg = "PKG_PR_BUDGET.";
    private readonly ProgrammationDbContext _db;
    private readonly PackageOracle _pkg;

    public BudgetRepository(ProgrammationDbContext db)
    {
        _db = db;
        _pkg = new PackageOracle(db);
    }

    // ------------------------------------------------------------- Campagnes

    public Task<List<Campagne>> ListerCampagnesAsync(CancellationToken ct = default) =>
        _db.Campagnes.OrderByDescending(c => c.Exercice).ThenByDescending(c => c.DateOuverture).ToListAsync(ct);

    public Task<int> OuvrirCampagneAsync(string exercice, string type, string? libelle, DateTime dateLimite, string acteurId, string acteurNom, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "OUVRIR_CAMPAGNE");
            In(cmd, "p_exercice", OracleDbType.Varchar2, exercice);
            In(cmd, "p_type", OracleDbType.Varchar2, type);
            In(cmd, "p_libelle", OracleDbType.Varchar2, libelle);
            In(cmd, "p_date_limite", OracleDbType.Date, dateLimite);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteurId);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteurNom);
            var id = cmd.Parameters.Add("p_id_campagne", OracleDbType.Decimal, ParameterDirection.Output);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task ModifierEcheanceAsync(int idCampagne, DateTime dateLimite, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "MODIFIER_ECHEANCE");
            In(cmd, "p_id_campagne", OracleDbType.Int32, idCampagne);
            In(cmd, "p_date_limite", OracleDbType.Date, dateLimite);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task CloreCampagneAsync(int idCampagne, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "CLORE_CAMPAGNE");
            In(cmd, "p_id_campagne", OracleDbType.Int32, idCampagne);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    // ------------------------------------------------------------- Votes

    public Task<List<VoteBudget>> ListerVotesAsync(string? exercice = null, int? idDossier = null, CancellationToken ct = default)
    {
        var q = _db.Votes.AsQueryable();
        if (exercice is not null) q = q.Where(v => v.Exercice == exercice);
        if (idDossier is not null) q = q.Where(v => v.IdDossier == idDossier);
        return q.OrderByDescending(v => v.Exercice).ThenBy(v => v.IdDossier).ThenByDescending(v => v.Numero).ToListAsync(ct);
    }

    public Task<VoteBudget?> ObtenirVoteAsync(int idVote, CancellationToken ct = default) =>
        _db.Votes.FirstOrDefaultAsync(v => v.IdVote == idVote, ct);

    public Task<int> EnregistrerVoteAsync(SaisieVote s, string acteurId, string acteurNom, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "ENREGISTRER_VOTE");
            In(cmd, "p_id_dossier", OracleDbType.Int32, s.IdDossier);
            In(cmd, "p_exercice", OracleDbType.Varchar2, s.Exercice);
            In(cmd, "p_reference_loi", OracleDbType.Varchar2, s.ReferenceLoi);
            In(cmd, "p_code_pip", OracleDbType.Varchar2, s.CodePip);
            foreach (var src in Listes.Sources)
                In(cmd, "p_" + src.Code.ToLowerInvariant(), OracleDbType.Decimal, s.Montant(src.Code));
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteurId);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteurNom);
            var id = cmd.Parameters.Add("p_id_vote", OracleDbType.Decimal, ParameterDirection.Output);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)id.Value).ToInt32();
        }, ct);

    public Task ActionVoteAsync(int idVote, string action, string? commentaire, string acteurId, string acteurNom, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "ACTION_VOTE");
            In(cmd, "p_id_vote", OracleDbType.Int32, idVote);
            In(cmd, "p_action", OracleDbType.Varchar2, action);
            In(cmd, "p_commentaire", OracleDbType.Varchar2, commentaire);
            In(cmd, "p_acteur_id", OracleDbType.Varchar2, acteurId);
            In(cmd, "p_acteur_nom", OracleDbType.Varchar2, acteurNom);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    public Task SupprimerVoteAsync(int idVote, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "SUPPRIMER_VOTE");
            In(cmd, "p_id_vote", OracleDbType.Int32, idVote);
            await cmd.ExecuteNonQueryAsync(ct);
            return 0;
        }, ct);

    // ------------------------------------------------------------- Référentiels

    public Task<List<Rubrique>> ListerRubriquesAsync(CancellationToken ct = default) =>
        _db.Rubriques.OrderBy(r => r.Ordre).ToListAsync(ct);

    public Task<List<QuestionGrille>> ListerQuestionsAsync(string? domaine = null, CancellationToken ct = default)
    {
        var q = _db.Questions.AsQueryable();
        if (domaine is not null) q = q.Where(x => x.Domaine == domaine);
        return q.OrderBy(x => x.Domaine).ThenBy(x => x.Numero).ToListAsync(ct);
    }

    public Task<int> EnregistrerQuestionAsync(QuestionGrille question, bool nouvelle, CancellationToken ct = default) =>
        _pkg.ExecuterAsync(async tx =>
        {
            await using var cmd = Proc(tx, Pkg + "ENREGISTRER_QUESTION");
            In(cmd, "p_domaine", OracleDbType.Varchar2, question.Domaine);
            var numero = cmd.Parameters.Add("p_numero", OracleDbType.Decimal, nouvelle ? DBNull.Value : question.Numero, ParameterDirection.InputOutput);
            In(cmd, "p_partie", OracleDbType.Varchar2, question.Partie);
            In(cmd, "p_libelle", OracleDbType.Varchar2, question.Libelle);
            In(cmd, "p_origine", OracleDbType.Varchar2, question.Origine);
            In(cmd, "p_actif", OracleDbType.Int32, question.Actif ? 1 : 0);
            await cmd.ExecuteNonQueryAsync(ct);
            return ((OracleDecimal)numero.Value).ToInt32();
        }, ct);
}
