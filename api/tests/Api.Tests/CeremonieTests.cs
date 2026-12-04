using Domain;
using Microsoft.Extensions.Time.Testing;

namespace Api.Tests;

public class CeremonieTests
{
    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");
    private static readonly DateTime Debut = new(2026, 12, 8, 9, 0, 0, DateTimeKind.Utc);

    private static FakeTimeProvider Horloge() => new(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));

    private static Result<Ceremonie> Planifier(DateTime? debut = null, int duree = 60, TimeProvider? horloge = null) =>
        Ceremonie.Planifier("DOS-2026-0412", "Mariage", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            debut ?? Debut, duree, Paris, horloge ?? Horloge());

    private static Ceremonie Creer(DateTime debut, int duree) => Planifier(debut, duree).Valeur;

    [Fact]
    public void Planifier_DonneesValides_CreeAuStatutAConfirmerAvecFinCalculee()
    {
        var resultat = Planifier(duree: 90);

        Assert.True(resultat.EstSucces);
        Assert.Equal(StatutCeremonie.AConfirmer, resultat.Valeur.Statut);
        Assert.Equal(Debut.AddMinutes(90), resultat.Valeur.FinUtc);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(245)]
    [InlineData(250)]
    [InlineData(17)]
    [InlineData(0)]
    public void Planifier_DureeInvalide_RetourneErreurValidation(int duree)
    {
        var resultat = Planifier(duree: duree);

        Assert.False(resultat.EstSucces);
        Assert.Equal("validation", resultat.Erreur!.Code);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(240)]
    public void Planifier_DureeAuxBornes_Reussit(int duree) =>
        Assert.True(Planifier(duree: duree).EstSucces);

    [Fact]
    public void Planifier_TraverseMinuitDansLeFuseau_RetourneErreurValidation()
    {
        // 22:30 UTC = 23:30 à Paris (hiver), +60 min = 00:30 le lendemain
        var resultat = Planifier(new DateTime(2026, 12, 8, 22, 30, 0, DateTimeKind.Utc), 60);

        Assert.False(resultat.EstSucces);
        Assert.Equal("validation", resultat.Erreur!.Code);
    }

    [Fact]
    public void Planifier_FinAMinuitPile_Reussit()
    {
        // 22:30 UTC = 23:30 à Paris, +30 min = minuit pile
        Assert.True(Planifier(new DateTime(2026, 12, 8, 22, 30, 0, DateTimeKind.Utc), 30).EstSucces);
    }

    [Fact]
    public void Planifier_DebutDansLePasse_RetourneErreurValidation()
    {
        var resultat = Planifier(Debut.AddDays(-30));

        Assert.False(resultat.EstSucces);
        Assert.Equal("validation", resultat.Erreur!.Code);
    }

    [Fact]
    public void Planifier_DebutEgalAMaintenant_Reussit()
    {
        var horloge = new FakeTimeProvider(new DateTimeOffset(Debut));

        Assert.True(Planifier(horloge: horloge).EstSucces);
    }

    [Fact]
    public void Planifier_DebutNonUtc_RetourneErreurValidation() =>
        Assert.False(Planifier(DateTime.SpecifyKind(Debut, DateTimeKind.Unspecified)).EstSucces);

    [Fact]
    public void ChevaucheAvec_Adjacentes_RetourneFaux()
    {
        var a = Creer(Debut, 60);
        var b = Creer(Debut.AddMinutes(60), 60);

        Assert.False(a.ChevaucheAvec(b));
        Assert.False(b.ChevaucheAvec(a));
    }

    [Fact]
    public void ChevaucheAvec_Identiques_RetourneVrai() =>
        Assert.True(Creer(Debut, 60).ChevaucheAvec(Creer(Debut, 60)));

    [Fact]
    public void ChevaucheAvec_Englobante_RetourneVraiDesDeuxCotes()
    {
        var grande = Creer(Debut, 120);
        var petite = Creer(Debut.AddMinutes(30), 30);

        Assert.True(grande.ChevaucheAvec(petite));
        Assert.True(petite.ChevaucheAvec(grande));
    }

    [Fact]
    public void ChevaucheAvec_PartielleSurLeDebut_RetourneVrai() =>
        Assert.True(Creer(Debut, 60).ChevaucheAvec(Creer(Debut.AddMinutes(30), 60)));

    [Fact]
    public void ChevaucheAvec_AutreAnnulee_RetourneFaux()
    {
        var a = Creer(Debut, 60);
        var annulee = Creer(Debut, 60);
        annulee.ChangerStatut(StatutCeremonie.Annulee);

        Assert.False(a.ChevaucheAvec(annulee));
        Assert.False(annulee.ChevaucheAvec(a));
    }

    [Theory]
    [InlineData(StatutCeremonie.AConfirmer, StatutCeremonie.Confirmee)]
    [InlineData(StatutCeremonie.AConfirmer, StatutCeremonie.Annulee)]
    [InlineData(StatutCeremonie.Confirmee, StatutCeremonie.Annulee)]
    public void ChangerStatut_TransitionAutorisee_Reussit(StatutCeremonie depart, StatutCeremonie cible)
    {
        var c = Creer(Debut, 60);
        if (depart != StatutCeremonie.AConfirmer) c.ChangerStatut(depart);

        var resultat = c.ChangerStatut(cible);

        Assert.True(resultat.EstSucces);
        Assert.Equal(cible, c.Statut);
    }

    [Theory]
    [InlineData(StatutCeremonie.AConfirmer, StatutCeremonie.AConfirmer)]
    [InlineData(StatutCeremonie.Confirmee, StatutCeremonie.AConfirmer)]
    [InlineData(StatutCeremonie.Confirmee, StatutCeremonie.Confirmee)]
    [InlineData(StatutCeremonie.Annulee, StatutCeremonie.AConfirmer)]
    [InlineData(StatutCeremonie.Annulee, StatutCeremonie.Confirmee)]
    [InlineData(StatutCeremonie.Annulee, StatutCeremonie.Annulee)]
    public void ChangerStatut_TransitionInterdite_RetourneErreurSansChangerLeStatut(
        StatutCeremonie depart, StatutCeremonie cible)
    {
        var c = Creer(Debut, 60);
        if (depart == StatutCeremonie.Confirmee) c.ChangerStatut(StatutCeremonie.Confirmee);
        if (depart == StatutCeremonie.Annulee) c.ChangerStatut(StatutCeremonie.Annulee);

        var resultat = c.ChangerStatut(cible);

        Assert.False(resultat.EstSucces);
        Assert.Equal("transition_interdite", resultat.Erreur!.Code);
        Assert.Equal(depart, c.Statut);
    }
}
