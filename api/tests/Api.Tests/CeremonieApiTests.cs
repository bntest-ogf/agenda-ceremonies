using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Ceremonies;
using Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc;

namespace Api.Tests;

public sealed class CeremonieApiTests
{
    [Fact]
    public async Task PostPlanification_DemandeValide_Retourne201EtStatutInitial()
    {
        await using var hote = new HoteApi();

        var reponse = await hote.Client.PostAsJsonAsync("/api/v1/ceremonies", Demande());
        var contenu = await reponse.Content.ReadFromJsonAsync<CeremonieApiResponse>();
        using var json = JsonDocument.Parse(await reponse.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Created, reponse.StatusCode);
        Assert.NotNull(contenu);
        Assert.NotEqual(Guid.Empty, contenu.Id);
        Assert.Equal("a_confirmer", contenu.Statut);
        Assert.Equal(new[] { "id", "statut" }, json.RootElement.EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task PostPlanification_ReferenceInvalide_RetourneProblemDetails400()
    {
        await using var hote = new HoteApi();

        var reponse = await hote.Client.PostAsJsonAsync(
            "/api/v1/ceremonies", Demande(referenceDossier: "DOS-invalide"));
        var probleme = await LireProbleme(reponse);

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Equal("validation", probleme.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task PostPlanification_SalleEquipeDuneAutreAgence_RetourneProblemDetails400()
    {
        await using var hote = new HoteApi();

        var reponse = await hote.Client.PostAsJsonAsync(
            "/api/v1/ceremonies", Demande(agenceId: Guid.NewGuid()));
        var probleme = await LireProbleme(reponse);

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Equal("validation", probleme.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task PostPlanification_CreneauSalleOccupe_Retourne409ConflitSalle()
    {
        await using var hote = new HoteApi();
        var demande = Demande();
        var premiere = await hote.Client.PostAsJsonAsync("/api/v1/ceremonies", demande);

        var conflit = await hote.Client.PostAsJsonAsync("/api/v1/ceremonies", demande);
        var probleme = await LireProbleme(conflit);

        Assert.Equal(HttpStatusCode.Created, premiere.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, conflit.StatusCode);
        Assert.Equal("conflit_salle", probleme.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task PostPlanification_CreneauxAdjacents_Retourne201PourLesDeux()
    {
        await using var hote = new HoteApi();

        var premiere = await hote.Client.PostAsJsonAsync("/api/v1/ceremonies", Demande());
        var suivante = await hote.Client.PostAsJsonAsync(
            "/api/v1/ceremonies", Demande(debutUtc: Debut.AddHours(1)));

        Assert.Equal(HttpStatusCode.Created, premiere.StatusCode);
        Assert.Equal(HttpStatusCode.Created, suivante.StatusCode);
    }

    [Fact]
    public async Task PostPlanification_CreneauEquipeOccupeDansUneAutreSalle_Retourne409ConflitEquipe()
    {
        await using var hote = new HoteApi();
        var autreSalleId = await hote.AjouterSalleAsync();
        var premiere = await hote.Client.PostAsJsonAsync("/api/v1/ceremonies", Demande());

        var conflit = await hote.Client.PostAsJsonAsync(
            "/api/v1/ceremonies", Demande(salleId: autreSalleId));
        var probleme = await LireProbleme(conflit);

        Assert.Equal(HttpStatusCode.Created, premiere.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, conflit.StatusCode);
        Assert.Equal("conflit_equipe", probleme.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task PatchStatut_TransitionsAutoriseesEtAnnulation_Retourne200EtLibereLeCreneau()
    {
        await using var hote = new HoteApi();
        var creation = await hote.Client.PostAsJsonAsync("/api/v1/ceremonies", Demande());
        var creee = (await creation.Content.ReadFromJsonAsync<CeremonieApiResponse>())!;

        var confirmation = await hote.Client.PatchAsJsonAsync(
            $"/api/v1/ceremonies/{creee.Id}/statut", new DemandeChangementStatutApi("confirmee"));
        var annulation = await hote.Client.PatchAsJsonAsync(
            $"/api/v1/ceremonies/{creee.Id}/statut", new DemandeChangementStatutApi("annulee"));
        var reutilisation = await hote.Client.PostAsJsonAsync("/api/v1/ceremonies", Demande());
        var transitionInterdite = await hote.Client.PatchAsJsonAsync(
            $"/api/v1/ceremonies/{creee.Id}/statut", new DemandeChangementStatutApi("confirmee"));
        var probleme = await LireProbleme(transitionInterdite);

        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        Assert.Equal(HttpStatusCode.OK, confirmation.StatusCode);
        Assert.Equal(HttpStatusCode.OK, annulation.StatusCode);
        Assert.Equal(HttpStatusCode.Created, reutilisation.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, transitionInterdite.StatusCode);
        Assert.Equal("transition_interdite", probleme.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task PatchStatut_IdentifiantInconnu_RetourneProblemDetails404()
    {
        await using var hote = new HoteApi();

        var reponse = await hote.Client.PatchAsJsonAsync(
            $"/api/v1/ceremonies/{Guid.NewGuid()}/statut", new DemandeChangementStatutApi("annulee"));
        var probleme = await LireProbleme(reponse);

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
        Assert.Equal("introuvable", probleme.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task PatchStatut_ValeurInconnue_RetourneProblemDetails400()
    {
        await using var hote = new HoteApi();

        var reponse = await hote.Client.PatchAsJsonAsync(
            $"/api/v1/ceremonies/{Guid.NewGuid()}/statut", new DemandeChangementStatutApi("terminee"));
        var probleme = await LireProbleme(reponse);

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Equal("validation", probleme.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task DemarrageProduction_DonneesDeSeedExpirees_NeLesExposePas()
    {
        await using var hote = new HoteApi(production: true);

        var reponse = await hote.Client.GetAsync(
            $"/api/salles/{Infrastructure.AgendaDbContext.SalleParisId}/agenda.ics?semaine=2026-W49");
        var calendrier = await reponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.DoesNotContain("BEGIN:VEVENT", calendrier);
    }

    private static readonly DateTime Debut = new(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);

    private static object Demande(
        string referenceDossier = "DOS-2026-0499",
        Guid? agenceId = null,
        Guid? salleId = null,
        Guid? equipeId = null,
        DateTime? debutUtc = null) =>
        new
        {
            referenceDossier,
            type = "Mariage",
            agenceId = agenceId ?? Infrastructure.AgendaDbContext.AgenceParisId,
            salleId = salleId ?? Infrastructure.AgendaDbContext.SalleParisId,
            equipeId = equipeId ?? Infrastructure.AgendaDbContext.EquipeParisId,
            debutUtc = debutUtc ?? Debut,
            dureeMinutes = 60,
        };

    private static async Task<ProblemDetails> LireProbleme(HttpResponseMessage reponse)
    {
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
        return (await reponse.Content.ReadFromJsonAsync<ProblemDetails>())!;
    }

    private sealed class HoteApi : IAsyncDisposable
    {
        private readonly string _fichier = Path.Combine(Path.GetTempPath(), $"agenda-api-{Guid.NewGuid():N}.db");
        private readonly WebApplicationFactory<Program> _factory;

        public HoteApi(bool production = false)
        {
            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                if (production)
                    builder.UseEnvironment("Production");
                builder.UseSetting("ConnectionStrings:Agenda", $"Data Source={_fichier};Default Timeout=30");
                builder.UseSetting("Agenda:AppliquerMigrations", "true");
            });
            Client = _factory.CreateClient();
        }

        public HttpClient Client { get; }

        public async Task<Guid> AjouterSalleAsync()
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<Infrastructure.AgendaDbContext>();
            var salle = new Salle
            {
                Id = Guid.NewGuid(),
                Nom = "Salle fictive B",
                AgenceId = Infrastructure.AgendaDbContext.AgenceParisId,
            };
            db.Salles.Add(salle);
            await db.SaveChangesAsync();
            return salle.Id;
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _factory.DisposeAsync();
            SqliteConnection.ClearAllPools();
            File.Delete(_fichier);
        }
    }
}
