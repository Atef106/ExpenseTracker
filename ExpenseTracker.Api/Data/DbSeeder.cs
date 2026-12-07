using ExpenseTracker.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Data;

/// <summary>
/// Creates the default roles, the admin and demo accounts, the categories and a few sample expenses.
/// Every step is idempotent, so it is safe to run on each startup.
/// </summary>
public static class DbSeeder
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";

    public const string AdminEmail = "admin@expensetracker.local";
    public const string AdminPassword = "Admin#12345";
    public const string DemoEmail = "demo@expensetracker.local";
    public const string DemoPassword = "Demo#12345";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await SeedRolesAsync(roleManager);
        var admin = await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "Admin User", AdminRole);
        var demo = await EnsureUserAsync(userManager, DemoEmail, DemoPassword, "Demo User", UserRole);

        await SeedCategoriesAsync(db);
        await SeedExpensesAsync(db, admin, demo);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { AdminRole, UserRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string displayName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not seed user {email}: {string.Join("; ", createResult.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static async Task SeedCategoriesAsync(AppDbContext db)
    {
        if (await db.Categories.AnyAsync())
        {
            return;
        }

        db.Categories.AddRange(
            new Category { Name = "Food" },
            new Category { Name = "Transport" },
            new Category { Name = "Bills" },
            new Category { Name = "Entertainment" });

        await db.SaveChangesAsync();
    }

    private static async Task SeedExpensesAsync(AppDbContext db, ApplicationUser admin, ApplicationUser demo)
    {
        if (await db.Expenses.AnyAsync())
        {
            return;
        }

        var categories = await db.Categories.OrderBy(c => c.Id).ToListAsync();
        var food = categories[0].Id;
        var transport = categories[1].Id;
        var bills = categories[2].Id;
        var entertainment = categories[3].Id;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        db.Expenses.AddRange(
            new Expense { Amount = 120.50m, Description = "Weekly groceries", Date = today.AddDays(-2), CategoryId = food, UserId = demo.Id },
            new Expense { Amount = 15.00m, Description = "Metro card top-up", Date = today.AddDays(-4), CategoryId = transport, UserId = demo.Id },
            new Expense { Amount = 89.99m, Description = "Internet bill", Date = today.AddDays(-7), CategoryId = bills, UserId = demo.Id },
            new Expense { Amount = 32.75m, Description = "Cinema tickets", Date = today.AddDays(-9), CategoryId = entertainment, UserId = demo.Id },
            new Expense { Amount = 250.00m, Description = "Team lunch", Date = today.AddDays(-1), CategoryId = food, UserId = admin.Id },
            new Expense { Amount = 60.00m, Description = "Taxi to airport", Date = today.AddDays(-5), CategoryId = transport, UserId = admin.Id });

        await db.SaveChangesAsync();
    }
}
