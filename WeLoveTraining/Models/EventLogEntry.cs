namespace WeLoveTraining.Models
{
    /// <summary>One line of the on-screen event log: when, how it is marked, and the text.</summary>
    public sealed record EventLogEntry
    {
        public DateTime Timestamp { get; init; } = DateTime.Now;

        public EventLogLevel Level { get; init; }

        public string Message { get; init; } = string.Empty;

        /// <summary>"19:11:38.018".</summary>
        public string FormattedTimestamp => Timestamp.ToString("HH:mm:ss.fff");

        /// <summary>The three-character marker between the time and the text.</summary>
        public string Prefix => Level switch
        {
            EventLogLevel.Info => "INF",
            EventLogLevel.Event => " \u2190 ",
            EventLogLevel.Command => " \u2192 ",
            EventLogLevel.Success => " \u2713 ",
            EventLogLevel.Warning => "WRN",
            EventLogLevel.Error => "ERR",
            _ => "   ",
        };
    }
}