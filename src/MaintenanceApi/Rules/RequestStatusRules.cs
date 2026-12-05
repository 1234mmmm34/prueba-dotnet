using MaintenanceApi.Exceptions;
using MaintenanceApi.Models;

namespace MaintenanceApi.Rules;

public static class RequestStatusRules
{
    private static readonly Dictionary<RequestStatus, RequestStatus[]> AllowedTransitions = new()
    {
        [RequestStatus.Abierta] = [RequestStatus.Asignada, RequestStatus.Cancelada],
        [RequestStatus.Asignada] = [RequestStatus.EnProgreso, RequestStatus.Cancelada],
        [RequestStatus.EnProgreso] = [RequestStatus.Cerrada],
        [RequestStatus.Cerrada] = [],
        [RequestStatus.Cancelada] = []
    };

    public static bool CanTransition(RequestStatus from, RequestStatus to) =>
        AllowedTransitions[from].Contains(to);

    public static void ValidateTransition(RequestStatus current, RequestStatus target, Technician? technician, int visitCount)
    {
        if (!CanTransition(current, target))
        {
            throw new BusinessRuleException($"No se puede cambiar el estado de '{current}' a '{target}'.");
        }

        if (target == RequestStatus.Asignada)
        {
            if (technician is null)
            {
                throw new BusinessRuleException("Para asignar la solicitud se requiere un técnico.");
            }

            if (!technician.IsActive)
            {
                throw new BusinessRuleException($"El técnico '{technician.FullName}' no está activo.");
            }
        }

        if (target == RequestStatus.Cerrada && visitCount < 1)
        {
            throw new BusinessRuleException("No se puede cerrar una solicitud sin visitas registradas.");
        }
    }
}
