using System.Text.Json.Serialization;

namespace MaintenanceApi.Models;

[JsonConverter(typeof(JsonStringEnumConverter<RequestStatus>))]
public enum RequestStatus
{
    Abierta,
    Asignada,
    EnProgreso,
    Cerrada,
    Cancelada
}
