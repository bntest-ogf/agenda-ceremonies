using Domain;

namespace Application.Ceremonies;

public sealed record DemandePlanification(
    string ReferenceDossier,
    string Type,
    Guid AgenceId,
    Guid SalleId,
    Guid EquipeId,
    DateTime DebutUtc,
    int DureeMinutes);

public sealed class PlanifierCeremonie(IDepotCeremonies depot, TimeProvider horloge)
{
    public async Task<Result<Guid>> ExecuterAsync(
        DemandePlanification demande, CancellationToken cancellationToken = default)
    {
        var validationReference = Ceremonie.ValiderReferenceDossier(demande.ReferenceDossier);
        if (!validationReference.EstSucces)
            return Result<Guid>.Echec(validationReference.Erreur!);

        var identifiantFuseau = await depot.TrouverFuseauAgenceAsync(demande.AgenceId, cancellationToken);
        if (identifiantFuseau is null)
            return Result<Guid>.Echec(ErreurMetier.Validation("L'agence est inconnue."));

        var fuseau = TimeZoneInfo.FindSystemTimeZoneById(identifiantFuseau);
        var resultat = Ceremonie.Planifier(
            demande.ReferenceDossier,
            demande.Type,
            demande.AgenceId,
            demande.SalleId,
            demande.EquipeId,
            demande.DebutUtc,
            demande.DureeMinutes,
            fuseau,
            horloge);

        return resultat.EstSucces
            ? await depot.EnregistrerSiDisponibleAvecIdAsync(resultat.Valeur, cancellationToken)
            : Result<Guid>.Echec(resultat.Erreur!);
    }
}
