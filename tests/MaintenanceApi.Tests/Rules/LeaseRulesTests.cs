using MaintenanceApi.Exceptions;
using MaintenanceApi.Models;
using MaintenanceApi.Rules;

namespace MaintenanceApi.Tests.Rules;

public class LeaseRulesTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    [Theory]
    [InlineData("2026-01-01", null, true)]
    [InlineData("2026-01-01", "2026-06-15", true)]
    [InlineData("2026-06-15", "2026-12-31", true)]
    [InlineData("2026-01-01", "2026-06-14", false)]
    [InlineData("2026-06-16", null, false)]
    public void IsActiveOn_EvaluatesLeaseDates(string start, string? end, bool expected)
    {
        var lease = new Lease
        {
            StartDate = DateOnly.Parse(start),
            EndDate = end is null ? null : DateOnly.Parse(end)
        };

        var isActive = LeaseRules.IsActiveOn(Today).Compile();

        Assert.Equal(expected, isActive(lease));
    }

    [Fact]
    public void EnsureTenantCanReport_WithTenantHoldingActiveLease_DoesNotThrow()
    {
        LeaseRules.EnsureTenantCanReport([7], 7);
    }

    [Fact]
    public void EnsureTenantCanReport_WithoutActiveLease_Throws()
    {
        Assert.Throws<BusinessRuleException>(() => LeaseRules.EnsureTenantCanReport([], 7));
    }

    [Fact]
    public void EnsureTenantCanReport_WithAnotherTenant_Throws()
    {
        Assert.Throws<BusinessRuleException>(() => LeaseRules.EnsureTenantCanReport([8], 7));
    }

    [Fact]
    public void EnsureTenantCanReport_WithMoreThanOneActiveLease_Throws()
    {
        Assert.Throws<BusinessRuleException>(() => LeaseRules.EnsureTenantCanReport([7, 8], 7));
    }
}
