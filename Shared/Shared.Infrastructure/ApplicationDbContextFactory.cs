using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Shared.Infrastructure
{
    /// <summary>
    /// Utilisée uniquement par les outils EF (dotnet ef / Update-Database).
    /// La chaîne de connexion n'est PAS dans le code : elle est lue, dans l'ordre
    /// (la dernière source trouvée l'emporte), depuis :
    ///   1. Starter/InvestissementsPublics.Starter.Web/appsettings.json
    ///   2. Starter/InvestissementsPublics.Starter.Web/appsettings.Development.json (non versionné)
    ///   3. les User Secrets du projet Starter (dotnet user-secrets)
    ///   4. la variable d'environnement ConnectionStrings__DefaultConnection
    /// Voir docs/CONFIGURATION_LOCALE.md.
    /// </summary>
    public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        // Doit correspondre au <UserSecretsId> du projet Starter.Web
        private const string StarterUserSecretsId = "investissements-publics-starter-web";
        private const string StarterRelativePath = "Starter/InvestissementsPublics.Starter.Web";

        public ApplicationDbContext CreateDbContext(string[] args)
        {
            var starterDir = TrouverDossierStarter();

            var configuration = new ConfigurationBuilder()
                .SetBasePath(starterDir ?? Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddUserSecrets(StarterUserSecretsId)
                .AddEnvironmentVariables()
                .Build();

            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Chaîne de connexion 'DefaultConnection' introuvable. Configurez-la sur cette machine " +
                    "(dotnet user-secrets, appsettings.Development.json ou variable d'environnement " +
                    "ConnectionStrings__DefaultConnection). Voir docs/CONFIGURATION_LOCALE.md.");
            }

            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseOracle(connectionString);
            return new ApplicationDbContext(optionsBuilder.Options);
        }

        /// <summary>Remonte l'arborescence depuis le dossier courant pour trouver le projet Starter.Web.</summary>
        private static string? TrouverDossierStarter()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "appsettings.json")) &&
                    dir.Name == "InvestissementsPublics.Starter.Web")
                    return dir.FullName;

                var candidat = Path.Combine(dir.FullName, StarterRelativePath);
                if (Directory.Exists(candidat))
                    return candidat;

                dir = dir.Parent;
            }
            return null;
        }
    }
}
