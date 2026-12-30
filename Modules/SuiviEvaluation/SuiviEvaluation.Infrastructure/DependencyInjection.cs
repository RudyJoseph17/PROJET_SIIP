using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SuiviEvaluation.Application.Contracts;

namespace SuiviEvaluation.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Enregistre le module Suivi-évaluation (à appeler depuis le Starter).</summary>
    public static IServiceCollection AddSuiviEvaluation(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<SuiviDbContext>(o => o.UseOracle(connectionString));
        services.AddScoped<ISuiviRepository, SuiviRepository>();
        services.AddSingleton<IReleveExcelExporter, ReleveExcelExporter>();
        return services;
    }
}
