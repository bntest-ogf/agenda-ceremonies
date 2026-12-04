using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

public sealed class AgendaAgenceTests : IDisposable
{
    private static readonly Guid AgenceVideId = Guid.Parse("00000000-0000-0000-0000-0000000000b2");

    private readonly string _fichier = Path.Combine(Path.GetTempPath(), $"agenda-l4-{Guid.NewGuid():N}.db");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public AgendaAgenceTests()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:Agenda", $"Data Source={_fichier}");
            b.UseSetting("Agenda:AppliquerMigrations", "true");
        });
        _client = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AgendaDbContext>();
        db.Agences.Add(new Agence { Id = AgenceVideId, Nom = "Agence vide (fictive)", FuseauIana = "Europe/Paris" });
        Ajouter(db, "DOS-2026-0501", new DateTime(2026, 10, 25, 22, 30, 0, DateTimeKind.Utc), StatutCeremonie.Confirmee);
        Ajouter(db, "DOS-2026-0502", new DateTime(2026, 10, 25, 23, 30, 0, DateTimeKind.Utc), StatutCeremonie.Confirmee);
        Ajouter(db, "DOS-2026-0503", new DateTime(2026, 10, 19, 6, 0, 0, DateTimeKind.Utc), StatutCeremonie.Annulee);
        db.SaveChanges();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(_fichier);
    }

    [Fact]
    public async Task GetAgenda_SemaineAvecChangementHeure_BorneEnHeureLocaleEtTrieParDebut()
    {
        var reponse = await _client.GetAsync($"/api/v1/agences/{AgendaDbContext.AgenceParisId}/agenda?semaine=2026-W43");
        var liste = await reponse.Content.ReadFromJsonAsync<JsonElement[]>();

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Equal(["DOS-2026-0503", "DOS-2026-0501"], liste!.Select(c => c.GetProperty("referenceDossier").GetString()));
    }

    [Fact]
    public async Task GetAgenda_CeremonieAnnulee_EstRenvoyeeAvecSonStatutEtDesInstantsUtc()
    {
        var liste = await _client.GetFromJsonAsync<JsonElement[]>(
            $"/api/v1/agences/{AgendaDbContext.AgenceParisId}/agenda?semaine=2026-W43");

        var annulee = liste!.Single(c => c.GetProperty("referenceDossier").GetString() == "DOS-2026-0503");
        Assert.Equal("Annulee", annulee.GetProperty("statut").GetString());
        Assert.Equal("2026-10-19T06:00:00Z", annulee.GetProperty("debut").GetString());
        Assert.Equal("2026-10-19T07:00:00Z", annulee.GetProperty("fin").GetString());
    }

    [Fact]
    public async Task GetAgenda_AgenceSansCeremonie_RetourneListeVide()
    {
        var reponse = await _client.GetAsync($"/api/v1/agences/{AgenceVideId}/agenda?semaine=2026-W43");

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Empty((await reponse.Content.ReadFromJsonAsync<JsonElement[]>())!);
    }

    [Theory]
    [InlineData("2026-43")]
    [InlineData("2026-W54")]
    [InlineData(null)]
    public async Task GetAgenda_SemaineInvalide_Retourne400ProblemDetails(string? semaine)
    {
        var url = $"/api/v1/agences/{AgendaDbContext.AgenceParisId}/agenda" + (semaine is null ? "" : $"?semaine={semaine}");
        var reponse = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetAgenda_AgenceInconnue_Retourne404ProblemDetails()
    {
        var reponse = await _client.GetAsync($"/api/v1/agences/{Guid.NewGuid()}/agenda?semaine=2026-W43");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
    }

    private static void Ajouter(AgendaDbContext db, string reference, DateTime debut, StatutCeremonie statut) =>
        db.Ceremonies.Add(new CeremonieStockee
        {
            Id = Guid.NewGuid(), ReferenceDossier = reference, Type = "Mariage",
            AgenceId = AgendaDbContext.AgenceParisId, SalleId = AgendaDbContext.SalleParisId,
            EquipeId = AgendaDbContext.EquipeParisId, DebutUtc = debut, DureeMinutes = 60, Statut = statut,
        });
}
