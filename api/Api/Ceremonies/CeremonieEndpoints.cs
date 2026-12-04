using Application.Ceremonies;
using Domain;

namespace Api.Ceremonies;

public static class CeremonieEndpoints
{
    public static IEndpointRouteBuilder MapCeremonies(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/ceremonies");

        group.MapPost("", async (
            DemandePlanificationApi demande,
            PlanifierCeremonie useCase,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(demande.ReferenceDossier)
                || string.IsNullOrWhiteSpace(demande.Type)
                || demande.AgenceId == Guid.Empty
                || demande.SalleId == Guid.Empty
                || demande.EquipeId == Guid.Empty)
            {
                return Erreur(new ErreurMetier("validation", "Les informations de planification sont invalides."));
            }

            var resultat = await useCase.ExecuterAsync(
                new DemandePlanification(
                    demande.ReferenceDossier,
                    demande.Type,
                    demande.AgenceId,
                    demande.SalleId,
                    demande.EquipeId,
                    demande.DebutUtc,
                    demande.DureeMinutes),
                cancellationToken);

            if (!resultat.EstSucces)
                return Erreur(resultat.Erreur!);

            var response = new CeremonieApiResponse(resultat.Valeur, "a_confirmer");
            return Results.Created($"/api/v1/ceremonies/{response.Id}", response);
        });

        group.MapPatch("/{id:guid}/statut", async (
            Guid id,
            DemandeChangementStatutApi demande,
            ChangerStatutCeremonie useCase,
            CancellationToken cancellationToken) =>
        {
            if (!EssayerStatut(demande.Statut, out var statut))
                return Erreur(new ErreurMetier("validation", "Le statut demandé est invalide."));

            var resultat = await useCase.ExecuterAsync(id, statut, cancellationToken);
            if (!resultat.EstSucces)
                return Erreur(resultat.Erreur!);

            return Results.Ok(new CeremonieApiResponse(id, FormaterStatut(statut)));
        });

        return routes;
    }

    private static IResult Erreur(ErreurMetier erreur)
    {
        var status = erreur.Code switch
        {
            "validation" => StatusCodes.Status400BadRequest,
            "conflit_salle" or "conflit_equipe" or "transition_interdite" => StatusCodes.Status409Conflict,
            "introuvable" => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError,
        };

        return Results.Problem(
            statusCode: status,
            title: erreur.Message,
            extensions: new Dictionary<string, object?> { ["code"] = erreur.Code });
    }

    private static bool EssayerStatut(string? valeur, out StatutCeremonie statut)
    {
        statut = valeur switch
        {
            "a_confirmer" => StatutCeremonie.AConfirmer,
            "confirmee" => StatutCeremonie.Confirmee,
            "annulee" => StatutCeremonie.Annulee,
            _ => (StatutCeremonie)(-1),
        };
        return Enum.IsDefined(statut);
    }

    private static string FormaterStatut(StatutCeremonie statut) => statut switch
    {
        StatutCeremonie.AConfirmer => "a_confirmer",
        StatutCeremonie.Confirmee => "confirmee",
        StatutCeremonie.Annulee => "annulee",
        _ => throw new ArgumentOutOfRangeException(nameof(statut)),
    };
}
