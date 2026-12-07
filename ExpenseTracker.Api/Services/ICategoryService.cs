using ExpenseTracker.Api.DTOs;

namespace ExpenseTracker.Api.Services;

/// <summary>Read access to the shared expense categories.</summary>
public interface ICategoryService
{
    Task<List<CategoryDto>> GetCategoriesAsync();
}
