using Microsoft.EntityFrameworkCore;
using TaskManagement.API.Data;
using TaskManagement.API.Models;

namespace TaskManagement.Tests.Helpers;

public static class TestDbContextFactory
{
    public static ApplicationDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        SeedData(context);
        return context;
    }

    private static void SeedData(ApplicationDbContext context)
    {
        var users = new List<User>
        {
            new User { Id = 1, Name = "Manager User", Email = "manager@test.com", Role = "Manager" },
            new User { Id = 2, Name = "Regular User", Email = "user@test.com", Role = "User" }
        };

        context.Users.AddRange(users);
        context.SaveChanges();
    }
}

