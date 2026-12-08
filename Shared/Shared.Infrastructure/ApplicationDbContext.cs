using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using System.Linq;

namespace Shared.Infrastructure
{
    public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, string>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Privilege> Privileges { get; set; }
        public DbSet<RolePrivilege> RolePrivileges { get; set; }

        // Référentiel des ministères / institutions et de leurs entités (Administration > Référentiels)
        public DbSet<Ministere> Ministeres { get; set; }
        public DbSet<Entite> Entites { get; set; }
        public DbSet<HistoriqueOrganisme> HistoriqueOrganismes { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            var boolConverter = new BoolToZeroOneConverter<short>();
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties().Where(p => p.ClrType == typeof(bool)))
                {
                    property.SetValueConverter(boolConverter);
                    property.SetColumnType("NUMBER(1)");
                }
            }

            builder.Entity<Privilege>()
                .HasKey(p => p.IdPrivilege);

            builder.Entity<RolePrivilege>()
                .HasKey(rp => new { rp.RoleId, rp.IdPrivilege });

            builder.Entity<RolePrivilege>()
                .HasOne(rp => rp.Role)
                .WithMany(r => r.RolePrivileges)
                .HasForeignKey(rp => rp.RoleId);

            builder.Entity<RolePrivilege>()
                .HasOne(rp => rp.Privilege)
                .WithMany(p => p.RolePrivileges)
                .HasForeignKey(rp => rp.IdPrivilege);

            builder.Entity<Ministere>(e =>
            {
                e.HasKey(m => m.IdMinistere);
                e.Property(m => m.Nom).HasMaxLength(250).IsRequired();
                e.Property(m => m.Sigle).HasMaxLength(50);
                e.HasIndex(m => m.Nom).IsUnique();
                e.HasMany(m => m.Entites).WithOne(x => x.Ministere!).HasForeignKey(x => x.IdMinistere)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Entite>(e =>
            {
                e.HasKey(x => x.IdEntite);
                e.Property(x => x.Nom).HasMaxLength(250).IsRequired();
                e.Property(x => x.Sigle).HasMaxLength(50);
                e.HasIndex(x => new { x.IdMinistere, x.Nom }).IsUnique();
            });

            builder.Entity<HistoriqueOrganisme>(e =>
            {
                e.HasKey(h => h.IdHistorique);
                e.Property(h => h.TypeElement).HasMaxLength(20).IsRequired();
                e.Property(h => h.Action).HasMaxLength(20).IsRequired();
                e.Property(h => h.AncienneValeur).HasMaxLength(400);
                e.Property(h => h.NouvelleValeur).HasMaxLength(400);
                e.Property(h => h.ActeurId).HasMaxLength(450);
                e.Property(h => h.ActeurNom).HasMaxLength(200);
                e.Ignore(h => h.LibelleAction);
                e.HasIndex(h => new { h.TypeElement, h.IdElement });
            });
        }
    }
}