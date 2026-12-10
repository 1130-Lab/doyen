using System.Text.Json;

namespace CrossExchange.Doyen.Models.Layouts
{
    public class MainWindowLayout : DoyenLayout
    {
        public int X { get; set; }
        public int Y { get; set; }
        public double Width { get; set; } = 1920;
        public double Height { get; set; } = 1080;

        public string? SerializedDock { get; set; }

        public MainWindowLayout()
        {
            Name = nameof(MainWindowLayout);
        }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
