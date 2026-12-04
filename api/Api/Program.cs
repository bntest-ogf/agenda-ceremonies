using Api.Agenda;
using Api.Ical;
using Api.Persistance;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddPersistance(builder.Configuration);

var app = builder.Build();

await app.AppliquerMigrationsSiDemande();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapIcal();
app.MapAgenda();

app.Run();

public partial class Program;
