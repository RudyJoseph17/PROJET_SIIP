using System.Text;
using BanqueProjet.Application.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BanqueProjet.Infrastructure;

/// <summary>
/// Contexte EF Core en LECTURE SEULE : chaque entité est mappée sur une vue V_BP_*
/// (scripts du dossier Modules/BanqueProjet/Database, pas de migration EF).
/// Toutes les écritures passent par PKG_BP_DOSSIER et PKG_BP_REFERENTIEL.
/// </summary>
public class BanqueProjetDbContext : DbContext
{
    public BanqueProjetDbContext(DbContextOptions<BanqueProjetDbContext> options) : base(options)
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    public DbSet<DossierProjet> Dossiers => Set<DossierProjet>();
    public DbSet<ObjectifSpecifique> Objectifs => Set<ObjectifSpecifique>();
    public DbSet<EffetAttendu> Effets => Set<EffetAttendu>();
    public DbSet<Extrant> Extrants => Set<Extrant>();
    public DbSet<SiteProjet> Sites => Set<SiteProjet>();
    public DbSet<EmploiCree> Emplois => Set<EmploiCree>();
    public DbSet<Activite> Activites => Set<Activite>();
    public DbSet<CoutActivite> Couts => Set<CoutActivite>();
    public DbSet<CoutRecurrent> Recurrents => Set<CoutRecurrent>();
    public DbSet<BudgetPhase> Phases => Set<BudgetPhase>();
    public DbSet<SourceFinancement> Sources => Set<SourceFinancement>();
    public DbSet<PartiePrenante> Parties => Set<PartiePrenante>();
    public DbSet<LigneCadreLogique> Cadre => Set<LigneCadreLogique>();
    public DbSet<Marche> Marches => Set<Marche>();
    public DbSet<AnnexeDossier> Annexes => Set<AnnexeDossier>();
    public DbSet<HistoriqueDossier> Historique => Set<HistoriqueDossier>();
    public DbSet<GrilleDossier> Grilles => Set<GrilleDossier>();
    public DbSet<ReponseGrille> Reponses => Set<ReponseGrille>();
    public DbSet<ElementReferentiel> Referentiels => Set<ElementReferentiel>();
    public DbSet<Rubrique> Rubriques => Set<Rubrique>();
    public DbSet<QuestionGrille> Questions => Set<QuestionGrille>();
    public DbSet<Lieu> Lieux => Set<Lieu>();
    public DbSet<ProjetEligible> ProjetsEligibles => Set<ProjetEligible>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<DossierProjet>(e =>
        {
            e.ToView("V_BP_DOSSIER").HasKey(x => x.IdDossier);
            // Collections chargées explicitement par le dépôt
            foreach (var nav in new[]
                     {
                         nameof(DossierProjet.Objectifs), nameof(DossierProjet.Effets), nameof(DossierProjet.Extrants),
                         nameof(DossierProjet.Sites), nameof(DossierProjet.Emplois), nameof(DossierProjet.Activites),
                         nameof(DossierProjet.Couts), nameof(DossierProjet.Recurrents), nameof(DossierProjet.Phases),
                         nameof(DossierProjet.Sources), nameof(DossierProjet.Parties), nameof(DossierProjet.Cadre),
                         nameof(DossierProjet.Marches), nameof(DossierProjet.Annexes), nameof(DossierProjet.Journal),
                     })
                e.Ignore(nav);
        });
        b.Entity<ObjectifSpecifique>().ToView("V_BP_OBJECTIF").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<EffetAttendu>().ToView("V_BP_EFFET").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<Extrant>().ToView("V_BP_EXTRANT").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<SiteProjet>().ToView("V_BP_SITE").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<EmploiCree>().ToView("V_BP_EMPLOI").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<Activite>().ToView("V_BP_ACTIVITE").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<CoutActivite>().ToView("V_BP_COUT").HasKey(x => new { x.IdDossier, x.NoActivite, x.Ordre });
        b.Entity<CoutRecurrent>().ToView("V_BP_RECURRENT").HasKey(x => new { x.IdDossier, x.Groupe });
        b.Entity<BudgetPhase>().ToView("V_BP_PHASE").HasKey(x => new { x.IdDossier, x.Groupe });
        b.Entity<SourceFinancement>().ToView("V_BP_SOURCE").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<PartiePrenante>().ToView("V_BP_PARTIE").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<LigneCadreLogique>().ToView("V_BP_CADRE").HasKey(x => new { x.IdDossier, x.Niveau });
        b.Entity<Marche>().ToView("V_BP_MARCHE").HasKey(x => new { x.IdDossier, x.Ordre });
        b.Entity<AnnexeDossier>().ToView("V_BP_ANNEXE").HasKey(x => x.IdAnnexe);
        b.Entity<HistoriqueDossier>().ToView("V_BP_HISTORIQUE").HasKey(x => x.IdHistorique);
        b.Entity<GrilleDossier>(e =>
        {
            e.ToView("V_BP_GRILLE").HasKey(x => x.IdGrille);
            e.Ignore(x => x.Reponses);
        });
        b.Entity<ReponseGrille>().ToView("V_BP_GRILLE_REPONSE").HasKey(x => new { x.IdGrille, x.Numero });
        b.Entity<ElementReferentiel>().ToView("V_BP_REFERENTIEL").HasKey(x => x.IdReferentiel);
        b.Entity<Rubrique>().ToView("V_BP_RUBRIQUE").HasKey(x => x.Code);
        b.Entity<QuestionGrille>().ToView("V_BP_QUESTION").HasKey(x => x.Numero);
        b.Entity<Lieu>().ToView("V_IP_LIEU").HasKey(x => x.IdLieu);
        b.Entity<ProjetEligible>().ToView("V_BP_PROJET_ELIGIBLE").HasKey(x => x.IdFiche);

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
        // Propriétés calculées côté .NET ou nommées autrement que la colonne
        b.Entity<Extrant>().Property(x => x.Libelle).HasColumnName("EXTRANT");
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
