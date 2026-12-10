using Spectre.Console.Cli;
using System.ComponentModel;

namespace Drasil.VenueSharp.Client.Commands
{
    public class BaseSettings : CommandSettings
    {
        [CommandOption("--venue <NAME>")]
        [Description("Target venue name (optional, uses default if not specified)")]
        public string? Venue { get; set; }

        [CommandOption("--format <FORMAT>")]
        [Description("Output format: table, json (default: table)")]
        public string? Format { get; set; }
    }
}
