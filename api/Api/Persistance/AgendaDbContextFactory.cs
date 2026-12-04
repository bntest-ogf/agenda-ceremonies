using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Api.Persistance;

// Utilisée uniquement par `dotnet ef` pour générer les migrations.
public sealed class AgendaDbContextFactory : IDesignTimeDbContextFactory<AgendaDbContext>
{
    public AgendaDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AgendaDbContext>().UseSqlite("Data Source=agenda.db").Options);
}
