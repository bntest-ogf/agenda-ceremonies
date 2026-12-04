using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure;

public class AgendaDbContext(DbContextOptions options) : DbContext(options)
{
    public static readonly Guid AgenceParisId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
    public static readonly Guid SalleParisId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid EquipeParisId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public DbSet<Agence> Agences => Set<Agence>();
    public DbSet<Salle> Salles => Set<Salle>();
    public DbSet<Equipe> Equipes => Set<Equipe>();
    public DbSet<TypeCeremonie> TypesCeremonie => Set<TypeCeremonie>();
    public DbSet<CeremonieStockee> Ceremonies => Set<CeremonieStockee>();
    public DbSet<AgendaMutex> AgendaMutexes => Set<AgendaMutex>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Agence>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Nom).HasMaxLength(100);
            e.Property(a => a.FuseauIana).HasMaxLength(64);
            e.HasData(new Agence { Id = AgenceParisId, Nom = "Agence Paris (fictive)", FuseauIana = "Europe/Paris" });
        });

        modelBuilder.Entity<Salle>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.Nom).HasMaxLength(100);
            e.HasOne(s => s.Agence).WithMany().HasForeignKey(s => s.AgenceId);
            e.HasData(new Salle { Id = SalleParisId, Nom = "Salle A (fictive)", AgenceId = AgenceParisId });
        });

        modelBuilder.Entity<Equipe>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(32);
            e.HasOne(x => x.Agence).WithMany().HasForeignKey(x => x.AgenceId);
            e.HasData(new Equipe { Id = EquipeParisId, Code = "EQ-PARIS-A", AgenceId = AgenceParisId });
        });

        modelBuilder.Entity<TypeCeremonie>(e =>
        {
            e.HasKey(x => x.Code);
            e.Property(x => x.Code).HasMaxLength(50);
            e.HasData(
                new TypeCeremonie { Code = "Mariage" },
                new TypeCeremonie { Code = "Obsèques" },
                new TypeCeremonie { Code = "Baptême" });
        });

        modelBuilder.Entity<CeremonieStockee>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.ReferenceDossier).HasMaxLength(13);
            e.Property(c => c.Type).HasMaxLength(50);
            e.Property(c => c.Statut).HasConversion<string>().HasMaxLength(20);
            e.HasOne<Agence>().WithMany().HasForeignKey(c => c.AgenceId);
            e.HasOne<Salle>().WithMany().HasForeignKey(c => c.SalleId);
            e.HasOne<Equipe>().WithMany().HasForeignKey(c => c.EquipeId);
            e.HasOne<TypeCeremonie>().WithMany().HasForeignKey(c => c.Type);
            e.HasIndex(c => new { c.SalleId, c.DebutUtc });
            e.HasIndex(c => new { c.EquipeId, c.DebutUtc });
            e.HasData(
                new CeremonieStockee
                {
                    Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"),
                    ReferenceDossier = "DOS-2026-0412", Type = "Mariage", AgenceId = AgenceParisId,
                    SalleId = SalleParisId, EquipeId = EquipeParisId,
                    DebutUtc = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc),
                    DureeMinutes = 60, Statut = StatutCeremonie.Confirmee,
                },
                new CeremonieStockee
                {
                    Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002"),
                    ReferenceDossier = "DOS-2026-0413", Type = "Obsèques", AgenceId = AgenceParisId,
                    SalleId = SalleParisId, EquipeId = EquipeParisId,
                    DebutUtc = new DateTime(2026, 12, 2, 14, 0, 0, DateTimeKind.Utc),
                    DureeMinutes = 90, Statut = StatutCeremonie.AConfirmer,
                },
                new CeremonieStockee
                {
                    Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003"),
                    ReferenceDossier = "DOS-2026-0414", Type = "Baptême", AgenceId = AgenceParisId,
                    SalleId = SalleParisId, EquipeId = EquipeParisId,
                    DebutUtc = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc),
                    DureeMinutes = 45, Statut = StatutCeremonie.Annulee,
                });
        });

        modelBuilder.Entity<AgendaMutex>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasData(new AgendaMutex { Id = 1, Revision = 0 });
        });
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<InstantUtcConverter>();
    }

    private sealed class InstantUtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
