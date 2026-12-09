using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Programmation.Application.Contracts;

namespace Programmation.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Enregistre le module Programmation (à appeler depuis le Starter).</summary>
    public static IServiceCollection AddProgrammation(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ProgrammationDbContext>(o => o.UseOracle(connectionString));
        services.AddScoped<IProgrammationRepository, ProgrammationRepository>();
        services.AddScoped<IDecaissementRepository, DecaissementRepository>();
        services.AddScoped<IGrilleRepository, GrilleRepository>();
        services.AddScoped<IBudgetRepository, BudgetRepository>();
        return services;
    }
}
