using Domain;

namespace Infrastructure;

public interface IDepotCeremonies
{
    Task<IReadOnlyList<CeremonieEnregistree>> ListerPourSalleAsync(
        Guid salleId, DateTime debutUtc, DateTime finUtc, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CeremonieEnregistree>> ListerPourEquipeAsync(
        Guid equipeId, DateTime debutUtc, DateTime finUtc, CancellationToken cancellationToken = default);

    Task<Result> EnregistrerSiDisponibleAsync(Ceremonie ceremonie, CancellationToken cancellationToken = default);
}
