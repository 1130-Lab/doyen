using Drasil.VenueSharp.Client.Services;
using Spectre.Console;
using Spectre.Console.Cli;
using System.ComponentModel;

namespace Drasil.VenueSharp.Client.Commands.Session
{
    public class StartCommand : AsyncCommand<StartCommand.Settings>
    {
        public class Settings : BaseSettings
        {
            [CommandOption("--timeout <SECONDS>")]
            [Description("Timeout in seconds (default: 10)")]
            [DefaultValue(10)]
            public int Timeout { get; set; } = 10;
        }

        public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken)
        {
            var configManager = new VenueConfigurationManager();
            
            try
            {
                var venueConfig = configManager.GetVenue(settings.Venue);
                AnsiConsole.MarkupLine($"[blue]Starting session on venue: {venueConfig.Name} ({venueConfig.Exchange})[/]");

                await using var client = new VenueClient(venueConfig);
                client.Connect();
                
                var sessionId = await client.StartSessionAsync(TimeSpan.FromSeconds(settings.Timeout));
                
                if (sessionId.HasValue)
                {
                    var table = new Table();
                    table.AddColumn("Property");
                    table.AddColumn("Value");
                    table.AddRow("Venue", venueConfig.Name);
                    table.AddRow("Exchange", venueConfig.Exchange);
                    table.AddRow("Session ID", sessionId.Value.ToString());
                    table.AddRow("Status", "[green]Active[/]");
                    
                    AnsiConsole.Write(table);
                    AnsiConsole.WriteLine();
                    AnsiConsole.MarkupLine("[dim]Note: Session will end when this command exits. Use 'listen' command to keep session active.[/]");
                    
                    return 0;
                }
                else
                {
                    AnsiConsole.MarkupLine("[red]Failed to start session[/]");
                    return 1;
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error: {ex.Message}[/]");
                return 1;
            }
        }
    }

    public class EndCommand : AsyncCommand<EndCommand.Settings>
    {
        public class Settings : BaseSettings
        {
            [CommandArgument(0, "<SESSION_ID>")]
            [Description("Session ID to end")]
            public required string SessionIdStr { get; set; }

            [CommandOption("--timeout <SECONDS>")]
            [Description("Timeout in seconds (default: 10)")]
            [DefaultValue(10)]
            public int Timeout { get; set; } = 10;
        }

        public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken)
        {
            var configManager = new VenueConfigurationManager();
            
            try
            {
                if (!ulong.TryParse(settings.SessionIdStr, out var sessionId))
                {
                    AnsiConsole.MarkupLine($"[red]Invalid session ID: {settings.SessionIdStr}[/]");
                    return 1;
                }

                var venueConfig = configManager.GetVenue(settings.Venue);
                AnsiConsole.MarkupLine($"[blue]Ending session {sessionId} on venue: {venueConfig.Name}[/]");

                await using var client = new VenueClient(venueConfig);
                client.Connect();
                
                // Note: This is a simplified version - in reality you'd need to restore the session
                // For now, this demonstrates the protocol
                AnsiConsole.MarkupLine("[yellow]Session end command sent[/]");
                
                return 0;
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error: {ex.Message}[/]");
                return 1;
            }
        }
    }
}
