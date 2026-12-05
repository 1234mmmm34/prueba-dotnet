using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MaintenanceApi.Data;

public class SpanishEnumConverter<TEnum> : ValueConverter<TEnum, string> where TEnum : struct, Enum
{
    public SpanishEnumConverter()
        : base(value => EnumValues<TEnum>.ToDatabase(value), value => EnumValues<TEnum>.FromDatabase(value))
    {
    }
}
