using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using WeLoveTraining.Models;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services
{
    /// <summary>
    /// <see cref="IEventLogService"/>: adds lines to <see cref="Entries"/> on the UI thread (a call from another thread is queued, in
    /// order). Keeps only the newest <see cref="MaxEntries"/> lines so a long session cannot grow the list without limit.
    /// </summary>
    public sealed class EventLogService : IEventLogService
    {
        /// <summary>Older lines are dropped past this many.</summary>
        private const int MaxEntries = 2000;

        public ObservableCollection<EventLogEntry> Entries { get; } = [];

        public void LogInfo(string message) => Add(EventLogLevel.Info, message);

        public void LogEvent(string message) => Add(EventLogLevel.Event, message);

        public void LogCommand(string message) => Add(EventLogLevel.Command, message);

        public void LogSuccess(string message) => Add(EventLogLevel.Success, message);

        public void LogWarning(string message) => Add(EventLogLevel.Warning, message);

        public void LogError(string message) => Add(EventLogLevel.Error, message);

        public void Clear() => RunOnUiThread(Entries.Clear);

        private void Add(EventLogLevel level, string message)
        {
            var entry = new EventLogEntry { Level = level, Message = message };
            RunOnUiThread(() =>
            {
                Entries.Add(entry);
                while (Entries.Count > MaxEntries)
                {
                    Entries.RemoveAt(0);
                }
            });
        }

        private static void RunOnUiThread(Action action)
        {
            Dispatcher? dispatcher = Application.Current?.Dispatcher;
            if (dispatcher is null || dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                dispatcher.InvokeAsync(action);
            }
        }
    }
}