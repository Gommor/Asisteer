using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Asisteer.Data;

/// <summary>Yalnızca "dotnet ef migrations add" için: veritabanına bağlanmadan modeli kurar.</summary>
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=asisteer_tasarim;Username=postgres")
            .Options);
}
