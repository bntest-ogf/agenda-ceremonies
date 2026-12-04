using Api.Ical;
using Application.Ceremonies;
using Microsoft.EntityFrameworkCore;
using Infrastructure;

namespace Api.Persistance;

public static class PersistanceExtensions
{
    public static IServiceCollection AddPersistance(this IServiceCollection services, IConfiguration configuration)
    {
        var connexion = configuration.GetConnectionString("Agenda") ?? "Data Source=agenda.db";
        services.AddDbContext<AgendaDbContext>(o =>
            o.UseSqlite(connexion, sqlite => sqlite.MigrationsAssembly(typeof(AgendaDbContext).Assembly.FullName)));
        services.AddScoped<Infrastructure.AgendaDbContext>(sp => sp.GetRequiredService<AgendaDbContext>());
        services.AddScoped<IDepotCeremonies, DepotCeremoniesEf>();
        services.AddScoped<ISourceCeremonies>(sp =>
            new SourceCeremoniesEf(sp.GetRequiredService<Infrastructure.AgendaDbContext>()));
        return services;
    }

    public static async Task AppliquerMigrationsSiDemande(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Agenda:AppliquerMigrations"))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<Infrastructure.AgendaDbContext>().Database.MigrateAsync();
    }
}
