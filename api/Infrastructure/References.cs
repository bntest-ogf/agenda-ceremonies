using Domain;

namespace Infrastructure;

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

public sealed class Equipe
{
    public Guid Id { get; set; }
    public required string Code { get; set; }
    public Guid AgenceId { get; set; }
    public Agence? Agence { get; set; }
}

public sealed class TypeCeremonie
{
    public required string Code { get; set; }
}

public sealed class CeremonieStockee
{
    public Guid Id { get; set; }
    public required string ReferenceDossier { get; set; }
    public required string Type { get; set; }
    public Guid AgenceId { get; set; }
    public Guid SalleId { get; set; }
    public Guid EquipeId { get; set; }
    public DateTime DebutUtc { get; set; }
    public int DureeMinutes { get; set; }
    public StatutCeremonie Statut { get; set; }
}

public sealed class AgendaMutex
{
    public int Id { get; set; }
    public long Revision { get; set; }
}

public sealed record CeremonieEnregistree(
    Guid Id,
    string ReferenceDossier,
    string Type,
    Guid AgenceId,
    Guid SalleId,
    Guid EquipeId,
    DateTime DebutUtc,
    int DureeMinutes,
    StatutCeremonie Statut);
