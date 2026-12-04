namespace Api.Persistance;

public sealed class AgendaDbContext(Microsoft.EntityFrameworkCore.DbContextOptions<AgendaDbContext> options)
    : Infrastructure.AgendaDbContext(options);
