using Api.Agenda;
using Api.Ical;
using Api.Persistance;
using Api.Ceremonies;
using Application.Ceremonies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddPersistance(builder.Configuration);
builder.Services.AddScoped<PlanifierCeremonie>();
builder.Services.AddScoped<ChangerStatutCeremonie>();
builder.Services.AddProblemDetails();
if (builder.Environment.IsProduction())
    builder.Services.AddHostedService<CeremonyRetentionService>();

var app = builder.Build();
app.UseExceptionHandler();

await app.AppliquerMigrationsSiDemande();
if (app.Environment.IsProduction())
{
    await using var scope = app.Services.CreateAsyncScope();
    var depot = scope.ServiceProvider.GetRequiredService<IDepotCeremonies>();
    var horloge = scope.ServiceProvider.GetRequiredService<TimeProvider>();
    await depot.SupprimerExpireesAsync(horloge.GetUtcNow().UtcDateTime);
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapCeremonies();
app.MapIcal();
app.MapAgenda();

app.Run();

public partial class Program;
