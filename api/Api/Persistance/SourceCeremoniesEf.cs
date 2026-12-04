using Api.Ical;
using Microsoft.EntityFrameworkCore;

namespace Api.Persistance;

public sealed class SourceCeremoniesEf(Infrastructure.AgendaDbContext db) : ISourceCeremonies
{
    // Durée maximale d'une cérémonie (R4) : sert à borner la requête SQL, le filtre exact se fait ensuite.
    private const int DureeMaxMinutes = 240;

    public SalleExportable? TrouverSalle(Guid salleId) =>
        db.Salles
            .AsNoTracking()
            .Where(s => s.Id == salleId)
            .Select(s => new SalleExportable(s.Id, s.Agence!.FuseauIana))
            .SingleOrDefault();

    public IReadOnlyList<CeremonieExportable> ListerCeremonies(Guid salleId, DateTime debutUtc, DateTime finUtc)
    {
        var plancher = debutUtc.AddMinutes(-DureeMaxMinutes);

        return db.Ceremonies
            .AsNoTracking()
            .Where(c => c.SalleId == salleId && c.DebutUtc < finUtc && c.DebutUtc > plancher)
            .OrderBy(c => c.DebutUtc)
            .AsEnumerable()
            .Where(c => c.DebutUtc.AddMinutes(c.DureeMinutes) > debutUtc)
            .Select(c => new CeremonieExportable(
                c.Id, c.ReferenceDossier, c.Type, c.DebutUtc, c.DureeMinutes, (Api.Ical.StatutCeremonie)(int)c.Statut))
            .ToArray();
    }
}
