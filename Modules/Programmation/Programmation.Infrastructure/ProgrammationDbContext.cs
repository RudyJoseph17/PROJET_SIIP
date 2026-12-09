using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Programmation.Application.Domain;

namespace Programmation.Infrastructure;

/// <summary>
/// Contexte EF Core en LECTURE SEULE : chaque entité est mappée sur une vue V_PR_*
/// (scripts du dossier Modules/Programmation/Database, pas de migration EF).
/// Toutes les écritures passent par PKG_PR_PROGRAMMATION et PKG_PR_BUDGET.
/// </summary>
public class ProgrammationDbContext : DbContext
{
    public ProgrammationDbContext(DbContextOptions<ProgrammationDbContext> options) : base(options)
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    public DbSet<ProgrammationAnnuelle> Programmations => Set<ProgrammationAnnuelle>();
    public DbSet<ActivitePr> Activites => Set<ActivitePr>();
    public DbSet<MoyenPr> Moyens => Set<MoyenPr>();
    public DbSet<CalendrierPr> Calendrier => Set<CalendrierPr>();
    public DbSet<RolePr> Roles => Set<RolePr>();
    public DbSet<AgentPr> Agents => Set<AgentPr>();
    public DbSet<RisquePr> Risques => Set<RisquePr>();
    public DbSet<AnnexePr> Annexes => Set<AnnexePr>();
    public DbSet<HistoriquePr> Historique => Set<HistoriquePr>();
    public DbSet<ProjetInscrit> Projets => Set<ProjetInscrit>();
    public DbSet<ActiviteProjet> ActivitesProjet => Set<ActiviteProjet>();
    public DbSet<PartieProjet> PartiesProjet => Set<PartieProjet>();
    public DbSet<GrilleAnalyse> Grilles => Set<GrilleAnalyse>();
    public DbSet<ReponseGrille> Reponses => Set<ReponseGrille>();
    public DbSet<QuestionGrille> Questions => Set<QuestionGrille>();
    public DbSet<Campagne> Campagnes => Set<Campagne>();
    public DbSet<VoteBudget> Votes => Set<VoteBudget>();
    public DbSet<Decaissement> Decaissements => Set<Decaissement>();
    public DbSet<Rubrique> Rubriques => Set<Rubrique>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Éléments de contrôle calculés en .NET à partir de la colonne MANQUES : ce ne sont pas des entités
        b.Ignore<Manque>();
        b.Ignore<SourceFin>();
        b.Entity<ProgrammationAnnuelle>(e =>
        {
            e.ToView("V_PR_PROGRAMMATION").HasKey(x => x.IdProgrammation);
            e.Ignore(x => x.Activites); e.Ignore(x => x.Moyens); e.Ignore(x => x.Calendrier); e.Ignore(x => x.Roles);
            e.Ignore(x => x.Agents); e.Ignore(x => x.Risques); e.Ignore(x => x.Annexes); e.Ignore(x => x.Journal);
        });
        b.Entity<ActivitePr>().ToView("V_PR_ACTIVITE").HasKey(x => new { x.IdProgrammation, x.NoActivite });
        b.Entity<MoyenPr>().ToView("V_PR_MOYEN").HasKey(x => new { x.IdProgrammation, x.Ordre });
        b.Entity<CalendrierPr>().ToView("V_PR_CALENDRIER").HasKey(x => new { x.IdProgrammation, x.Categorie, x.Groupe });
        b.Entity<RolePr>().ToView("V_PR_ROLE").HasKey(x => new { x.IdProgrammation, x.Ordre });
        b.Entity<AgentPr>().ToView("V_PR_AGENT").HasKey(x => new { x.IdProgrammation, x.Ordre });
        b.Entity<RisquePr>().ToView("V_PR_RISQUE").HasKey(x => new { x.IdProgrammation, x.Ordre });
        b.Entity<AnnexePr>().ToView("V_PR_ANNEXE").HasKey(x => x.IdAnnexe);
        b.Entity<HistoriquePr>().ToView("V_PR_HISTORIQUE").HasKey(x => x.IdHistorique);
        b.Entity<ProjetInscrit>(e =>
        {
            e.ToView("V_PR_PROJET").HasKey(x => x.IdDossier);
            e.Ignore(x => x.Activites); e.Ignore(x => x.Parties);
        });
        b.Entity<ActiviteProjet>().ToView("V_PR_PROJET_ACTIVITE").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<PartieProjet>().ToView("V_PR_PROJET_PARTIE").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<GrilleAnalyse>(e =>
        {
            e.ToView("V_PR_GRILLE").HasKey(x => x.IdGrille);
            e.Ignore(x => x.Reponses);
        });
        b.Entity<ReponseGrille>().ToView("V_PR_GRILLE_REPONSE").HasKey(x => new { x.IdGrille, x.Numero });
        b.Entity<QuestionGrille>().ToView("V_PR_QUESTION").HasKey(x => new { x.Domaine, x.Numero });
        b.Entity<Campagne>().ToView("V_PR_CAMPAGNE").HasKey(x => x.IdCampagne);
        b.Entity<VoteBudget>().ToView("V_PR_VOTE").HasKey(x => x.IdVote);
        b.Entity<Decaissement>(e =>
        {
            e.ToView("V_PR_DECAISSEMENT").HasKey(x => x.IdDecaissement);
            e.Ignore(x => x.Annexes); e.Ignore(x => x.Journal);
        });
        // Nomenclature budgétaire du module Banque de projets
        b.Entity<Rubrique>().ToView("V_BP_RUBRIQUE").HasKey(x => x.Code);

        // Convention Oracle : PropriétéPascal -> COLONNE_MAJUSCULE ; booléens en NUMBER(1)
        var boolConverter = new BoolToZeroOneConverter<short>();
        foreach (var entity in b.Model.GetEntityTypes())
        {
            foreach (var p in entity.GetProperties())
            {
                p.SetColumnName(VersColonneOracle(p.Name));
                if (p.ClrType == typeof(bool))
                {
                    p.SetValueConverter(boolConverter);
                    p.SetColumnType("NUMBER(1)");
                }
            }
        }
    }

    internal static string VersColonneOracle(string nom)
    {
        var sb = new StringBuilder(nom.Length + 8);
        for (var i = 0; i < nom.Length; i++)
        {
            var c = nom[i];
            if (i > 0 && char.IsUpper(c) && char.IsLower(nom[i - 1])) sb.Append('_');
            sb.Append(char.ToUpperInvariant(c));
        }
        return sb.ToString();
    }
}
