using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Qyntra.Infrastructure.Data;

public class QyntraDbContextFactory : IDesignTimeDbContextFactory<QyntraDbContext>
{
    public QyntraDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<QyntraDbContext>();
        optionsBuilder.UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=QyntraAiDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True");
        return new QyntraDbContext(optionsBuilder.Options);
    }
}
