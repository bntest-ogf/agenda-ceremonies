using System.Net;
using Api.Ical;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Api.Tests;

public class ExportIcalTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Guid SalleId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly CeremonieExportable[] Ceremonies =
    [
        new(Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001"), "DOS-2026-0001", "Mariage",
            new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), 60, StatutCeremonie.Confirmee),
        new(Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002"), "DOS-2026-0002", "Obsèques",
            new DateTime(2026, 12, 2, 14, 0, 0, DateTimeKind.Utc), 90, StatutCeremonie.AConfirmer),
        new(Guid.Parse("bbbbbbbb-0000-0000-0000-000000000003"), "DOS-2026-0003", "Baptême",
            new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc), 45, StatutCeremonie.Annulee),
        new(Guid.Parse("bbbbbbbb-0000-0000-0000-000000000004"), "DOS-2026-0004", "Mariage",
            new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc), 60, StatutCeremonie.Confirmee),
    ];

    private readonly HttpClient _client;

    public ExportIcalTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(b => b.ConfigureServices(services =>
        {
            services.AddSingleton<ISourceCeremonies>(new SourceFictive());
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero)));
        })).CreateClient();
    }

    [Fact]
    public async Task GetAgendaIcs_SemaineValide_RetourneIcsValide()
    {
        var reponse = await _client.GetAsync($"/api/salles/{SalleId}/agenda.ics?semaine=2026-W49");
        var ics = await reponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        Assert.Equal("text/calendar", reponse.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("BEGIN:VCALENDAR\r\nVERSION:2.0\r\n", ics);
        Assert.EndsWith("END:VCALENDAR\r\n", ics);
        Assert.Contains("DTSTAMP:20261130T080000Z", ics);
        Assert.Contains("DTSTART:20261201T090000Z\r\nDTEND:20261201T100000Z", ics);
        Assert.All(ics.Split("\r\n", StringSplitOptions.RemoveEmptyEntries),
            ligne => Assert.True(System.Text.Encoding.UTF8.GetByteCount(ligne) <= 75));
        Assert.Equal(Occurrences(ics, "BEGIN:VEVENT"), Occurrences(ics, "END:VEVENT"));
    }

    [Fact]
    public async Task GetAgendaIcs_SemaineValide_PorteTypeEtReferenceSansDonneeNominative()
    {
        var ics = await _client.GetStringAsync($"/api/salles/{SalleId}/agenda.ics?semaine=2026-W49");

        Assert.Contains("SUMMARY:Mariage DOS-2026-0001", ics);
        Assert.Contains("SUMMARY:Obsèques DOS-2026-0002", ics);
        Assert.Contains("STATUS:CONFIRMED", ics);
        Assert.Contains("STATUS:TENTATIVE", ics);
        Assert.DoesNotContain("ATTENDEE", ics);
        Assert.DoesNotContain("ORGANIZER", ics);
        Assert.DoesNotContain("DESCRIPTION", ics);
        Assert.DoesNotContain("LOCATION", ics);
    }

    [Fact]
    public async Task GetAgendaIcs_CeremonieAnnulee_EstExclueAinsiQueLesAutresSemaines()
    {
        var ics = await _client.GetStringAsync($"/api/salles/{SalleId}/agenda.ics?semaine=2026-W49");

        Assert.Equal(2, Occurrences(ics, "BEGIN:VEVENT"));
        Assert.DoesNotContain("DOS-2026-0003", ics);
        Assert.DoesNotContain("DOS-2026-0004", ics);
    }

    [Theory]
    [InlineData("2026-49")]
    [InlineData("2026-W54")]
    [InlineData("2026-W00")]
    [InlineData("")]
    public async Task GetAgendaIcs_SemaineInvalide_Retourne400(string semaine)
    {
        var reponse = await _client.GetAsync($"/api/salles/{SalleId}/agenda.ics?semaine={semaine}");

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task GetAgendaIcs_SalleInconnue_Retourne404()
    {
        var reponse = await _client.GetAsync($"/api/salles/{Guid.NewGuid()}/agenda.ics?semaine=2026-W49");

        Assert.Equal(HttpStatusCode.NotFound, reponse.StatusCode);
    }

    private static int Occurrences(string texte, string motif) =>
        (texte.Length - texte.Replace(motif, "").Length) / motif.Length;

    private sealed class SourceFictive : ISourceCeremonies
    {
        public SalleExportable? TrouverSalle(Guid salleId) =>
            salleId == SalleId ? new SalleExportable(SalleId, "Europe/Paris") : null;

        public IReadOnlyList<CeremonieExportable> ListerCeremonies(Guid salleId, DateTime debutUtc, DateTime finUtc) =>
            Ceremonies.Where(c => c.DebutUtc < finUtc && c.DebutUtc.AddMinutes(c.DureeMinutes) > debutUtc).ToArray();
    }
}
