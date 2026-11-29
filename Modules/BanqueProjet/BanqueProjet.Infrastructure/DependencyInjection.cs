using BanqueProjet.Application.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BanqueProjet.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Enregistre le module Banque de projets (à appeler depuis le Starter).</summary>
    public static IServiceCollection AddBanqueProjet(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<BanqueProjetDbContext>(o => o.UseOracle(connectionString));
        services.AddScoped<IDossierRepository, DossierRepository>();
        services.AddScoped<IGrilleRepository, GrilleRepository>();
        services.AddScoped<IReferentielRepository, ReferentielRepository>();
        services.AddSingleton<IGrilleExcelExporter, GrilleExcelExporter>();
        services.AddMemoryCache();   // référentiel géographique
        return services;
    }
}
