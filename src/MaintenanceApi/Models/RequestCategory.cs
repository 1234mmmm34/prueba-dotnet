using System.Text.Json.Serialization;

namespace MaintenanceApi.Models;

[JsonConverter(typeof(JsonStringEnumConverter<RequestCategory>))]
public enum RequestCategory
{
    [JsonStringEnumMemberName("Plomería")]
    Plomeria,
    Electricidad,
    General
}
