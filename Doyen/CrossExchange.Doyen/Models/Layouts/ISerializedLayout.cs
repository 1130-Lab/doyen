using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CrossExchange.Doyen.Models.Layouts
{
    public interface ISerializedLayout
    {
        DoyenLayout? CurrentLayout { get; set; }
        string SaveLayout();
        void LoadLayout(string layout);
    }

    public class DoyenLayout
    {
        public string? Name { get; protected set; }

        [JsonIgnore]
        internal string? Json
        {
            get => ToString();
        }
    }
}
