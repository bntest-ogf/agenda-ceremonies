using Domain;

namespace Application.Ceremonies;

public sealed class ChangerStatutCeremonie(IDepotCeremonies depot)
{
    public async Task<Result> ExecuterAsync(
        Guid ceremonieId, StatutCeremonie statutCible, CancellationToken cancellationToken = default)
    {
        var enregistree = await depot.TrouverCeremonieAsync(ceremonieId, cancellationToken);
        if (enregistree is null)
            return Result.Echec(new ErreurMetier("introuvable", "La cérémonie est introuvable."));

        var reconstruction = Ceremonie.Reconstituer(
            enregistree.ReferenceDossier,
            enregistree.Type,
            enregistree.AgenceId,
            enregistree.SalleId,
            enregistree.EquipeId,
            enregistree.DebutUtc,
            enregistree.DureeMinutes,
            enregistree.Statut);
        if (!reconstruction.EstSucces)
            return Result.Echec(reconstruction.Erreur!);

        var resultat = reconstruction.Valeur.ChangerStatut(statutCible);
        if (!resultat.EstSucces)
            return resultat;

        if (!await depot.MettreAJourStatutAsync(ceremonieId, statutCible, cancellationToken))
            return Result.Echec(new ErreurMetier("introuvable", "La cérémonie est introuvable."));

        return Result.Succes();
    }
}
