/* Copyright (C) 1130 Lab, LLC. - All Rights Reserved
 * This source code is protected under international copyright law.  All rights reserved and protected by the copyright holders.
 * This file is confidential and only available to authorized individuals with the permission of the copyright holders.
 * If you encounter this file and do not have permission, please contact the copyright holders and delete this file.
 */
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Drasil.VenueSharp.Models;
using Serilog;

namespace Drasil.VenueSharp
{
    internal class Venue : IAsyncDisposable
    {
        private readonly DrasilAccount _account;
        private readonly DrasilExchange _exchange;
        private readonly OrderRouter _orderRouter;
        private readonly DataPublisher _dataPublisher;

        public Venue(string currentPath)
        {
            // exchange-config.dev.json is gitignored (holds real keys); fall back to the template.
            string exchangeConfigPath = Path.Combine(currentPath, "Config", "exchange-config.json");
#if DEBUG
            string devConfigPath = Path.Combine(currentPath, "Config", "exchange-config.dev.json");
            if (File.Exists(devConfigPath))
            {
                exchangeConfigPath = devConfigPath;
            }
#endif
            string exchangeConfigJson = File.ReadAllText(exchangeConfigPath);
            _account =
                JsonSerializer.Deserialize<DrasilAccount>(exchangeConfigJson)
                ?? throw new InvalidDataException($"Could not load {exchangeConfigJson}");

            string socketConfigJson = File.ReadAllText(
                Path.Combine(currentPath, "Config", "socket-config.json")
            );
            var socketConfig =
                JsonSerializer.Deserialize<SocketConfig>(socketConfigJson)
                ?? throw new InvalidDataException($"Could not load {socketConfigJson}");

            _exchange = DrasilAccount.CreateExchange(_account);

            _dataPublisher = InitializeDataPublisher(socketConfig, _exchange);
            _orderRouter = InitializeOrderRouter(socketConfig, _exchange);
        }

        public async ValueTask DisposeAsync()
        {
            await _exchange.DisposeAsync();
            await _dataPublisher.StopAsync();
            await _orderRouter.StopAsync();
        }

        public async Task Run(CancellationTokenSource cts)
        {
            cts.Token.Register(async () => await DisposeAsync());

            _dataPublisher.Start();
            _orderRouter.Start();

            await _exchange.InitializeNew(_account);
        }

        private DataPublisher InitializeDataPublisher(
            SocketConfig socketConfig,
            DrasilExchange exchange
        )
        {
            if (
                socketConfig.DataPublisherAddress != null
                && socketConfig.DataPublisherPort != 0
                && socketConfig.DataRouterAddress != null
                && socketConfig.DataRouterPort != 0
            )
            {
                return new DataPublisher(
                    socketConfig.DataPublisherAddress,
                    socketConfig.DataPublisherPort,
                    socketConfig.DataRouterAddress,
                    socketConfig.DataRouterPort,
                    exchange
                );
            }
            throw new InvalidDataException(
                "Data Publisher configuration is invalid. Please check the socket-config.json file."
            );
        }

        private OrderRouter InitializeOrderRouter(
            SocketConfig socketConfig,
            DrasilExchange exchange
        )
        {
            if (
                socketConfig.OrderPublisherAddress != null
                && socketConfig.OrderPublisherPort != 0
                && socketConfig.OrderRouterAddress != null
                && socketConfig.OrderRouterPort != 0
            )
            {
                return new OrderRouter(
                    socketConfig.OrderRouterAddress,
                    socketConfig.OrderRouterPort,
                    socketConfig.OrderPublisherAddress,
                    socketConfig.OrderPublisherPort,
                    exchange
                );
            }

            throw new InvalidDataException(
                "Order Router configuration is invalid. Please check the socket-config.json file."
            );
        }
    }
}
