namespace WeLoveTraining.Models
{
    /// <summary>
    /// How an event log line is marked and colored. Named EventLog... so it cannot be mistaken for
    /// <c>Microsoft.Extensions.Logging.LogLevel</c>, which the file log (NLog) uses.
    /// </summary>
    public enum EventLogLevel
    {
        /// <summary>Plain information ("INF").</summary>
        Info,

        /// <summary>Something that came in ("←").</summary>
        Event,

        /// <summary>Something the app started ("→").</summary>
        Command,

        /// <summary>A step finished ("✓").</summary>
        Success,

        /// <summary>Something odd but not fatal ("WRN").</summary>
        Warning,

        /// <summary>Something failed ("ERR").</summary>
        Error,
    }
}