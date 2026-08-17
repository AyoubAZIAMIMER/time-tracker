using System.Data;
using System.Globalization;
using Dapper;

namespace TimeTracker.Core.Data;

/// <summary>
/// Registers Dapper conventions and type handlers so date/time values round-trip
/// through SQLite as culture-invariant ISO-8601 TEXT (SQLite has no native date type).
/// Must be called exactly once at startup, before any query runs.
/// </summary>
public static class DapperConfig
{
    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        // Maps snake_case columns (start, break_minutes) to PascalCase properties.
        DefaultTypeMap.MatchNamesWithUnderscores = true;

        SqlMapper.AddTypeHandler(new DateTimeHandler());
        SqlMapper.AddTypeHandler(new DateOnlyHandler());
        SqlMapper.AddTypeHandler(new TimeOnlyHandler());
    }

    private sealed class DateTimeHandler : SqlMapper.TypeHandler<DateTime>
    {
        // Written with milliseconds; read tolerantly because Microsoft.Data.Sqlite
        // may store DateTime params natively and trim trailing zero fractions.
        private const string WriteFormat = "yyyy-MM-dd HH:mm:ss.fff";

        public override void SetValue(IDbDataParameter parameter, DateTime value)
            => parameter.Value = value.ToString(WriteFormat, CultureInfo.InvariantCulture);

        public override DateTime Parse(object value)
            => value is DateTime dt
                ? dt
                : DateTime.Parse((string)value, CultureInfo.InvariantCulture,
                    DateTimeStyles.None);
    }

    private sealed class DateOnlyHandler : SqlMapper.TypeHandler<DateOnly>
    {
        private const string Format = "yyyy-MM-dd";

        public override void SetValue(IDbDataParameter parameter, DateOnly value)
            => parameter.Value = value.ToString(Format, CultureInfo.InvariantCulture);

        public override DateOnly Parse(object value)
            => DateOnly.ParseExact((string)value, Format, CultureInfo.InvariantCulture);
    }

    private sealed class TimeOnlyHandler : SqlMapper.TypeHandler<TimeOnly>
    {
        private const string Format = "HH:mm:ss";

        public override void SetValue(IDbDataParameter parameter, TimeOnly value)
            => parameter.Value = value.ToString(Format, CultureInfo.InvariantCulture);

        public override TimeOnly Parse(object value)
            => TimeOnly.ParseExact((string)value, Format, CultureInfo.InvariantCulture);
    }
}
