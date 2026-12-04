using Api.Ical;
using Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Api.Agenda;

public sealed record CeremonieAgenda(
    Guid Id,
    string ReferenceDossier,
    string Type,
    Guid AgenceId,
    Guid SalleId,
    Guid EquipeId,
    DateTime Debut,
    int DureeMinutes,
    DateTime Fin,
    string Statut);

public static class AgendaEndpoints
{
    public static IEndpointRouteBuilder MapAgenda(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/v1/agences/{id:guid}/agenda", async (
            Guid id,
            string? semaine,
            AgendaDbContext db,
            ILogger<AgendaDbContext> logger,
            CancellationToken ct) =>
        {
            var fuseauIana = await db.Agences
                .AsNoTracking()
                .Where(a => a.Id == id)
                .Select(a => a.FuseauIana)
                .SingleOrDefaultAsync(ct);
            if (fuseauIana is null)
            {
                return Erreur(StatusCodes.Status404NotFound, "introuvable", "Agence introuvable.");
            }

            var bornes = SemaineIso.Bornes(semaine, TimeZoneInfo.FindSystemTimeZoneById(fuseauIana));
            if (bornes is null)
            {
                return Erreur(StatusCodes.Status400BadRequest, "validation",
                    "Le paramètre 'semaine' doit être une semaine ISO valide, par exemple 2026-W49.");
            }

            var (debutUtc, finUtc) = bornes.Value;
            var stockees = await db.Ceremonies
                .AsNoTracking()
                .Where(c => c.AgenceId == id && c.DebutUtc >= debutUtc && c.DebutUtc < finUtc)
                .OrderBy(c => c.DebutUtc)
                .ToListAsync(ct);

            logger.LogInformation("Agenda de l'agence {AgenceId} semaine {Semaine} : {Nombre} cérémonie(s)",
                id, semaine, stockees.Count);

            return Results.Ok(stockees.Select(c => new CeremonieAgenda(
                c.Id, c.ReferenceDossier, c.Type, c.AgenceId, c.SalleId, c.EquipeId,
                DateTime.SpecifyKind(c.DebutUtc, DateTimeKind.Utc), c.DureeMinutes,
                DateTime.SpecifyKind(c.DebutUtc.AddMinutes(c.DureeMinutes), DateTimeKind.Utc),
                c.Statut.ToString())));
        });

        return routes;
    }

    private static IResult Erreur(int statut, string code, string detail) =>
        Results.Problem(statusCode: statut, title: detail, detail: detail,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
