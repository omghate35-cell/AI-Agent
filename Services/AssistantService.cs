using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using DailyAgent.Models;

namespace DailyAgent.Services
{
    public class AssistantService
    {
        private readonly AgentData _data;
        private readonly LocalStore _store;
        private Action _pendingAction;

        public AssistantService(AgentData data, LocalStore store)
        {
            _data = data;
            _store = store;
        }

        public event Action<string> ReminderDue;

        public string Handle(string command)
        {
            var input = (command ?? string.Empty).Trim();
            if (input.Length == 0)
            {
                return "I didn't hear a command. Try adding a note or setting a reminder.";
            }

            if (_pendingAction != null)
            {
                if (input.Equals("confirm", StringComparison.OrdinalIgnoreCase))
                {
                    var action = _pendingAction;
                    _pendingAction = null;
                    action();
                    return "Done.";
                }

                if (input.Equals("cancel", StringComparison.OrdinalIgnoreCase))
                {
                    _pendingAction = null;
                    return "Cancelled.";
                }

                return "Please say or type \"confirm\" to proceed, or \"cancel\".";
            }

            var lower = input.ToLowerInvariant();
            if (lower.StartsWith("add note ") || lower.StartsWith("note "))
            {
                var note = input.Substring(lower.StartsWith("add note ") ? 9 : 5).Trim();
                if (note.Length == 0) return "Tell me what you'd like me to note.";
                _data.Notes.Add(note);
                _store.Save(_data);
                return "Note saved.";
            }

            if (lower == "show notes" || lower == "read my notes")
            {
                return _data.Notes.Count == 0
                    ? "You don't have any saved notes."
                    : string.Join(Environment.NewLine, _data.Notes
                        .Select((note, index) => string.Format(
                            CultureInfo.CurrentCulture, "{0}. {1}", index + 1, note)));
            }

            if (lower == "delete all notes")
            {
                _pendingAction = () =>
                {
                    _data.Notes.Clear();
                    _store.Save(_data);
                };
                return "This will permanently delete all saved notes. Say \"confirm\" or \"cancel\".";
            }

            var reminderMatch = Regex.Match(input,
                @"^remind me to\s+(.+?)\s+in\s+(\d+)\s+(minute|minutes|hour|hours)$",
                RegexOptions.IgnoreCase);
            if (reminderMatch.Success &&
                int.TryParse(reminderMatch.Groups[2].Value, out var amount) &&
                amount > 0 && amount <= 10080)
            {
                var unit = reminderMatch.Groups[3].Value.StartsWith("hour", StringComparison.OrdinalIgnoreCase)
                    ? TimeSpan.FromHours(amount)
                    : TimeSpan.FromMinutes(amount);
                _data.Reminders.Add(new Reminder
                {
                    Text = reminderMatch.Groups[1].Value.Trim(),
                    DueAtUtc = DateTime.UtcNow.Add(unit)
                });
                _store.Save(_data);
                return "Reminder set.";
            }

            if (lower == "show reminders")
            {
                var active = _data.Reminders.FindAll(reminder => !reminder.Notified);
                return active.Count == 0
                    ? "You don't have any active reminders."
                    : string.Join(Environment.NewLine, active.ConvertAll(reminder =>
                        string.Format(CultureInfo.CurrentCulture, "{0:g}: {1}",
                            reminder.DueAtUtc.ToLocalTime(), reminder.Text)));
            }

            if (lower.StartsWith("i prefer "))
            {
                _data.Preferences["general"] = input.Substring(9).Trim();
                _store.Save(_data);
                return "I'll remember that preference on this device. You can change or clear it in Preferences.";
            }

            if (lower == "what have you learned")
            {
                return _data.Preferences.Count == 0
                    ? "I haven't learned any preferences yet."
                    : string.Join(Environment.NewLine, _data.Preferences.Select(pair =>
                        pair.Key + ": " + pair.Value));
            }

            if (lower == "forget preferences")
            {
                _pendingAction = () =>
                {
                    _data.Preferences.Clear();
                    _store.Save(_data);
                };
                return "This will clear your saved preferences. Say \"confirm\" or \"cancel\".";
            }

            if (lower == "open calculator")
            {
                _pendingAction = () => Process.Start(new ProcessStartInfo("calc.exe") { UseShellExecute = true });
                return "I can open Calculator. Say \"confirm\" or \"cancel\".";
            }

            if (lower.StartsWith("open website "))
            {
                var address = input.Substring(13).Trim();
                if (!address.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                    !Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
                    uri.Scheme != Uri.UriSchemeHttps)
                {
                    return "For safety, provide a complete HTTPS address, for example: open website https://example.com";
                }

                _pendingAction = () =>
                    Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                return "I can open " + uri.Host + ". Say \"confirm\" or \"cancel\".";
            }

            return "I can save notes, set reminders, remember preferences, open Calculator, or open an HTTPS website. " +
                   "For example: \"remind me to stretch in 20 minutes\".";
        }

        public void CheckReminders()
        {
            var changed = false;
            foreach (var reminder in _data.Reminders)
            {
                if (!reminder.Notified && reminder.DueAtUtc <= DateTime.UtcNow)
                {
                    reminder.Notified = true;
                    changed = true;
                    ReminderDue?.Invoke("Reminder: " + reminder.Text);
                }
            }

            if (changed) _store.Save(_data);
        }
    }
}
