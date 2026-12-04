namespace Api.Ical;

public static class IcalEndpoints
{
    public static IServiceCollection AddIcal(this IServiceCollection services) =>
        services.AddSingleton<ISourceCeremonies, SourceCeremoniesEnMemoire>();

    public static IEndpointRouteBuilder MapIcal(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/salles/{id:guid}/agenda.ics", (
            Guid id,
            string? semaine,
            ISourceCeremonies source,
            TimeProvider horloge) =>
        {
            var salle = source.TrouverSalle(id);
            if (salle is null)
            {
                return Erreur(StatusCodes.Status404NotFound, "introuvable", "Salle introuvable.");
            }

            var bornes = SemaineIso.Bornes(semaine, TimeZoneInfo.FindSystemTimeZoneById(salle.FuseauIana));
            if (bornes is null)
            {
                return Erreur(StatusCodes.Status400BadRequest, "validation",
                    "Le paramètre 'semaine' doit être une semaine ISO valide, par exemple 2026-W49.");
            }

            var ceremonies = source
                .ListerCeremonies(id, bornes.Value.DebutUtc, bornes.Value.FinUtc)
                .Where(c => c.Statut != StatutCeremonie.Annulee)
                .OrderBy(c => c.DebutUtc);

            var ics = IcalWriter.Ecrire(ceremonies, horloge.GetUtcNow());
            return Results.Text(ics, "text/calendar", System.Text.Encoding.UTF8);
        });

        return routes;
    }

    private static IResult Erreur(int statut, string code, string detail) =>
        Results.Problem(statusCode: statut, title: detail, extensions: new Dictionary<string, object?> { ["code"] = code });
}
