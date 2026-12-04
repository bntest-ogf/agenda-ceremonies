using System.Net;
using Api.Ical;
using Api.Persistance;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests;

public sealed class PersistanceTests : IAsyncLifetime
{
    private readonly SqliteConnection _connexion = new("Data Source=:memory:");
    private readonly string _fichier = Path.Combine(Path.GetTempPath(), $"agenda-{Guid.NewGuid():N}.db");

    public async Task InitializeAsync()
    {
        await _connexion.OpenAsync();
        await using var db = Contexte();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync()
    {
        _connexion.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(_fichier);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Migrate_BaseVide_InsereLeJeuDeDonneesFictives()
    {
        await using var db = Contexte();

        Assert.Equal(3, await db.Ceremonies.CountAsync());
        Assert.Equal("Europe/Paris", (await db.Agences.SingleAsync()).FuseauIana);
        Assert.All(await db.Ceremonies.ToListAsync(), c => Assert.Matches(@"^DOS-\d{4}-\d{4}$", c.ReferenceDossier));
    }

    [Fact]
    public async Task ListerCeremonies_PeriodeDonnee_RetourneLesCeremoniesQuiLaRecouvrent()
    {
        await using var db = Contexte();
        var source = new SourceCeremoniesEf(db);

        var liste = source.ListerCeremonies(
            AgendaDbContext.SalleParisId,
            new DateTime(2026, 12, 1, 9, 30, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 2, 14, 0, 0, DateTimeKind.Utc));

        var seule = Assert.Single(liste);
        Assert.Equal("DOS-2026-0412", seule.ReferenceDossier);
        Assert.Equal(DateTimeKind.Utc, seule.DebutUtc.Kind);
    }

    [Fact]
    public async Task TrouverSalle_SalleInconnue_RetourneNull()
    {
        await using var db = Contexte();

        Assert.Null(new SourceCeremoniesEf(db).TrouverSalle(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetAgendaIcs_BaseSqliteMigree_ExclutLesAnnulees()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Agenda", $"Data Source={_fichier}");
            b.UseSetting("Agenda:AppliquerMigrations", "true");
        });

        var reponse = await factory.CreateClient()
            .GetAsync($"/api/salles/{AgendaDbContext.SalleParisId}/agenda.ics?semaine=2026-W49");
        var ics = await reponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Contains("SUMMARY:Mariage DOS-2026-0412", ics);
        Assert.Contains("SUMMARY:Obsèques DOS-2026-0413", ics);
        Assert.DoesNotContain("DOS-2026-0414", ics);
    }

    private AgendaDbContext Contexte() =>
        new(new DbContextOptionsBuilder<AgendaDbContext>().UseSqlite(_connexion).Options);
}
