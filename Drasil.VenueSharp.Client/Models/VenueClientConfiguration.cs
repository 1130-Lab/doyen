namespace Drasil.VenueSharp.Client.Models
{
    public class VenueClientConfiguration
    {
        public List<VenueConfiguration> Venues { get; set; } = new();
        public string DefaultVenue { get; set; } = string.Empty;
        public string OutputFormat { get; set; } = "table";
    }

    public class VenueConfiguration
    {
        public string Name { get; set; } = string.Empty;
        public string Exchange { get; set; } = string.Empty;
        public string DataPublisherAddress { get; set; } = string.Empty;
        public int DataPublisherPort { get; set; }
        public string DataRouterAddress { get; set; } = string.Empty;
        public int DataRouterPort { get; set; }
        public string OrderPublisherAddress { get; set; } = string.Empty;
        public int OrderPublisherPort { get; set; }
        public string OrderRouterAddress { get; set; } = string.Empty;
        public int OrderRouterPort { get; set; }
        public bool IsDefault { get; set; }
    }
}
