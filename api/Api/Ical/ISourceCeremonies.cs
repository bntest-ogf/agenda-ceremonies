namespace Api.Ical;

public enum StatutCeremonie
{
    AConfirmer,
    Confirmee,
    Annulee,
}

public sealed record CeremonieExportable(
    Guid Id,
    string ReferenceDossier,
    string Type,
    DateTime DebutUtc,
    int DureeMinutes,
    StatutCeremonie Statut);

public sealed record SalleExportable(Guid Id, string FuseauIana);

// Point d'entrée des données : L2 branchera EF Core derrière ce port.
public interface ISourceCeremonies
{
    SalleExportable? TrouverSalle(Guid salleId);

    IReadOnlyList<CeremonieExportable> ListerCeremonies(Guid salleId, DateTime debutUtc, DateTime finUtc);
}
