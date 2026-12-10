// Copyright 2026 1130 Lab, LLC
// SPDX-License-Identifier: Apache-2.0

using Doyen.Protos.V1;
using Grpc.Core;
using Grpc.Net.Client;

namespace Doyen.SimClient;

/// <summary>
/// Client for the Doyen simulated exchange. Wraps the generated gRPC clients with JWT auth,
/// reconnecting streams and a few convenience calls. The raw clients stay public for anything else.
/// </summary>
public sealed class DoyenSimClient : IDisposable
{
    private readonly GrpcChannel _channel;

    public MarketDataService.MarketDataServiceClient MarketData { get; }
    public TradingService.TradingServiceClient Trading { get; }
    public AccountService.AccountServiceClient Accounts { get; }

    /// <param name="endpoint">e.g. https://sim.doyentrading.com</param>
    /// <param name="accessToken">Returns a current JWT; called per request so it can refresh.</param>
    public DoyenSimClient(Uri endpoint, Func<CancellationToken, Task<string>> accessToken)
    {
        var auth = CallCredentials.FromInterceptor(async (context, metadata) =>
            metadata.Add("authorization", "Bearer " + await accessToken(context.CancellationToken)));

        var insecure = endpoint.Scheme == Uri.UriSchemeHttp; // Local development only.
        _channel = GrpcChannel.ForAddress(endpoint, new GrpcChannelOptions
        {
            Credentials = ChannelCredentials.Create(insecure ? ChannelCredentials.Insecure : ChannelCredentials.SecureSsl, auth),
            UnsafeUseInsecureChannelCallCredentials = insecure,
        });

        MarketData = new MarketDataService.MarketDataServiceClient(_channel);
        Trading = new TradingService.TradingServiceClient(_channel);
        Accounts = new AccountService.AccountServiceClient(_channel);
    }

    // ---- Streams ----

    public AccountEventStream CreateAccountStream(string accountId) =>
        new(accountId, ct => Trading.StreamAccountEvents(new StreamAccountEventsRequest { AccountId = accountId }, cancellationToken: ct));

    public MarketDataStream CreateMarketDataStream(StreamMarketDataRequest request) =>
        new(request, ct => MarketData.StreamMarketData(request, cancellationToken: ct));

    public MarketDataStream CreateMarketDataStream(IEnumerable<string> symbols, params MarketDataChannel[] channels) =>
        CreateMarketDataStream(new StreamMarketDataRequest { Symbols = { symbols }, Channels = { channels } });

    // ---- Orders ----

    /// <summary>Places an order. A client order id is generated when none is given; reuse it to retry safely.</summary>
    public async Task<Order> PlaceOrderAsync(
        string accountId,
        string symbol,
        Side side,
        OrderType type,
        decimal qty,
        decimal? price = null,
        decimal? stopPrice = null,
        TimeInForce timeInForce = TimeInForce.Gtc,
        bool reduceOnly = false,
        string? clientOrderId = null,
        CancellationToken ct = default)
    {
        var request = new PlaceOrderRequest
        {
            AccountId = accountId,
            ClientOrderId = clientOrderId ?? Guid.NewGuid().ToString("N"),
            Symbol = symbol,
            Side = side,
            Type = type,
            TimeInForce = timeInForce,
            Qty = Wire.ToWire(qty),
            Price = Wire.ToWire(price),
            StopPrice = Wire.ToWire(stopPrice),
            ReduceOnly = reduceOnly,
        };
        return await Trading.PlaceOrderAsync(request, cancellationToken: ct);
    }

    public async Task<Order> CancelOrderAsync(string accountId, string orderId, CancellationToken ct = default) =>
        await Trading.CancelOrderAsync(new CancelOrderRequest { AccountId = accountId, OrderId = orderId }, cancellationToken: ct);

    public async Task<IReadOnlyList<Order>> CancelAllOrdersAsync(string accountId, string? symbol = null, CancellationToken ct = default) =>
        (await Trading.CancelAllOrdersAsync(new CancelAllOrdersRequest { AccountId = accountId, Symbol = symbol ?? "" }, cancellationToken: ct)).Canceled;

    public async Task<IReadOnlyList<Order>> GetOpenOrdersAsync(string accountId, string? symbol = null, CancellationToken ct = default) =>
        (await Trading.GetOpenOrdersAsync(new GetOpenOrdersRequest { AccountId = accountId, Symbol = symbol ?? "" }, cancellationToken: ct)).Orders;

    // ---- Accounts ----

    public async Task<IReadOnlyList<AccountState>> ListAccountsAsync(CancellationToken ct = default) =>
        (await Accounts.ListAccountsAsync(new ListAccountsRequest(), cancellationToken: ct)).Accounts;

    public async Task<IReadOnlyList<Position>> GetPositionsAsync(string accountId, CancellationToken ct = default) =>
        (await Accounts.GetPositionsAsync(new GetPositionsRequest { AccountId = accountId }, cancellationToken: ct)).Positions;

    public async Task<ChallengeStatus> GetChallengeStatusAsync(string accountId, CancellationToken ct = default) =>
        await Accounts.GetChallengeStatusAsync(new GetChallengeStatusRequest { AccountId = accountId }, cancellationToken: ct);

    public async Task<IReadOnlyList<Instrument>> ListInstrumentsAsync(CancellationToken ct = default) =>
        (await MarketData.ListInstrumentsAsync(new ListInstrumentsRequest(), cancellationToken: ct)).Instruments;

    public void Dispose() => _channel.Dispose();
}
