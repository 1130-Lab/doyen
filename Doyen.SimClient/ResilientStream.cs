// Copyright 2026 1130 Lab, LLC
// SPDX-License-Identifier: Apache-2.0

using Grpc.Core;

namespace Doyen.SimClient;

/// <summary>
/// Keeps a server-streaming call alive: reconnects with exponential backoff when the call
/// fails or ends, or when the handler asks for a resync by returning false.
/// </summary>
public sealed class ResilientStream<TEvent>
{
    private readonly Func<CancellationToken, AsyncServerStreamingCall<TEvent>> _open;
    private readonly Func<TEvent, bool> _handle;
    private readonly Action? _onReconnecting;

    public TimeSpan MinBackoff { get; init; } = TimeSpan.FromMilliseconds(500);
    public TimeSpan MaxBackoff { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Raised with true after the first message of each connection, false when it drops.</summary>
    public event Action<bool>? ConnectionChanged;

    /// <summary>Raised when a connection attempt or an open stream fails.</summary>
    public event Action<Exception>? Error;

    /// <param name="open">Starts a new call.</param>
    /// <param name="handle">Processes one message; return false to drop the call and resubscribe.</param>
    /// <param name="onReconnecting">Called before every new attempt, e.g. to reset sequence tracking.</param>
    public ResilientStream(
        Func<CancellationToken, AsyncServerStreamingCall<TEvent>> open,
        Func<TEvent, bool> handle,
        Action? onReconnecting = null)
    {
        _open = open;
        _handle = handle;
        _onReconnecting = onReconnecting;
    }

    /// <summary>Runs until <paramref name="ct"/> is canceled.</summary>
    public async Task RunAsync(CancellationToken ct)
    {
        var backoff = MinBackoff;
        while (!ct.IsCancellationRequested)
        {
            _onReconnecting?.Invoke();
            var connected = false;
            try
            {
                using var call = _open(ct);
                await foreach (var message in call.ResponseStream.ReadAllAsync(ct))
                {
                    if (!connected)
                    {
                        connected = true;
                        backoff = MinBackoff;
                        ConnectionChanged?.Invoke(true);
                    }
                    if (!_handle(message))
                        break; // Resync requested; reconnect immediately.
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled && ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                Error?.Invoke(ex);
            }

            if (connected)
            {
                ConnectionChanged?.Invoke(false);
                continue; // Was healthy; retry right away.
            }

            try
            {
                await Task.Delay(backoff, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            backoff = TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks));
        }
    }
}
