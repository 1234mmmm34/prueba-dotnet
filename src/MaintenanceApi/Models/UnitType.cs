using System.Text.Json.Serialization;

namespace MaintenanceApi.Models;

[JsonConverter(typeof(JsonStringEnumConverter<UnitType>))]
public enum UnitType
{
    Departamento,
    Local
}
