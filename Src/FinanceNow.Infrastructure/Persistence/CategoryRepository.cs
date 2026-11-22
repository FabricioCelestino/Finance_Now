using FinanceNow.Application.Abstractions;
using FinanceNow.Domain.Categories;
using Microsoft.EntityFrameworkCore;

namespace FinanceNow.Infrastructure.Persistence;

internal sealed class CategoryRepository(FinanceNowDbContext context) : ICategoryRepository
{
    public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(category => category.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default) =>
        await context.Categories
            .AsNoTracking()
            .OrderBy(category => category.Id)
            .ToListAsync(cancellationToken);
}
