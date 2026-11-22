using FinanceNow.Application.Abstractions;
using FinanceNow.Domain.Categories;

namespace FinanceNow.Application.Categories;

public sealed class ListCategoriesQueryHandler(ICategoryRepository categories)
{
    public async Task<IReadOnlyList<Category>> HandleAsync(CancellationToken cancellationToken = default) =>
        (await categories.ListAsync(cancellationToken)).OrderBy(category => category.Id).ToArray();
}
