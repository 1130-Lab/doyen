using System.Text.Json.Serialization;

namespace CrossExchange.Doyen
{
    public class Routes
    {
        public required string BaseApiUrl { get; set; }
        public required string BaseApiVersion { get; set; }
        public required string BaseWebsiteUrl { get; set; }

        public string DrasilUrl { get; set; } = string.Empty;
        public bool DrasilEnabled { get; set; } = false;

        /// <summary>Doyen prop-firm simulator gRPC endpoint.</summary>
        public string SimUrl { get; set; } = "http://localhost:5100";

        public required ApiRoutes ApiRoutes { get; set; }
        public required WebRoutes WebRoutes { get; set; }
        public DrasilRoutes DrasilRoutes { get; set; } = new DrasilRoutes() { AlgoHub = string.Empty };

        [JsonIgnore]
        internal string NewsHub => BaseApiUrl + ApiRoutes.NewsHub;

        [JsonIgnore]
        internal string Guide => BaseWebsiteUrl + WebRoutes.Guide;

        [JsonIgnore]
        internal string Manual => BaseWebsiteUrl + WebRoutes.Manual;

        [JsonIgnore]
        internal string AlgoHub => DrasilUrl + DrasilRoutes.AlgoHub;
    }

    public class ApiRoutes
    {
        public string? ChatHub { get; set; }
        public string? NewsHub { get; set; }
    }

    public class WebRoutes
    {
        public string? Guide { get; set; }
        public string? Manual { get; set; }
    }

    public class DrasilRoutes
    {
        public required string AlgoHub { get; set; }
    }
}
