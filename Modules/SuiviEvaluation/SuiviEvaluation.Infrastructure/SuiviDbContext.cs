using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SuiviEvaluation.Application.Domain;

namespace SuiviEvaluation.Infrastructure;

/// <summary>
/// Contexte EF Core en LECTURE SEULE : chaque entité est mappée sur une vue V_SE_* (scripts du dossier
/// Modules/SuiviEvaluation/Database, pas de migration EF), ou sur les vues des modules Banque de projets
/// (V_BP_*) et Programmation (V_PR_*). Toutes les écritures passent par PKG_SE_SUIVI.
/// </summary>
public class SuiviDbContext : DbContext
{
    public SuiviDbContext(DbContextOptions<SuiviDbContext> options) : base(options)
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    public DbSet<ProjetSuivi> Projets => Set<ProjetSuivi>();
    public DbSet<SourceProjet> SourcesProjet => Set<SourceProjet>();
    public DbSet<ActiviteProjet> ActivitesProjet => Set<ActiviteProjet>();
    public DbSet<RubriqueProjet> RubriquesProjet => Set<RubriqueProjet>();
    public DbSet<AnneeProjet> AnneesProjet => Set<AnneeProjet>();
    public DbSet<ObjectifProjet> Objectifs => Set<ObjectifProjet>();
    public DbSet<ExtrantProjet> Extrants => Set<ExtrantProjet>();
    public DbSet<ExerciceVote> Exercices => Set<ExerciceVote>();
    public DbSet<ActiviteProgrammee> ActivitesProgrammees => Set<ActiviteProgrammee>();
    public DbSet<MoyenProgramme> Moyens => Set<MoyenProgramme>();
    public DbSet<CalendrierProgramme> Calendrier => Set<CalendrierProgramme>();
    public DbSet<Rubrique> Rubriques => Set<Rubrique>();
    public DbSet<Autorisation> Autorisations => Set<Autorisation>();
    public DbSet<Depense> Depenses => Set<Depense>();
    public DbSet<Cheque> Cheques => Set<Cheque>();
    public DbSet<Rapport> Rapports => Set<Rapport>();
    public DbSet<TexteRapport> Textes => Set<TexteRapport>();
    public DbSet<PhysiqueRapport> Physique => Set<PhysiqueRapport>();
    public DbSet<BalanceRapport> Balance => Set<BalanceRapport>();
    public DbSet<AnnexeSuivi> Annexes => Set<AnnexeSuivi>();
    public DbSet<HistoriqueSuivi> Historique => Set<HistoriqueSuivi>();
    public DbSet<GrilleSuivi> Grilles => Set<GrilleSuivi>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Éléments de contrôle calculés en .NET à partir des colonnes MANQUES : ce ne sont pas des entités
        b.Ignore<Manque>();
        b.Ignore<Source>();

        b.Entity<ProjetSuivi>().ToView("V_SE_PROJET").HasKey(x => x.IdDossier);
        b.Entity<SourceProjet>().ToView("V_SE_PROJET_SOURCE").HasKey(x => new { x.IdDossier, x.Source });
        b.Entity<ActiviteProjet>().ToView("V_SE_PROJET_ACTIVITE").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<RubriqueProjet>().ToView("V_SE_PROJET_RUBRIQUE").HasKey(x => new { x.IdDossier, x.Rubrique });
        b.Entity<AnneeProjet>().ToView("V_SE_PROJET_ANNEE").HasKey(x => new { x.IdDossier, x.Annee });
        b.Entity<ObjectifProjet>().ToView("V_BP_OBJECTIF").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<ExtrantProjet>().ToView("V_BP_EXTRANT").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<ExerciceVote>().ToView("V_SE_EXERCICE").HasKey(x => x.IdVote);
        // Module Programmation : programmation validée de l'exercice
        b.Entity<ActiviteProgrammee>().ToView("V_PR_ACTIVITE").HasKey(x => new { x.IdProgrammation, x.NoActivite });
        b.Entity<MoyenProgramme>().ToView("V_PR_MOYEN").HasKey(x => new { x.IdProgrammation, x.Ordre });
        b.Entity<CalendrierProgramme>().ToView("V_PR_CALENDRIER").HasKey(x => new { x.IdProgrammation, x.Categorie, x.Groupe });
        // Nomenclature budgétaire du module Banque de projets
        b.Entity<Rubrique>().ToView("V_BP_RUBRIQUE").HasKey(x => x.Code);

        b.Entity<Autorisation>().ToView("V_SE_AUTORISATION").HasKey(x => x.IdAutorisation);
        b.Entity<Depense>().ToView("V_SE_DEPENSE").HasKey(x => x.IdDepense);
        b.Entity<Cheque>().ToView("V_SE_CHEQUE").HasKey(x => new { x.IdDossier, x.Exercice, x.Source });
        b.Entity<Rapport>(e =>
        {
            e.ToView("V_SE_RAPPORT").HasKey(x => x.IdRapport);
            e.Ignore(x => x.Textes); e.Ignore(x => x.Physique); e.Ignore(x => x.Balance);
            e.Ignore(x => x.Annexes); e.Ignore(x => x.Journal);
        });
        b.Entity<TexteRapport>().ToView("V_SE_RAPPORT_TEXTE").HasKey(x => new { x.IdRapport, x.Cle });
        b.Entity<PhysiqueRapport>().ToView("V_SE_RAPPORT_PHYSIQUE").HasKey(x => new { x.IdRapport, x.NoActivite });
        b.Entity<BalanceRapport>().ToView("V_SE_RAPPORT_BALANCE").HasKey(x => new { x.IdRapport, x.Source, x.Exercice });
        b.Entity<AnnexeSuivi>().ToView("V_SE_ANNEXE").HasKey(x => x.IdAnnexe);
        b.Entity<HistoriqueSuivi>().ToView("V_SE_HISTORIQUE").HasKey(x => x.IdHistorique);
        b.Entity<GrilleSuivi>().ToView("V_SE_GRILLE").HasKey(x => x.IdGrille);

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
