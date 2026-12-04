using Domain;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Api.Tests;

public sealed class InfrastructureTests
{
    [Fact]
    public async Task Migrate_BaseVide_ChargeLesReferentielsFictifsEtInstantsUtc()
    {
        var fichier = FichierTemporaire();
        try
        {
            await using var db = Contexte(fichier);
            await db.Database.MigrateAsync();

            Assert.Single(await db.Agences.ToListAsync());
            Assert.Single(await db.Salles.ToListAsync());
            Assert.Single(await db.Equipes.ToListAsync());
            Assert.Equal(3, await db.TypesCeremonie.CountAsync());

            var ceremonies = await db.Ceremonies.OrderBy(c => c.DebutUtc).ToListAsync();
            Assert.Equal(3, ceremonies.Count);
            Assert.All(ceremonies, c =>
            {
                Assert.Equal(DateTimeKind.Utc, c.DebutUtc.Kind);
                Assert.Matches(@"^DOS-\d{4}-\d{4}$", c.ReferenceDossier);
            });
        }
        finally
        {
            SupprimerFichier(fichier);
        }
    }

    [Fact]
    public async Task Migration_DepuisSchemaInitial_PreserveLesCeremoniesExistantes()
    {
        var fichier = FichierTemporaire();
        try
        {
            await using var db = Contexte(fichier);
            await db.Database.MigrateAsync("20261204145258_Initiale");
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO Ceremonies (Id, ReferenceDossier, Type, SalleId, DebutUtc, DureeMinutes, Statut)
                VALUES (
                    {"aaaaaaaa-0000-0000-0000-000000000099"},
                    {"DOS-2026-0499"},
                    {"Mariage"},
                    {"11111111-1111-1111-1111-111111111111"},
                    {"2026-12-08 09:00:00"},
                    {60},
                    {"AConfirmer"})
                """);

            await db.Database.MigrateAsync();

            var conservee = await db.Ceremonies.SingleAsync(c => c.ReferenceDossier == "DOS-2026-0499");
            Assert.Equal(AgendaDbContext.AgenceParisId, conservee.AgenceId);
            Assert.Equal(AgendaDbContext.EquipeParisId, conservee.EquipeId);
        }
        finally
        {
            SupprimerFichier(fichier);
        }
    }

    [Fact]
    public async Task ListerPourSalleEtEquipe_IntervalleDonne_RetourneSeulementLesActivesEnChevauchement()
    {
        var fichier = FichierTemporaire();
        try
        {
            await using var db = Contexte(fichier);
            await db.Database.MigrateAsync();
            var depot = new DepotCeremoniesEf(db);

            var salle = await depot.ListerPourSalleAsync(
                AgendaDbContext.SalleParisId, Utc(2026, 12, 1, 9, 30), Utc(2026, 12, 1, 9, 45));
            var equipe = await depot.ListerPourEquipeAsync(
                AgendaDbContext.EquipeParisId, Utc(2026, 12, 1, 9, 30), Utc(2026, 12, 1, 9, 45));

            Assert.Equal("DOS-2026-0412", Assert.Single(salle).ReferenceDossier);
            Assert.Equal("DOS-2026-0412", Assert.Single(equipe).ReferenceDossier);

            var ceremoniesAnnulees = await depot.ListerPourSalleAsync(
                AgendaDbContext.SalleParisId, Utc(2026, 12, 3, 10, 0), Utc(2026, 12, 3, 11, 0));
            Assert.Empty(ceremoniesAnnulees);
        }
        finally
        {
            SupprimerFichier(fichier);
        }
    }

    [Fact]
    public async Task EnregistrerSiDisponibleAsync_CreationsConcurrentesMemeCreneau_PersisteUneSeuleCeremonie()
    {
        var fichier = FichierTemporaire();
        try
        {
            await using (var init = Contexte(fichier))
                await init.Database.MigrateAsync();

            var horloge = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));
            var debut = Utc(2026, 12, 8, 9, 0);
            var a = CreerCeremonie(debut, horloge);
            var b = CreerCeremonie(debut, horloge);

            using var prets = new CountdownEvent(2);
            using var depart = new ManualResetEventSlim(false);
            Task<Result> Enregistrer(Ceremonie ceremonie) => Task.Run(async () =>
            {
                await using var db = Contexte(fichier);
                prets.Signal();
                depart.Wait();
                return await new DepotCeremoniesEf(db).EnregistrerSiDisponibleAsync(ceremonie);
            });

            var enregistrements = new[] { Enregistrer(a), Enregistrer(b) };
            prets.Wait();
            depart.Set();
            var resultats = await Task.WhenAll(enregistrements);

            Assert.Single(resultats, r => r.EstSucces);
            Assert.Single(resultats, r => !r.EstSucces && r.Erreur!.Code == "conflit_salle");
            await using var verification = Contexte(fichier);
            Assert.Equal(4, await verification.Ceremonies.CountAsync());
        }
        finally
        {
            SupprimerFichier(fichier);
        }
    }

    [Fact]
    public async Task EnregistrerSiDisponibleAsync_ReferenceInvalide_RetourneErreurSansPersister()
    {
        var fichier = FichierTemporaire();
        try
        {
            await using (var init = Contexte(fichier))
                await init.Database.MigrateAsync();
            await using var db = Contexte(fichier);
            var horloge = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));
            var ceremonie = CreerCeremonie(Utc(2026, 12, 8, 9, 0), horloge, "DOS-invalide");

            var resultat = await new DepotCeremoniesEf(db).EnregistrerSiDisponibleAsync(ceremonie);

            Assert.False(resultat.EstSucces);
            Assert.Equal("validation", resultat.Erreur!.Code);
            Assert.Equal(3, await db.Ceremonies.CountAsync());
        }
        finally
        {
            SupprimerFichier(fichier);
        }
    }

    [Fact]
    public async Task EnregistrerSiDisponibleAsync_EquipeDUneAutreAgence_RetourneErreurValidation()
    {
        var fichier = FichierTemporaire();
        try
        {
            await using var db = Contexte(fichier);
            await db.Database.MigrateAsync();
            var horloge = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));
            var origine = CreerCeremonie(Utc(2026, 12, 8, 9, 0), horloge);
            var autreAgence = Ceremonie.Planifier(
                origine.ReferenceDossier, origine.Type, Guid.NewGuid(), origine.SalleId, origine.EquipeId,
                origine.DebutUtc, origine.DureeMinutes, TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris"), horloge).Valeur;

            var resultat = await new DepotCeremoniesEf(db).EnregistrerSiDisponibleAsync(autreAgence);

            Assert.False(resultat.EstSucces);
            Assert.Equal("validation", resultat.Erreur!.Code);
            Assert.Equal(3, await db.Ceremonies.CountAsync());
        }
        finally
        {
            SupprimerFichier(fichier);
        }
    }

    private static Ceremonie CreerCeremonie(DateTime debut, TimeProvider horloge, string reference = "DOS-2026-0499") =>
        Ceremonie.Planifier(
            reference, "Mariage",
            AgendaDbContext.AgenceParisId,
            AgendaDbContext.SalleParisId,
            AgendaDbContext.EquipeParisId,
            debut, 60, TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris"), horloge).Valeur;

    private static Api.Persistance.AgendaDbContext Contexte(string fichier) =>
        new(new DbContextOptionsBuilder<Api.Persistance.AgendaDbContext>()
            .UseSqlite($"Data Source={fichier};Default Timeout=30", sqlite =>
                sqlite.MigrationsAssembly(typeof(Api.Persistance.AgendaDbContext).Assembly.FullName))
            .Options);

    private static DateTime Utc(int annee, int mois, int jour, int heure, int minute) =>
        new(annee, mois, jour, heure, minute, 0, DateTimeKind.Utc);

    private static string FichierTemporaire() =>
        Path.Combine(Path.GetTempPath(), $"agenda-l2-{Guid.NewGuid():N}.db");

    private static void SupprimerFichier(string fichier)
    {
        SqliteConnection.ClearAllPools();
        File.Delete(fichier);
    }
}
