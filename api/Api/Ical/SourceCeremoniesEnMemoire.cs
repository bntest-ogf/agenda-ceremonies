namespace Api.Ical;

// Données fictives, en attendant la persistance (L2).
public sealed class SourceCeremoniesEnMemoire : ISourceCeremonies
{
    public static readonly Guid SalleParisId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly SalleExportable SalleParis = new(SalleParisId, "Europe/Paris");

    private static readonly CeremonieExportable[] Ceremonies =
    [
        new(Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"), "DOS-2026-0412", "Mariage",
            new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), 60, StatutCeremonie.Confirmee),
        new(Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002"), "DOS-2026-0413", "Obsèques",
            new DateTime(2026, 12, 2, 14, 0, 0, DateTimeKind.Utc), 90, StatutCeremonie.AConfirmer),
        new(Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003"), "DOS-2026-0414", "Baptême",
            new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc), 45, StatutCeremonie.Annulee),
    ];

    public SalleExportable? TrouverSalle(Guid salleId) => salleId == SalleParisId ? SalleParis : null;

    public IReadOnlyList<CeremonieExportable> ListerCeremonies(Guid salleId, DateTime debutUtc, DateTime finUtc) =>
        salleId != SalleParisId
            ? []
            : Ceremonies.Where(c => c.DebutUtc < finUtc && c.DebutUtc.AddMinutes(c.DureeMinutes) > debutUtc).ToArray();
}
