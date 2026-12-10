/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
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
