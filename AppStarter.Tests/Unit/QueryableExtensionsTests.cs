using AppStarter.Domain.Extensions;

namespace AppStarter.Tests.Unit;

public class QueryableExtensionsTests
{
    private static readonly IQueryable<int> Numbers = new[] { 1, 2, 3, 4, 5, 6 }.AsQueryable();

    [Fact]
    public void WhereIf_ConditionTrue_AppliesTheFilter()
        => Assert.Equal([2, 4, 6], Numbers.WhereIf(true, n => n % 2 == 0).ToList());

    [Fact]
    public void WhereIf_ConditionFalse_IgnoresTheFilter()
        => Assert.Equal(6, Numbers.WhereIf(false, n => n % 2 == 0).Count());
}
