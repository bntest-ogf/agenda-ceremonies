using Domain;
using Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests;

public sealed class CeremonieRetentionTests
{
    [Fact]
    public async Task SupprimerExpirees_FinPrevuePlus50Minutes_EffaceTousLesStatutsApresLeDelai()
    {
        var fichier = Path.Combine(Path.GetTempPath(), $"agenda-retention-{Guid.NewGuid():N}.db");
        try
        {
            await using var db = Contexte(fichier);
            await db.Database.MigrateAsync();
            var annulee = NouvelleCeremonie(
                "DOS-2026-0500", Utc(2026, 12, 10, 8, 0), StatutCeremonie.Annulee);
            var active = NouvelleCeremonie(
                "DOS-2026-0501", Utc(2026, 12, 10, 8, 10), StatutCeremonie.AConfirmer);
            db.Ceremonies.AddRange(annulee, active);
            await db.SaveChangesAsync();
            var depot = new DepotCeremoniesEf(db);

            var avantDelai = await depot.SupprimerExpireesAsync(Utc(2026, 12, 10, 9, 49));
            Assert.Equal(3, avantDelai);
            Assert.True(await db.Ceremonies.AnyAsync(c => c.Id == annulee.Id));
            Assert.True(await db.Ceremonies.AnyAsync(c => c.Id == active.Id));

            var aEcheance = await depot.SupprimerExpireesAsync(Utc(2026, 12, 10, 9, 50));
            Assert.Equal(1, aEcheance);
            Assert.False(await db.Ceremonies.AnyAsync(c => c.Id == annulee.Id));
            Assert.True(await db.Ceremonies.AnyAsync(c => c.Id == active.Id));

            var activeAExpire = await depot.SupprimerExpireesAsync(Utc(2026, 12, 10, 10, 0));
            Assert.Equal(1, activeAExpire);
            Assert.False(await db.Ceremonies.AnyAsync(c => c.Id == active.Id));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(fichier);
        }
    }

    private static CeremonieStockee NouvelleCeremonie(string reference, DateTime debutUtc, StatutCeremonie statut) =>
        new()
        {
            Id = Guid.NewGuid(),
            ReferenceDossier = reference,
            Type = "Mariage",
            AgenceId = AgendaDbContext.AgenceParisId,
            SalleId = AgendaDbContext.SalleParisId,
            EquipeId = AgendaDbContext.EquipeParisId,
            DebutUtc = debutUtc,
            DureeMinutes = 60,
            Statut = statut,
        };

    private static Api.Persistance.AgendaDbContext Contexte(string fichier) =>
        new(new DbContextOptionsBuilder<Api.Persistance.AgendaDbContext>()
            .UseSqlite($"Data Source={fichier};Default Timeout=30", sqlite =>
                sqlite.MigrationsAssembly(typeof(Api.Persistance.AgendaDbContext).Assembly.FullName))
            .Options);

    private static DateTime Utc(int annee, int mois, int jour, int heure, int minute) =>
        new(annee, mois, jour, heure, minute, 0, DateTimeKind.Utc);
}
