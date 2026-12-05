using System.Text.Json.Serialization;

namespace MaintenanceApi.Models;

[JsonConverter(typeof(JsonStringEnumConverter<RequestPriority>))]
public enum RequestPriority
{
    Baja,
    Media,
    Alta,
    Urgente
}
