using Drasil.VenueSharp.Client.Services;
using Spectre.Console;
using Spectre.Console.Cli;
using System.ComponentModel;

namespace Drasil.VenueSharp.Client.Commands.Config
{
    public class ShowCommand : Command<ShowCommand.Settings>
    {
        public class Settings : CommandSettings
        {
        }

        public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
        {
            var configManager = new VenueConfigurationManager();
            
            try
            {
                var venues = configManager.GetAllVenues().ToList();
                
                if (venues.Count == 0)
                {
                    AnsiConsole.MarkupLine("[yellow]No venues configured[/]");
                    return 0;
                }

                var table = new Table();
                table.Border = TableBorder.Rounded;
                table.Title("[yellow]VenueSharp Client Configuration[/]");
                
                table.AddColumn("Name");
                table.AddColumn("Exchange");
                table.AddColumn("Data Publisher");
                table.AddColumn("Order Router");
                table.AddColumn("Default");
                
                foreach (var venue in venues)
                {
                    table.AddRow(
                        venue.Name,
                        venue.Exchange,
                        $"{venue.DataPublisherAddress}:{venue.DataPublisherPort}",
                        $"{venue.OrderRouterAddress}:{venue.OrderRouterPort}",
                        venue.IsDefault ? "[green]?[/]" : ""
                    );
                }
                
                AnsiConsole.Write(table);
                AnsiConsole.WriteLine();
                AnsiConsole.MarkupLine($"Output Format: [cyan]{configManager.GetOutputFormat()}[/]");
                
                return 0;
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error: {ex.Message}[/]");
                return 1;
            }
        }
    }

    public class TestConnectionCommand : AsyncCommand<TestConnectionCommand.Settings>
    {
        public class Settings : BaseSettings
        {
        }

        public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken)
        {
            var configManager = new VenueConfigurationManager();
            
            try
            {
                var venueConfig = configManager.GetVenue(settings.Venue);
                
                AnsiConsole.Status()
                    .Start($"Testing connection to {venueConfig.Name}...", ctx =>
                    {
                        var client = new VenueClient(venueConfig);
                        client.Connect();
                    });
                
                AnsiConsole.MarkupLine($"[green]? Connection successful to {venueConfig.Name}[/]");
                
                var table = new Table();
                table.AddColumn("Endpoint");
                table.AddColumn("Address");
                table.AddRow("Data Publisher", $"tcp://{venueConfig.DataPublisherAddress}:{venueConfig.DataPublisherPort}");
                table.AddRow("Data Router", $"tcp://{venueConfig.DataRouterAddress}:{venueConfig.DataRouterPort}");
                table.AddRow("Order Publisher", $"tcp://{venueConfig.OrderPublisherAddress}:{venueConfig.OrderPublisherPort}");
                table.AddRow("Order Router", $"tcp://{venueConfig.OrderRouterAddress}:{venueConfig.OrderRouterPort}");
                
                AnsiConsole.Write(table);
                
                return 0;
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]? Connection failed: {ex.Message}[/]");
                return 1;
            }
        }
    }
}
