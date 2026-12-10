using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using CrossExchange.Models;
using CrossExchange.Models.Enums;
using CrossExchange.Models.Interfaces;
using Serilog;

namespace CrossExchange.Websockets
{
  public enum CEWebSocketMessageType
  {
    None,
    OrderBook,
    Trades,
    Ticker,
    Candlesticks,
  }

  public enum CEWebSocketState
  {
    None,
    Disconnected,
    Disconnecting,
    Connecting,
    Connected,
  }

  public class SubscriptionDetails
  {
    public int Id { get; set; }
    public CEWebSocketMessageType Type { get; set; }
    public string SubscriptionName { get; set; } = string.Empty;
    public string Pair { get; set; } = string.Empty;
  }

  public class CEWebSocket : ICEWebSocket, IAsyncDisposable
  {
    public CEExchangeType Exchange =>
        CEConfiguration != null ? CEConfiguration.Name : CEExchangeType.Unknown;
    public string? Name => CEConfiguration?.Name.ToString();
    public string? Alias { get; set; }
    public int RequestTimeoutMs { get; set; } = 500; // Default timeout for requests
    public CEWebSocketState State { get; private set; } = CEWebSocketState.None;
    public bool LargeMessages { get; protected set; }
    public event Action<ICEWebSocket>? OnConnected;
    public event Action<ICEWebSocket>? OnDisconnected;

    public event Action<ICEWebSocket, string>? OnMessageReceived;
    public string WsUrl { get; protected set; } = string.Empty;
    public Dictionary<string, string> ExchangeSymbolMapping { get; } = [];

    protected CEExchange CEConfiguration { get; } = new();

    private ClientWebSocket _ws = new();
    protected CancellationTokenSource _cancellationTokenSource = new();
    private readonly BlockingCollection<string> _messages = [];

    // Add a new property to allow setting custom headers
    public Dictionary<string, string> CustomHeaders { get; set; } = [];

    public virtual async Task ConnectAsync()
    {
      if (State != CEWebSocketState.None && State != CEWebSocketState.Disconnected)
        throw new InvalidOperationException("WebSocket is not in a disconnected state.");
      if (_cancellationTokenSource.IsCancellationRequested)
      {
        _cancellationTokenSource = new CancellationTokenSource();
      }
      if (State == CEWebSocketState.Disconnected)
      {
        _ws = new ClientWebSocket();
      }
      State = CEWebSocketState.Connecting;

      // Add custom headers if any
      if (CustomHeaders != null && CustomHeaders.Count > 0)
      {
        foreach (var header in CustomHeaders)
        {
          // ClientWebSocket only allows certain headers to be set via Options.SetRequestHeader
          _ws.Options.SetRequestHeader(header.Key, header.Value);
        }
      }

      await _ws.ConnectAsync(new Uri(WsUrl), _cancellationTokenSource.Token);
      State = CEWebSocketState.Connected;
      OnConnected?.Invoke(this);
    }

    public async Task StartAsync()
    {
      if (State != CEWebSocketState.Connected)
        throw new InvalidOperationException("WebSocket is not in a connected state.");
      await Task.Factory.StartNew(
          () =>
          {
            _ = Task.Run(MessageProcessor, _cancellationTokenSource!.Token);
            if (LargeMessages)
            {
              _ = Task.Run(ListenLargeMessagesAsync, _cancellationTokenSource!.Token);
            }
            else
            {
              _ = Task.Run(ListenAsync, _cancellationTokenSource!.Token);
            }
          },
          _cancellationTokenSource!.Token
      );
    }

    public virtual string GetSymbolFromGlobal(string symbol)
    {
      throw new NotImplementedException();
    }

    public async Task<WebsocketRequestResult> SendRequestAsync(
        string json,
        CancellationTokenSource? cancellationToken = null
    )
    {
      byte[] bytes = Encoding.UTF8.GetBytes(json);
      if (cancellationToken == null)
      {
        cancellationToken = new CancellationTokenSource(
            TimeSpan.FromMilliseconds(RequestTimeoutMs)
        );
      }
      using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
          _cancellationTokenSource.Token,
          cancellationToken.Token
      );
      try
      {
        await _ws.SendAsync(
            new ArraySegment<byte>(bytes),
            System.Net.WebSockets.WebSocketMessageType.Text,
            true,
            linkedCts.Token
        );
        return new WebsocketRequestResult() { Success = true, Exception = null };
      }
      catch (OperationCanceledException ex)
      {
        Log.Logger.Information("Websocket send request cancelled: {ex}", ex);
        return new WebsocketRequestResult() { Success = false, Exception = ex };
      }
    }

    private async Task ListenAsync()
    {
      try
      {
        byte[] buffer = new byte[short.MaxValue];
        while (
            _ws.State == WebSocketState.Open
            && !_cancellationTokenSource.IsCancellationRequested
        )
        {
          try
          {
            var result = await _ws.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                _cancellationTokenSource!.Token
            );

            if (result.MessageType == System.Net.WebSockets.WebSocketMessageType.Close)
            {
              break;
            }
            _messages.Add(Encoding.UTF8.GetString(buffer, 0, result.Count));
          }
          catch (TaskCanceledException ex)
          {
            Log.Logger.Information(
                "{name} websocket request cancelled by token.",
                Name
            );
          }
          catch (OperationCanceledException ex)
          {
            Log.Logger.Information(
                "{name} websocket request cancelled by request.",
                Name
            );
          }
        }
      }
      finally
      {
        await FinalizeDisconnectInternalAsync();
      }
    }

    private async Task MessageProcessor()
    {
      while (!_cancellationTokenSource.IsCancellationRequested)
      {
        try
        {
          while (_messages.TryTake(out var message, 100, _cancellationTokenSource.Token))
          {
            OnMessageReceived?.Invoke(this, message);
          }
          await Task.Delay(TimeSpan.FromMicroseconds(10));
        }
        catch (TaskCanceledException ex)
        {
          Log.Logger.Information(
              "{name} websocket message processing cancelled by token.",
              Name
          );
        }
        catch (OperationCanceledException ex)
        {
          Log.Logger.Information(
              "{name} websocket message processing cancelled by request.",
              Name
          );
        }
      }
    }

    private async Task ListenLargeMessagesAsync()
    {
      try
      {
        byte[] buffer = new byte[short.MaxValue];
        StringBuilder message = new StringBuilder();
        int openBrackets = 0;
        int offset = 0;
        while (
            _ws.State == WebSocketState.Open
            && !_cancellationTokenSource.IsCancellationRequested
        )
        {
          try
          {
            var result = await _ws.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                _cancellationTokenSource!.Token
            );
            if (result.MessageType == WebSocketMessageType.Text)
            {
              message.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
              for (int i = offset; i < message.Length; i++)
              {
                if (message[i] == '{')
                {
                  openBrackets++;
                }
                else if (message[i] == '}')
                {
                  openBrackets--;
                }
              }
              offset += result.Count;
              if (openBrackets == 0)
              {
                _messages.Add(message.ToString());
                message.Clear();
                offset = 0;
                openBrackets = 0;
              }
            }
            else if (result.MessageType == WebSocketMessageType.Close)
            {
              await _ws.CloseAsync(
                  WebSocketCloseStatus.NormalClosure,
                  string.Empty,
                  _cancellationTokenSource.Token
              );
            }
          }
          catch (TaskCanceledException ex)
          {
            Log.Logger.Information(
                "{name} websocket request cancelled by token.",
                Name
            );
          }
          catch (OperationCanceledException ex)
          {
            Log.Logger.Information(
                "{name} websocket request cancelled by request.",
                Name
            );
          }
        }
      }
      finally
      {
        await FinalizeDisconnectInternalAsync();
      }
    }

    public virtual async Task DisconnectAsync()
    {
      if (State != CEWebSocketState.Connected)
        throw new InvalidOperationException(
            "WebSocket is not in a connected or started state."
        );
      State = CEWebSocketState.Disconnecting;
      await _cancellationTokenSource!.CancelAsync();
    }

    private async Task FinalizeDisconnectInternalAsync()
    {
      try
      {
        if (
            _ws.State == WebSocketState.Open
            || _ws.State == WebSocketState.CloseReceived
            || _ws.State == WebSocketState.CloseSent
        )
        {
          await _ws.CloseAsync(
              WebSocketCloseStatus.NormalClosure,
              "Closing",
              CancellationToken.None
          );
        }
        _ws.Dispose();
      }
      finally
      {
        State = CEWebSocketState.Disconnected;
        OnDisconnected?.Invoke(this);
      }
    }

    public async ValueTask DisposeAsync()
    {
      if (State == CEWebSocketState.Connected || State == CEWebSocketState.Connecting)
      {
        await DisconnectAsync();
      }
    }
  }
}
