using MaintenanceApi.Exceptions;
using MaintenanceApi.Models;

namespace MaintenanceApi.Rules;

public static class VisitRules
{
    private static readonly RequestStatus[] StatusesThatAcceptVisits = [RequestStatus.Asignada, RequestStatus.EnProgreso];

    public static void ValidateNewVisit(RequestStatus requestStatus, DateTime requestCreatedAt, DateTime visitDate, decimal cost)
    {
        if (!StatusesThatAcceptVisits.Contains(requestStatus))
        {
            throw new BusinessRuleException($"No se pueden registrar visitas en una solicitud con estado '{requestStatus}'.");
        }

        if (visitDate < requestCreatedAt)
        {
            throw new BusinessRuleException("La fecha de la visita no puede ser anterior a la creación de la solicitud.");
        }

        if (cost < 0)
        {
            throw new BusinessRuleException("El costo de la visita no puede ser negativo.");
        }
    }
}
