using MaintenanceApi.Exceptions;
using MaintenanceApi.Models;
using MaintenanceApi.Rules;

namespace MaintenanceApi.Tests.Rules;

public class VisitRulesTests
{
    private static readonly DateTime CreatedAt = new(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(RequestStatus.Asignada)]
    [InlineData(RequestStatus.EnProgreso)]
    public void ValidateNewVisit_OnAcceptingStatus_DoesNotThrow(RequestStatus status)
    {
        VisitRules.ValidateNewVisit(status, CreatedAt, CreatedAt.AddHours(2), 500m);
    }

    [Theory]
    [InlineData(RequestStatus.Abierta)]
    [InlineData(RequestStatus.Cerrada)]
    [InlineData(RequestStatus.Cancelada)]
    public void ValidateNewVisit_OnOtherStatus_Throws(RequestStatus status)
    {
        Assert.Throws<BusinessRuleException>(() =>
            VisitRules.ValidateNewVisit(status, CreatedAt, CreatedAt.AddHours(2), 500m));
    }

    [Fact]
    public void ValidateNewVisit_WithNegativeCost_Throws()
    {
        Assert.Throws<BusinessRuleException>(() =>
            VisitRules.ValidateNewVisit(RequestStatus.EnProgreso, CreatedAt, CreatedAt.AddHours(2), -1m));
    }

    [Fact]
    public void ValidateNewVisit_WithZeroCost_DoesNotThrow()
    {
        VisitRules.ValidateNewVisit(RequestStatus.EnProgreso, CreatedAt, CreatedAt.AddHours(2), 0m);
    }

    [Fact]
    public void ValidateNewVisit_BeforeRequestCreation_Throws()
    {
        Assert.Throws<BusinessRuleException>(() =>
            VisitRules.ValidateNewVisit(RequestStatus.EnProgreso, CreatedAt, CreatedAt.AddHours(-1), 500m));
    }
}
