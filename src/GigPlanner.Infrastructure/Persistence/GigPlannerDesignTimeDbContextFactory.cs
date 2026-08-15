using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GigPlanner.Infrastructure.Persistence;

public sealed class GigPlannerDesignTimeDbContextFactory : IDesignTimeDbContextFactory<GigPlannerDbContext>
{
    public GigPlannerDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<GigPlannerDbContext>()
            .UseSqlite("Data Source=gig-planner.design.db")
            .Options;
        return new GigPlannerDbContext(options);
    }
}
