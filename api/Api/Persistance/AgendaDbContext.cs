using Api.Ical;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Api.Persistance;

public sealed class AgendaDbContext(DbContextOptions<AgendaDbContext> options) : DbContext(options)
{
    public static readonly Guid AgenceParisId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
    public static readonly Guid SalleParisId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public DbSet<Agence> Agences => Set<Agence>();
    public DbSet<Salle> Salles => Set<Salle>();
    public DbSet<Ceremonie> Ceremonies => Set<Ceremonie>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Agence>(e =>
        {
            e.Property(a => a.Nom).HasMaxLength(100);
            e.Property(a => a.FuseauIana).HasMaxLength(64);
            e.HasData(new Agence { Id = AgenceParisId, Nom = "Agence Paris (fictive)", FuseauIana = "Europe/Paris" });
        });

        modelBuilder.Entity<Salle>(e =>
        {
            e.Property(s => s.Nom).HasMaxLength(100);
            e.HasOne(s => s.Agence).WithMany().HasForeignKey(s => s.AgenceId);
            e.HasData(new Salle { Id = SalleParisId, Nom = "Salle A (fictive)", AgenceId = AgenceParisId });
        });

        modelBuilder.Entity<Ceremonie>(e =>
        {
            e.Property(c => c.ReferenceDossier).HasMaxLength(13);
            e.Property(c => c.Type).HasMaxLength(50);
            e.Property(c => c.Statut).HasConversion<string>().HasMaxLength(20);
            e.HasOne(c => c.Salle).WithMany().HasForeignKey(c => c.SalleId);
            e.HasIndex(c => new { c.SalleId, c.DebutUtc });
            e.HasData(
                new Ceremonie
                {
                    Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"), ReferenceDossier = "DOS-2026-0412", Type = "Mariage",
                    SalleId = SalleParisId, DebutUtc = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc),
                    DureeMinutes = 60, Statut = StatutCeremonie.Confirmee,
                },
                new Ceremonie
                {
                    Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002"), ReferenceDossier = "DOS-2026-0413", Type = "Obsèques",
                    SalleId = SalleParisId, DebutUtc = new DateTime(2026, 12, 2, 14, 0, 0, DateTimeKind.Utc),
                    DureeMinutes = 90, Statut = StatutCeremonie.AConfirmer,
                },
                new Ceremonie
                {
                    Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003"), ReferenceDossier = "DOS-2026-0414", Type = "Baptême",
                    SalleId = SalleParisId, DebutUtc = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc),
                    DureeMinutes = 45, Statut = StatutCeremonie.Annulee,
                });
        });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite perd le Kind : on force l'UTC à la lecture.
        configurationBuilder.Properties<DateTime>().HaveConversion<InstantUtcConverter>();
    }

    private sealed class InstantUtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
