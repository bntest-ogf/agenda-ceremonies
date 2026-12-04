using Domain;

namespace Api.Tests;

public sealed class ReferenceDossierTests
{
    [Fact]
    public void Reconstituer_ReferenceHorsFormat_RetourneErreurValidation()
    {
        var resultat = Ceremonie.Reconstituer(
            "REF-INVALIDE", "Mariage", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc), 60, StatutCeremonie.AConfirmer);

        Assert.False(resultat.EstSucces);
        Assert.Equal("validation", resultat.Erreur!.Code);
    }
}
