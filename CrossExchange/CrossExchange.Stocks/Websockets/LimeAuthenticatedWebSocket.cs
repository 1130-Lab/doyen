using System.Text.Json;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Exchange;
using CrossExchange.Stocks.Json;
using CrossExchange.Websockets;
using Serilog;

namespace CrossExchange.Stocks.Websockets
{
    public class LimeAuthenticatedWebSocket : CEWebSocket, ICEAuthenticatedWebSocket
    {
        public Action<CEOrder>? OrderUpdate { get; set; }
        public Action<CETrade>? TradeUpdate { get; set; }
        public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

        private LimeClient? _client;
        private string? _accountNumber;
        private bool _isAuthenticated = false;

        public LimeAuthenticatedWebSocket() { }

        public LimeAuthenticatedWebSocket(CEExchange config, LimeClient client)
        {
            CEConfiguration.Merge(config);
            _client = client;
            _accountNumber =
                client
                    .GetType()
                    .GetField(
                        "_accountNumber",
                        System.Reflection.BindingFlags.NonPublic
                            | System.Reflection.BindingFlags.Instance
                    )
                    ?.GetValue(client) as string;
        }

        public void SetClient(LimeClient client)
        {
            _client = client;
            _accountNumber =
                client
                    .GetType()
                    .GetField(
                        "_accountNumber",
                        System.Reflection.BindingFlags.NonPublic
                            | System.Reflection.BindingFlags.Instance
                    )
                    ?.GetValue(client) as string;
        }

        public async Task RunAsync()
        {
            if (_client == null)
            {
                throw new InvalidOperationException(
                    "LimeClient not set. Call SetClient() first or pass client in constructor."
                );
            }

            if (string.IsNullOrEmpty(_accountNumber))
            {
                throw new InvalidOperationException(
                    "Account number not set. Call LimeClient.SetAccount() first."
                );
            }

            // Get authentication token
            string token = await GetAuthenticationKeyAsync();

            // Set websocket URL - this is a placeholder, actual URL should come from Lime documentation
            WsUrl = "wss://stream.lime.co/v1/streaming";

            // Add Bearer token to headers
            CustomHeaders["Authorization"] = $"Bearer {token}";

            OnMessageReceived += LimeWebSocket_OnMessageReceived;

            await ConnectAsync();
            await StartAsync();

            // Send authentication message
            await AuthenticateAsync(token);

            // Subscribe to account channels
            await SubscribeToChannelsAsync();

            // Start heartbeat
            _ = StartHeartbeatAsync();

            Log.Information(
                "Lime: Authenticated websocket started for account {Account}",
                _accountNumber
            );
        }

        private async Task AuthenticateAsync(string token)
        {
            var authRequest = new LimeAuthRequest { Action = "authenticate", Token = token };

            string json = JsonSerializer.Serialize(authRequest);
            var result = await SendRequestAsync(json);

            if (!result.Success)
            {
                throw new InvalidOperationException(
                    $"Failed to authenticate websocket: {result.Exception?.Message}"
                );
            }

            // Wait a bit for authentication response
            await Task.Delay(500);
        }

        private async Task SubscribeToChannelsAsync()
        {
            // Subscribe to order updates
            await SubscribeToChannel("orders");

            // Subscribe to trade updates
            await SubscribeToChannel("trades");

            // Subscribe to position updates
            await SubscribeToChannel("positions");

            // Subscribe to balance updates
            await SubscribeToChannel("balance");

            Log.Information("Lime: Subscribed to all account channels");
        }

        private async Task SubscribeToChannel(string channel)
        {
            var subscribeRequest = new LimeSubscribeRequest
            {
                Action = "subscribe",
                Channel = channel,
                AccountNumber = _accountNumber,
            };

            string json = JsonSerializer.Serialize(subscribeRequest);
            await SendRequestAsync(json);
            await Task.Delay(100); // Small delay between subscriptions
        }

        private void LimeWebSocket_OnMessageReceived(ICEWebSocket arg1, string text)
        {
            if (_cancellationTokenSource.IsCancellationRequested)
            {
                OnMessageReceived -= LimeWebSocket_OnMessageReceived;
                return;
            }

            try
            {
                // Parse base message to determine type
                var baseMessage = JsonSerializer.Deserialize<LimeWebSocketMessage>(text);
                if (baseMessage == null)
                {
                    Log.Debug("Lime WS: Received null message");
                    return;
                }

                switch (baseMessage.Type?.ToLowerInvariant())
                {
                    case "order":
                    case "order_update":
                        var orderMessage = JsonSerializer.Deserialize<LimeOrderUpdateMessage>(text);
                        if (orderMessage != null)
                            ProcessOrderMessage(orderMessage);
                        break;

                    case "trade":
                    case "trade_update":
                    case "execution":
                        var tradeMessage = JsonSerializer.Deserialize<LimeTradeUpdateMessage>(text);
                        if (tradeMessage != null)
                            ProcessTradeMessage(tradeMessage);
                        break;

                    case "balance":
                    case "balance_update":
                        var balanceMessage = JsonSerializer.Deserialize<LimeBalanceUpdateMessage>(
                            text
                        );
                        if (balanceMessage != null)
                            ProcessBalanceMessage(balanceMessage);
                        break;

                    case "position":
                    case "position_update":
                        var positionMessage = JsonSerializer.Deserialize<LimePositionUpdateMessage>(
                            text
                        );
                        if (positionMessage != null)
                            ProcessPositionMessage(positionMessage);
                        break;

                    case "heartbeat":
                    case "ping":
                        Log.Debug("Lime WS: Heartbeat received");
                        break;

                    case "authenticated":
                    case "auth_success":
                        _isAuthenticated = true;
                        Log.Information("Lime WS: Authentication successful");
                        break;

                    case "subscribed":
                        Log.Information("Lime WS: Channel subscription confirmed");
                        break;

                    case "error":
                        var response = JsonSerializer.Deserialize<LimeWebSocketResponse>(text);
                        Log.Error("Lime WS Error: {Message}", response?.Message ?? text);
                        break;

                    default:
                        Log.Debug(
                            "Lime WS: Unknown message type: {Type} - {Message}",
                            baseMessage.Type,
                            text
                        );
                        break;
                }
            }
            catch (JsonException ex)
            {
                Log.Error(ex, "Lime WS: Failed to parse message: {Message}", text);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lime WS: Error processing message");
            }
        }

        private void ProcessOrderMessage(LimeOrderUpdateMessage orderMessage)
        {
            var ceOrder = new CEOrder
            {
                Exchange = CEExchangeType.Lime,
                OrderId = orderMessage.OrderId,
                ClientOrderId = orderMessage.ClientOrderId,
                Symbol = orderMessage.Symbol,
                Side =
                    orderMessage.Side?.ToLowerInvariant() == "buy"
                        ? CEOrderSide.BuyOpen
                        : CEOrderSide.SellClose,
                Price = orderMessage.Price ?? 0,
                FillPrice = orderMessage.AveragePrice ?? 0,
                Size = orderMessage.Quantity,
                SizeFilled = orderMessage.FilledQuantity,
                TimeStamp = orderMessage.CreatedAt,
                Status = MapOrderStatus(orderMessage.Status),
                Type =
                    orderMessage.OrderType?.ToLowerInvariant() == "limit"
                        ? CEOrderType.Limit
                        : CEOrderType.Market,
            };

            // Update client's order table if available
            if (_client != null)
            {
                _client.OrdersTable[orderMessage.OrderId] = ceOrder;
            }

            Log.Information(
                "Lime WS: Order update - {OrderId} {Symbol} {Status} {Filled}/{Size}",
                orderMessage.OrderId,
                orderMessage.Symbol,
                orderMessage.Status,
                orderMessage.FilledQuantity,
                orderMessage.Quantity
            );

            OrderUpdate?.Invoke(ceOrder);
        }

        private void ProcessTradeMessage(LimeTradeUpdateMessage tradeMessage)
        {
            var ceTrade = new CETrade
            {
                Exchange = CEExchangeType.Lime,
                OrderId = tradeMessage.OrderId,
                Symbol = tradeMessage.Symbol,
                Price = tradeMessage.Price,
                Size = tradeMessage.Quantity,
                Side =
                    tradeMessage.Side?.ToLowerInvariant() == "buy"
                        ? CETradeSide.Buy
                        : CETradeSide.Sell,
                Timestamp = tradeMessage.ExecutionTime,
                ReceivedTimestamp = DateTime.UtcNow,
            };

            Log.Information(
                "Lime WS: Trade execution - {TradeId} {Symbol} {Side} {Quantity}@{Price}",
                tradeMessage.TradeId,
                tradeMessage.Symbol,
                tradeMessage.Side,
                tradeMessage.Quantity,
                tradeMessage.Price
            );

            TradeUpdate?.Invoke(ceTrade);
        }

        private void ProcessBalanceMessage(LimeBalanceUpdateMessage balanceMessage)
        {
            var ceBalance = new CEAccountBalance
            {
                Timestamp = DateTime.UtcNow,
                Exchange = CEExchangeType.Lime,
                Balances = new Dictionary<string, CEAssetBalance>
                {
                    ["USD"] = new CEAssetBalance
                    {
                        Available = balanceMessage.CashBalance,
                        Locked = 0, // Lime doesn't provide locked balance in this message
                    },
                    ["BuyingPower"] = new CEAssetBalance
                    {
                        Available = balanceMessage.BuyingPower,
                        Locked = 0,
                    },
                    ["Equity"] = new CEAssetBalance
                    {
                        Available = balanceMessage.Equity,
                        Locked = 0,
                    },
                },
            };

            Log.Information(
                "Lime WS: Balance update - Cash: {Cash}, BuyingPower: {BP}, Equity: {Equity}",
                balanceMessage.CashBalance,
                balanceMessage.BuyingPower,
                balanceMessage.Equity
            );

            AccountBalanceUpdate?.Invoke(ceBalance);
        }

        private void ProcessPositionMessage(LimePositionUpdateMessage positionMessage)
        {
            Log.Information(
                "Lime WS: Position update - {Symbol} {Quantity}@{AvgPrice} PnL: {PnL}",
                positionMessage.Symbol,
                positionMessage.Quantity,
                positionMessage.AveragePrice,
                positionMessage.UnrealizedPnl
            );

            // Position updates could trigger balance updates if needed
            // For now, just log them
        }

        private CEOrderStatus MapOrderStatus(string status)
        {
            return status?.ToUpperInvariant() switch
            {
                "PENDING" => CEOrderStatus.Opening,
                "ACTIVE" => CEOrderStatus.Open,
                "WORKING" => CEOrderStatus.Open,
                "FILLED" => CEOrderStatus.Filled,
                "PARTIALLY_FILLED" => CEOrderStatus.PartiallyFilled,
                "PARTIAL_FILL" => CEOrderStatus.PartiallyFilled,
                "CANCELED" => CEOrderStatus.Cancelled,
                "CANCELLED" => CEOrderStatus.Cancelled,
                "REJECTED" => CEOrderStatus.Rejected,
                "EXPIRED" => CEOrderStatus.Expired,
                _ => CEOrderStatus.Unknown,
            };
        }

        private async Task StartHeartbeatAsync()
        {
            var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
            try
            {
                while (await timer.WaitForNextTickAsync(_cancellationTokenSource.Token))
                {
                    await SendHeartbeatAsync();
                }
            }
            catch (OperationCanceledException)
            {
                Log.Debug("Lime WS: Heartbeat cancelled");
            }
        }

        private async Task SendHeartbeatAsync()
        {
            try
            {
                var heartbeat = new { action = "ping", timestamp = DateTime.UtcNow };
                string json = JsonSerializer.Serialize(heartbeat);
                await SendRequestAsync(json);
                Log.Debug("Lime WS: Heartbeat sent");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lime WS: Failed to send heartbeat");
            }
        }

        public async Task<string> GetAuthenticationKeyAsync()
        {
            if (CEConfiguration == null || string.IsNullOrEmpty(CEConfiguration.PublicAPIKey))
            {
                throw new InvalidOperationException("Lime API token is missing in configuration");
            }

            // Return the Bearer token from configuration
            return CEConfiguration.PublicAPIKey;
        }

        public override string GetSymbolFromGlobal(string symbol)
        {
            return symbol.ToUpperInvariant();
        }

        public override async Task DisconnectAsync()
        {
            try
            {
                // Unsubscribe from channels before disconnecting
                if (_isAuthenticated)
                {
                    var unsubscribeRequest = new
                    {
                        action = "unsubscribe",
                        account_number = _accountNumber,
                    };
                    string json = JsonSerializer.Serialize(unsubscribeRequest);
                    await SendRequestAsync(json);
                    await Task.Delay(200);
                }

                OnMessageReceived -= LimeWebSocket_OnMessageReceived;
                await base.DisconnectAsync();

                Log.Information("Lime WS: Disconnected");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Lime WS: Error during disconnect");
            }
        }
    }
}
