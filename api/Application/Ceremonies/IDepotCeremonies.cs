using Domain;

namespace Application.Ceremonies;

public sealed record CeremonieEnregistree(
    Guid Id,
    string ReferenceDossier,
    string Type,
    Guid AgenceId,
    Guid SalleId,
    Guid EquipeId,
    DateTime DebutUtc,
    int DureeMinutes,
    StatutCeremonie Statut);

public interface IDepotCeremonies
{
    Task<string?> TrouverFuseauAgenceAsync(Guid agenceId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CeremonieEnregistree>> ListerPourSalleAsync(
        Guid salleId, DateTime debutUtc, DateTime finUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CeremonieEnregistree>> ListerPourEquipeAsync(
        Guid equipeId, DateTime debutUtc, DateTime finUtc, CancellationToken cancellationToken = default);

    Task<Result<Guid>> EnregistrerSiDisponibleAvecIdAsync(
        Ceremonie ceremonie, CancellationToken cancellationToken = default);

    Task<CeremonieEnregistree?> TrouverCeremonieAsync(Guid ceremonieId, CancellationToken cancellationToken = default);

    Task<bool> MettreAJourStatutAsync(
        Guid ceremonieId, StatutCeremonie statut, CancellationToken cancellationToken = default);

    Task<int> SupprimerExpireesAsync(DateTime maintenantUtc, CancellationToken cancellationToken = default);
}
