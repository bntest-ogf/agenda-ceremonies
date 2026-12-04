using Api.Ical;
using Microsoft.EntityFrameworkCore;

namespace Api.Persistance;

public static class PersistanceExtensions
{
    public static IServiceCollection AddPersistance(this IServiceCollection services, IConfiguration configuration)
    {
        var connexion = configuration.GetConnectionString("Agenda") ?? "Data Source=agenda.db";
        services.AddDbContext<AgendaDbContext>(o => o.UseSqlite(connexion));
        services.AddScoped<ISourceCeremonies, SourceCeremoniesEf>();
        return services;
    }

    public static async Task AppliquerMigrationsSiDemande(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>("Agenda:AppliquerMigrations"))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AgendaDbContext>().Database.MigrateAsync();
    }
}
