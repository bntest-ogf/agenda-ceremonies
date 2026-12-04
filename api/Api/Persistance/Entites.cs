using Api.Ical;

namespace Api.Persistance;

public sealed class Agence
{
    public Guid Id { get; set; }
    public required string Nom { get; set; }
    public required string FuseauIana { get; set; }
}

public sealed class Salle
{
    public Guid Id { get; set; }
    public required string Nom { get; set; }
    public Guid AgenceId { get; set; }
    public Agence? Agence { get; set; }
}

public sealed class Ceremonie
{
    public Guid Id { get; set; }
    public required string ReferenceDossier { get; set; }
    public required string Type { get; set; }
    public Guid SalleId { get; set; }
    public Salle? Salle { get; set; }
    public DateTime DebutUtc { get; set; }
    public int DureeMinutes { get; set; }
    public StatutCeremonie Statut { get; set; }
}
