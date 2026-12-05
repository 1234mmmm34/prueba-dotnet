using MaintenanceApi.Exceptions;
using MaintenanceApi.Models;
using MaintenanceApi.Rules;

namespace MaintenanceApi.Tests.Rules;

public class RequestStatusRulesTests
{
    private static readonly Technician ActiveTechnician = new() { Id = 1, FullName = "Técnico activo", IsActive = true };
    private static readonly Technician InactiveTechnician = new() { Id = 2, FullName = "Técnico inactivo", IsActive = false };

    [Theory]
    [InlineData(RequestStatus.Abierta, RequestStatus.Asignada)]
    [InlineData(RequestStatus.Abierta, RequestStatus.Cancelada)]
    [InlineData(RequestStatus.Asignada, RequestStatus.EnProgreso)]
    [InlineData(RequestStatus.Asignada, RequestStatus.Cancelada)]
    [InlineData(RequestStatus.EnProgreso, RequestStatus.Cerrada)]
    public void CanTransition_ReturnsTrue_ForAllowedTransitions(RequestStatus from, RequestStatus to)
    {
        Assert.True(RequestStatusRules.CanTransition(from, to));
    }

    [Theory]
    [InlineData(RequestStatus.Abierta, RequestStatus.EnProgreso)]
    [InlineData(RequestStatus.Abierta, RequestStatus.Cerrada)]
    [InlineData(RequestStatus.Asignada, RequestStatus.Cerrada)]
    [InlineData(RequestStatus.EnProgreso, RequestStatus.Cancelada)]
    [InlineData(RequestStatus.EnProgreso, RequestStatus.Asignada)]
    [InlineData(RequestStatus.Cerrada, RequestStatus.Abierta)]
    [InlineData(RequestStatus.Cancelada, RequestStatus.Abierta)]
    [InlineData(RequestStatus.Abierta, RequestStatus.Abierta)]
    public void CanTransition_ReturnsFalse_ForForbiddenTransitions(RequestStatus from, RequestStatus to)
    {
        Assert.False(RequestStatusRules.CanTransition(from, to));
    }

    [Fact]
    public void ValidateTransition_ToAsignada_WithActiveTechnician_DoesNotThrow()
    {
        RequestStatusRules.ValidateTransition(RequestStatus.Abierta, RequestStatus.Asignada, ActiveTechnician, 0);
    }

    [Fact]
    public void ValidateTransition_ToAsignada_WithInactiveTechnician_Throws()
    {
        Assert.Throws<BusinessRuleException>(() =>
            RequestStatusRules.ValidateTransition(RequestStatus.Abierta, RequestStatus.Asignada, InactiveTechnician, 0));
    }

    [Fact]
    public void ValidateTransition_ToAsignada_WithoutTechnician_Throws()
    {
        Assert.Throws<BusinessRuleException>(() =>
            RequestStatusRules.ValidateTransition(RequestStatus.Abierta, RequestStatus.Asignada, null, 0));
    }

    [Fact]
    public void ValidateTransition_ToCerrada_WithoutVisits_Throws()
    {
        Assert.Throws<BusinessRuleException>(() =>
            RequestStatusRules.ValidateTransition(RequestStatus.EnProgreso, RequestStatus.Cerrada, null, 0));
    }

    [Fact]
    public void ValidateTransition_ToCerrada_WithVisits_DoesNotThrow()
    {
        RequestStatusRules.ValidateTransition(RequestStatus.EnProgreso, RequestStatus.Cerrada, null, 1);
    }
}
