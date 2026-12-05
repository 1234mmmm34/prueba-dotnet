using System.Linq.Expressions;
using MaintenanceApi.Exceptions;
using MaintenanceApi.Models;

namespace MaintenanceApi.Rules;

public static class LeaseRules
{
    public static Expression<Func<Lease, bool>> IsActiveOn(DateOnly date) =>
        lease => lease.StartDate <= date && (lease.EndDate == null || lease.EndDate >= date);

    public static void EnsureTenantCanReport(IReadOnlyCollection<int> activeLeaseTenantIds, int tenantId)
    {
        if (activeLeaseTenantIds.Count == 0)
        {
            throw new BusinessRuleException("La unidad no tiene un contrato vigente.");
        }

        if (activeLeaseTenantIds.Count > 1)
        {
            throw new BusinessRuleException("La unidad tiene más de un contrato vigente; los datos de contratos son inconsistentes.");
        }

        if (activeLeaseTenantIds.First() != tenantId)
        {
            throw new BusinessRuleException("El inquilino no tiene un contrato vigente en esta unidad.");
        }
    }
}
