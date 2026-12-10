// Copyright 2026 1130 Lab, LLC
// SPDX-License-Identifier: Apache-2.0

using Doyen.Protos.V1;
using Grpc.Core;

namespace Doyen.SimClient;

/// <summary>
/// Live order, fill, position, balance and challenge events for one account.
/// Every (re)connect begins with <see cref="Snapshot"/>; replace local state when it arrives.
/// A sequence gap forces a reconnect, which delivers a fresh snapshot.
/// </summary>
public sealed class AccountEventStream
{
    private readonly ResilientStream<AccountEvent> _stream;
    private ulong? _lastSequence;

    public string AccountId { get; }

    public event Action<AccountSnapshot>? Snapshot;
    public event Action<Order>? OrderUpdated;
    public event Action<Fill>? Filled;
    public event Action<Position>? PositionUpdated;
    public event Action<AccountState>? AccountUpdated;
    public event Action<FundingPayment>? Funding;
    public event Action<ChallengeStatus>? ChallengeUpdated;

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

    internal AccountEventStream(string accountId, Func<CancellationToken, AsyncServerStreamingCall<AccountEvent>> open)
    {
        AccountId = accountId;
        _stream = new ResilientStream<AccountEvent>(open, Handle, () => _lastSequence = null);
    }

    public Task RunAsync(CancellationToken ct) => _stream.RunAsync(ct);

    private bool Handle(AccountEvent e)
    {
        if (_lastSequence is null)
        {
            if (e.EventCase != AccountEvent.EventOneofCase.Snapshot)
                return false; // Protocol requires a snapshot first.
        }
        else if (e.Sequence != _lastSequence + 1)
        {
            return false; // Gap; resync.
        }
        _lastSequence = e.Sequence;

        switch (e.EventCase)
        {
            case AccountEvent.EventOneofCase.Snapshot: Snapshot?.Invoke(e.Snapshot); break;
            case AccountEvent.EventOneofCase.Order: OrderUpdated?.Invoke(e.Order); break;
            case AccountEvent.EventOneofCase.Fill: Filled?.Invoke(e.Fill); break;
            case AccountEvent.EventOneofCase.Position: PositionUpdated?.Invoke(e.Position); break;
            case AccountEvent.EventOneofCase.Account: AccountUpdated?.Invoke(e.Account); break;
            case AccountEvent.EventOneofCase.Funding: Funding?.Invoke(e.Funding); break;
            case AccountEvent.EventOneofCase.Challenge: ChallengeUpdated?.Invoke(e.Challenge); break;
        }
        return true;
    }
}
