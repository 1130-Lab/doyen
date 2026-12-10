using Drasil.VenueSharp.Client.Models;
using Microsoft.Extensions.Configuration;
using Spectre.Console;

namespace Drasil.VenueSharp.Client.Services
{
    public class VenueConfigurationManager
    {
        private readonly VenueClientConfiguration _config;
        private readonly string _configPath;

        public VenueConfigurationManager(string? configPath = null)
        {
            _configPath = configPath ?? Path.Combine(
                AppContext.BaseDirectory,
                "venue-config.json"
            );

            var configuration = new ConfigurationBuilder()
                .AddJsonFile(_configPath, optional: true, reloadOnChange: true)
                .Build();

            _config = configuration.Get<VenueClientConfiguration>() ?? new VenueClientConfiguration();

            // Set default venue if specified
            if (!string.IsNullOrEmpty(_config.DefaultVenue))
            {
                var defaultVenue = _config.Venues.FirstOrDefault(v => v.Name == _config.DefaultVenue);
                if (defaultVenue != null)
                {
                    defaultVenue.IsDefault = true;
                }
            }
        }

        public VenueConfiguration GetVenue(string? name = null)
        {
            if (string.IsNullOrEmpty(name))
            {
                // Get default venue
                var defaultVenue = _config.Venues.FirstOrDefault(v => v.IsDefault);
                if (defaultVenue == null)
                {
                    throw new InvalidOperationException(
                        "No default venue configured. Use --venue option or set a default venue."
                    );
                }
                return defaultVenue;
            }

            var venue = _config.Venues.FirstOrDefault(
                v => v.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
            );

            if (venue == null)
            {
                throw new InvalidOperationException($"Venue '{name}' not found in configuration.");
            }

            return venue;
        }

        public IEnumerable<VenueConfiguration> GetAllVenues() => _config.Venues;

        public string GetOutputFormat() => _config.OutputFormat;
    }
}
