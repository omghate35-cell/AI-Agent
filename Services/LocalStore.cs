using System;
using System.IO;
using System.Runtime.Serialization.Json;
using DailyAgent.Models;

namespace DailyAgent.Services
{
    public class LocalStore
    {
        private readonly string _filePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DailyAgent",
            "agent-data.json");

        public AgentData Load()
        {
            if (!File.Exists(_filePath))
            {
                return new AgentData();
            }

            AgentData data;
            using (var stream = File.OpenRead(_filePath))
            {
                data = (AgentData)new DataContractJsonSerializer(typeof(AgentData)).ReadObject(stream);
            }

            if (data == null)
            {
                throw new InvalidDataException("The saved assistant data is empty or invalid.");
            }

            data.Notes = data.Notes ?? new System.Collections.Generic.List<string>();
            data.Reminders = data.Reminders ?? new System.Collections.Generic.List<Reminder>();
            data.Preferences = data.Preferences ??
                new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            return data;
        }

        public void Save(AgentData data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath));
            using (var stream = File.Create(_filePath))
            {
                new DataContractJsonSerializer(typeof(AgentData)).WriteObject(stream, data);
            }
        }
    }
}
