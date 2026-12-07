using System.Net;
using System.Net.Http.Json;
using ExpenseTracker.Api.Data;
using ExpenseTracker.Api.DTOs;

namespace ExpenseTracker.Tests;

/// <summary>
/// End-to-end tests over HTTP: the real controllers, the real cookie authentication,
/// EF Core and SQLite. Each test gets its own database through ExpenseTrackerFactory.
/// </summary>
public class ExpenseApiTests : IDisposable
{
    private readonly ExpenseTrackerFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private static async Task<HttpClient> SignInAsync(ExpenseTrackerFactory factory, string email, string password)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        return client;
    }

    [Fact]
    public async Task Register_CreatesAccountAndSignsIn()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = "newuser@example.com",
            password = "Passw0rd!",
            displayName = "New User"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me");
        Assert.NotNull(me);
        Assert.Equal("newuser@example.com", me!.Email);
        Assert.Equal("New User", me.DisplayName);
        Assert.False(me.IsAdmin);
    }

    [Fact]
    public async Task Login_WithSeededAdmin_ReturnsAdminSession()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = DbSeeder.AdminEmail,
            password = DbSeeder.AdminPassword
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me");
        Assert.NotNull(me);
        Assert.Equal(DbSeeder.AdminEmail, me!.Email);
        Assert.True(me.IsAdmin);
    }

    [Fact]
    public async Task Login_WithWrongPassword_IsRejected()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = DbSeeder.AdminEmail,
            password = "not-the-password"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Expenses_WithoutSession_ReturnUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/expenses");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UsersSeeOwnExpenses_WhileAdminSeesEverything()
    {
        var demoClient = await SignInAsync(_factory, DbSeeder.DemoEmail, DbSeeder.DemoPassword);
        var ownExpenses = await demoClient.GetFromJsonAsync<List<ExpenseDto>>("/api/expenses");

        Assert.NotNull(ownExpenses);
        Assert.NotEmpty(ownExpenses!);
        Assert.All(ownExpenses!, expense => Assert.Equal(DbSeeder.DemoEmail, expense.UserEmail));

        var adminClient = await SignInAsync(_factory, DbSeeder.AdminEmail, DbSeeder.AdminPassword);
        var allExpenses = await adminClient.GetFromJsonAsync<List<ExpenseDto>>("/api/expenses");

        Assert.NotNull(allExpenses);
        Assert.True(allExpenses!.Count > ownExpenses!.Count);
        Assert.Contains(allExpenses!, expense => expense.UserEmail == DbSeeder.AdminEmail);
    }

    [Fact]
    public async Task ExpenseCrud_WorksForOwner_AndBlocksOtherUsers()
    {
        var owner = await SignInAsync(_factory, DbSeeder.DemoEmail, DbSeeder.DemoPassword);
        var categories = await owner.GetFromJsonAsync<List<CategoryDto>>("/api/categories");
        Assert.NotNull(categories);
        Assert.NotEmpty(categories!);

        var createResponse = await owner.PostAsJsonAsync("/api/expenses", new
        {
            amount = 42.50m,
            description = "Coffee with the team",
            date = "2026-01-15",
            categoryId = categories![0].Id
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ExpenseDto>();
        Assert.NotNull(created);
        Assert.Equal(42.50m, created!.Amount);
        Assert.Equal(DbSeeder.DemoEmail, created.UserEmail);

        var updateResponse = await owner.PutAsJsonAsync($"/api/expenses/{created.Id}", new
        {
            amount = 55.75m,
            description = "Coffee with the whole team",
            date = "2026-01-16",
            categoryId = categories[1].Id
        });

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ExpenseDto>();
        Assert.Equal(55.75m, updated!.Amount);
        Assert.Equal("Coffee with the whole team", updated.Description);

        // A different, non-admin user must not reach the row at all.
        var stranger = await SignInAsync(_factory, DbSeeder.AdminEmail, DbSeeder.AdminPassword);
        var adminOnly = await stranger.GetFromJsonAsync<List<AdminUserDto>>("/api/admin/users");
        Assert.NotNull(adminOnly);

        var secondUserClient = _factory.CreateClient();
        await secondUserClient.PostAsJsonAsync("/api/auth/register", new
        {
            email = "stranger@example.com",
            password = "Passw0rd!",
            displayName = "Stranger"
        });

        var forbiddenGet = await secondUserClient.GetAsync($"/api/expenses/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, forbiddenGet.StatusCode);

        var forbiddenDelete = await secondUserClient.DeleteAsync($"/api/expenses/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, forbiddenDelete.StatusCode);

        var deleteResponse = await owner.DeleteAsync($"/api/expenses/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var goneResponse = await owner.GetAsync($"/api/expenses/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, goneResponse.StatusCode);
    }
}
