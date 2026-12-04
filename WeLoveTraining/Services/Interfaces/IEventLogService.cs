using System.Collections.ObjectModel;
using WeLoveTraining.Models;

namespace WeLoveTraining.Services.Interfaces
{
    /// <summary>
    /// The on-screen event log (EventLog.xaml): timestamped, color-coded lines for what the operator did and what
    /// happened. It sits beside the NLog file log (which keeps the full detail, including exceptions); this one is for reading while
    /// working. Safe to call from any thread.
    /// </summary>
    public interface IEventLogService
    {
        /// <summary>The lines, oldest first. Changes only on the UI thread, so a view can bind to it.</summary>
        ObservableCollection<EventLogEntry> Entries { get; }

        void LogInfo(string message);

        void LogEvent(string message);

        void LogCommand(string message);

        void LogSuccess(string message);

        void LogWarning(string message);

        void LogError(string message);

        /// <summary>Removes every line.</summary>
        void Clear();
    }
}