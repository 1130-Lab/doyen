using CrossExchange.Models;
using CrossExchange.Models.Interfaces;
using CrossExchange.Stocks.Exchange;
using CrossExchange.Websockets;
using SchwabApiCS;
using Serilog;
using static SchwabApiCS.Streamer;
using static SchwabApiCS.Streamer.AccountActivity;

namespace CrossExchange.Stocks.Websockets
{
    public class SchwabAuthenticatedWebSocket : CEWebSocket, ICEAuthenticatedWebSocket
    {
        public Streamer Streamer;

        public Action<CEOrder>? OrderUpdate { get; set; }
        public Action<CETrade>? TradeUpdate { get; set; }
        public Action<CEAccountBalance>? AccountBalanceUpdate { get; set; }

        private SchwabClient _client;

        public SchwabAuthenticatedWebSocket(CEExchange config, SchwabClient client, Streamer? streamer = null)
        {
            _client = client;
            Streamer = streamer ?? new Streamer(client.Api);
            CEConfiguration.Merge(config);
            WsUrl = "schwabcs-api";
        }

        public async Task RunAsync()
        {
            if (Streamer == null)
            {
                throw new InvalidOperationException("Account streamer is not initialized. Call Initialize() first.");
            }
            while(!Streamer.IsLoggedIn)
            {
                await Task.Delay(100);
            }
            bool success = false;
            int attempts = 0;
            while (!success && attempts < 10)
            {
                try
                {
                    Streamer.AccountActivities.Request(SchwabAccountUpdate);
                    success = true;
                }
                catch (Exception ex)
                {
                    Log.Logger.Error(ex, "Error occurred while starting Schwab Authenticated WebSocket");
                    attempts++;
                    await Task.Delay(100);
                }
            }
            Log.Logger.Information("Starting Schwab Authenticated WebSocket...");
        }

        private async void SchwabAccountUpdate(List<AccountActivity> data)
        {
            await _client.OrdersLock.WaitAsync();
            Log.Logger.Information("Schwab Account Activity Update Received: {Count} activities", data.Count);
            try
            {
                foreach (var activity in data)
                {
                    if (activity.activityObject != null && _client.OrdersTable.TryGetValue(activity.activityObject.SchwabOrderID.ToString(), out var order))
                    {
                        Log.Logger.Information("Schwab Order Update: {Activity} for OrderID: {OrderID}", activity.activity, activity.activityObject.SchwabOrderID);
                        switch (activity.activity)
                        {
                            case "OrderCreated":
                                if(activity.activityObject is OrderCreated oc)
                                {
                                    Log.Logger.Information("Order Created Activity Received for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                    order.Status = Models.Enums.CEOrderStatus.Opening;
                                    OrderUpdate?.Invoke(order);
                                }
                                else
                                {
                                    Log.Logger.Warning("OrderCreated activityObject is not of type OrderCreated for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                }
                                break;
                            case "OrderAccepted":
                                if(activity.activityObject is OrderAccepted oa)
                                {
                                    Log.Logger.Information("Order Accepted Activity Received for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                    order.Status = Models.Enums.CEOrderStatus.Open;
                                    OrderUpdate?.Invoke(order);
                                }
                                else
                                {
                                    Log.Logger.Warning("OrderAccepted activityObject is not of type OrderAccepted for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                }
                                break;
                            case "CancelAccepted":
                                if(activity.activityObject is CancelAccepted ca)
                                {
                                    Log.Logger.Information("Cancel Accepted Activity Received for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                    order.Status = Models.Enums.CEOrderStatus.Cancelling;
                                    OrderUpdate?.Invoke(order);
                                }
                                else
                                {
                                    Log.Logger.Warning("CancelAccepted activityObject is not of type CancelAccepted for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                }
                                break;
                            case "OrderUROutCompleted":
                                if(activity.activityObject is OrderUROutCompleted ouc)
                                {
                                    Log.Logger.Information("OrderUROutCompleted Activity Received for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                    order.Status = Models.Enums.CEOrderStatus.Cancelled;
                                    OrderUpdate?.Invoke(order);
                                }
                                else
                                {
                                    Log.Logger.Warning("OrderUROutCompleted activityObject is not of type OrderUROutCompleted for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                }
                                break;
                            case "OrderFillCompleted":
                                if(activity.activityObject is OrderFillCompleted of)
                                {
                                    Log.Logger.Information("Order Fill Completed Activity Received for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                    order.SizeFilled = of.BaseEvent.OrderFillCompletedEventOrderLegQuantityInfo.QuantityInfo.CumulativeQuantity;
                                    order.FillPrice = of.BaseEvent.OrderFillCompletedEventOrderLegQuantityInfo.QuantityInfo.AveragePrice;
                                    if(of.BaseEvent.OrderFillCompletedEventOrderLegQuantityInfo.QuantityInfo.CumulativeQuantity < (int)order.Size)
                                    {
                                        order.Status = Models.Enums.CEOrderStatus.PartiallyFilled;
                                    }
                                    else
                                    {
                                        order.Status = Models.Enums.CEOrderStatus.Filled;
                                    }
                                    OrderUpdate?.Invoke(order);
                                }
                                else
                                {
                                    Log.Logger.Warning("OrderFillCompleted activityObject is not of type OrderFillCompleted for OrderID: {OrderID}", activity.activityObject.SchwabOrderID);
                                }
                                break;
                        }
                    }
                }
            }
            finally
            {
                _client.OrdersLock.Release();
            }
        }

        public async Task<string> GetAuthenticationKeyAsync()
        {
            // If Schwab requires a token, retrieve it from CEConfiguration or a token provider
            // For now, assume OAuth Bearer token in CEConfiguration.PrivateAPIKey
            if (string.IsNullOrEmpty(CEConfiguration?.PrivateAPIKey))
                throw new InvalidOperationException("Schwab API token is missing.");
            CustomHeaders["Authorization"] = $"Bearer {CEConfiguration.PrivateAPIKey}";
            return await Task.FromResult(CEConfiguration.PrivateAPIKey);
        }
    }
}
