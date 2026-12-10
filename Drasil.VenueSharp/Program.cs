using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Drasil.VenueSharp.Messages;
using NetMQ;
using NetMQ.Sockets;
using Serilog;

namespace Drasil.VenueSharp
{
    internal static class Program
    {
        private static string _currentPath = AppDomain.CurrentDomain.BaseDirectory;
        private static CancellationTokenSource _cts = Globals.AppCts;

        static async Task Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .WriteTo.File(
                    Path.Combine(_currentPath, "Logs", "venue-log-.txt"),
                    rollingInterval: RollingInterval.Day
                )
                .CreateLogger();

            Venue venue = new Venue(_currentPath);
            await venue.Run(_cts);

            while (!_cts.IsCancellationRequested)
            {
                await Task.Delay(200);
            }
        }
    }
}
