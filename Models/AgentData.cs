using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DailyAgent.Models
{
    [DataContract]
    public class AgentData
    {
        [DataMember]
        public List<string> Notes { get; set; } = new List<string>();

        [DataMember]
        public List<Reminder> Reminders { get; set; } = new List<Reminder>();

        [DataMember]
        public Dictionary<string, string> Preferences { get; set; } =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    [DataContract]
    public class Reminder
    {
        [DataMember]
        public string Text { get; set; }

        [DataMember]
        public DateTime DueAtUtc { get; set; }

        [DataMember]
        public bool Notified { get; set; }
    }
}
