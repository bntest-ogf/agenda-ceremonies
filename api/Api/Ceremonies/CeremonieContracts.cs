namespace Api.Ceremonies;

public sealed record DemandePlanificationApi(
    string? ReferenceDossier,
    string? Type,
    Guid AgenceId,
    Guid SalleId,
    Guid EquipeId,
    DateTime DebutUtc,
    int DureeMinutes);

public sealed record DemandeChangementStatutApi(string? Statut);

public sealed record CeremonieApiResponse(Guid Id, string Statut);
