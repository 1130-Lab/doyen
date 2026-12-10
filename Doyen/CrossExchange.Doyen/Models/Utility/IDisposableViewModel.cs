using System;

namespace CrossExchange.Doyen.Models.Utility
{
    internal interface IDisposableViewModel : IDisposable
    {
        Action? OnDisposedEvent { get; set; }
    }

    internal interface IAsyncDisposableViewModel : IAsyncDisposable
    {
        Action? OnDisposedEvent { get; set; }
    }
}
