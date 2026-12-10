// Copyright 2026 1130 Lab, LLC
// SPDX-License-Identifier: Apache-2.0

using Doyen.Protos.V1;
using Grpc.Core;

namespace Doyen.SimClient;

/// <summary>
/// Market data for a fixed subscription. To change symbols or channels, cancel
/// <see cref="RunAsync"/> and start a new stream; the server holds no per-client subscription state.
/// </summary>
public sealed class MarketDataStream
{
    private readonly ResilientStream<MarketDataEvent> _stream;

    public StreamMarketDataRequest Request { get; }

    public event Action<BookTicker>? BookTicker;
    public event Action<OrderBook>? OrderBook;
    public event Action<Trade>? Trade;
    public event Action<MarkPrice>? MarkPrice;
    public event Action<Candle>? Candle;

    public event Action<bool>? ConnectionChanged
    {
        add => _stream.ConnectionChanged += value;
        remove => _stream.ConnectionChanged -= value;
    }

    public event Action<Exception>? Error
    {
        add => _stream.Error += value;
        remove => _stream.Error -= value;
    }

    internal MarketDataStream(StreamMarketDataRequest request, Func<CancellationToken, AsyncServerStreamingCall<MarketDataEvent>> open)
    {
        Request = request;
        _stream = new ResilientStream<MarketDataEvent>(open, Handle);
    }

    public Task RunAsync(CancellationToken ct) => _stream.RunAsync(ct);

    private bool Handle(MarketDataEvent e)
    {
        switch (e.EventCase)
        {
            case MarketDataEvent.EventOneofCase.BookTicker: BookTicker?.Invoke(e.BookTicker); break;
            case MarketDataEvent.EventOneofCase.OrderBook: OrderBook?.Invoke(e.OrderBook); break;
            case MarketDataEvent.EventOneofCase.Trade: Trade?.Invoke(e.Trade); break;
            case MarketDataEvent.EventOneofCase.MarkPrice: MarkPrice?.Invoke(e.MarkPrice); break;
            case MarketDataEvent.EventOneofCase.Candle: Candle?.Invoke(e.Candle); break;
        }
        return true;
    }
}
