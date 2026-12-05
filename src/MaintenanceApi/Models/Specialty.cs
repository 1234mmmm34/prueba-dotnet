using System.Text.Json.Serialization;

namespace MaintenanceApi.Models;

[JsonConverter(typeof(JsonStringEnumConverter<Specialty>))]
public enum Specialty
{
    [JsonStringEnumMemberName("Plomería")]
    Plomeria,
    Electricidad,
    General
}
