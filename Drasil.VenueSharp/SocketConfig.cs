namespace Drasil.VenueSharp
{
    public class SocketConfig
    {
        public string? DataPublisherAddress { get; set; }
        public int DataPublisherPort { get; set; }

        public string? DataRouterAddress { get; set; }
        public int DataRouterPort { get; set; }

        public string? OrderRouterAddress { get; set; }
        public int OrderRouterPort { get; set; }

        public string? OrderPublisherAddress { get; set; }
        public int OrderPublisherPort { get; set; }
    }
}
