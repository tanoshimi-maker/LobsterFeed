using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using LobsterFeed.Core;

namespace LobsterFeed.DataFeed
{
    public class WebSocketDataFeed
    {
        private ClientWebSocket? _webSocket;
        private CancellationTokenSource? _cancellationTokenSource;
        private readonly string _symbol;
        private readonly string _timeframe;
        private readonly List<KLine> _kLines;
        private readonly object _lockObject = new object();

        public event EventHandler<KLine>? OnNewKLine;
        public event EventHandler<List<KLine>>? OnKLinesUpdated;

        public WebSocketDataFeed(string symbol, string timeframe)
        {
            _symbol = symbol;
            _timeframe = timeframe;
            _kLines = new List<KLine>();
        }

        public async Task ConnectAsync(string url)
        {
            _webSocket = new ClientWebSocket();
            _cancellationTokenSource = new CancellationTokenSource();

            await _webSocket.ConnectAsync(new Uri(url), _cancellationTokenSource.Token);

            var subscribeMessage = new
            {
                method = "SUBSCRIBE",
                @params = new[] { $"{_symbol.ToLower()}@kline_{_timeframe}" },
                id = 1
            };

            var messageBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(subscribeMessage));
            await _webSocket.SendAsync(
                new ArraySegment<byte>(messageBytes),
                WebSocketMessageType.Text,
                true,
                _cancellationTokenSource.Token);

            _ = ReceiveLoopAsync();
        }

        public async Task DisconnectAsync()
        {
            _cancellationTokenSource?.Cancel();
            if (_webSocket != null && _webSocket.State == WebSocketState.Open)
            {
                await _webSocket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Disconnecting",
                    CancellationToken.None);
            }
            _webSocket?.Dispose();
        }

        private async Task ReceiveLoopAsync()
        {
            var buffer = new byte[4096];

            while (_cancellationTokenSource != null && !_cancellationTokenSource.Token.IsCancellationRequested)
            {
                try
                {
                    if (_webSocket == null) break;

                    var result = await _webSocket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        _cancellationTokenSource.Token);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        break;
                    }

                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    ProcessMessage(message);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"WebSocket error: {ex.Message}");
                    break;
                }
            }
        }

        private void ProcessMessage(string message)
        {
            try
            {
                var data = JsonSerializer.Deserialize<BinanceKLineMessage>(message);
                if (data?.k != null)
                {
                    var kLine = new KLine
                    {
                        Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(data.k.t).DateTime,
                        Open = decimal.Parse(data.k.o),
                        High = decimal.Parse(data.k.h),
                        Low = decimal.Parse(data.k.l),
                        Close = decimal.Parse(data.k.c),
                        Volume = decimal.Parse(data.k.v),
                        IsIncluded = false
                    };

                    lock (_lockObject)
                    {
                        var existingIndex = _kLines.FindIndex(k => k.Timestamp == kLine.Timestamp);
                        if (existingIndex >= 0)
                        {
                            _kLines[existingIndex] = kLine;
                        }
                        else
                        {
                            _kLines.Add(kLine);
                        }
                    }

                    OnNewKLine?.Invoke(this, kLine);
                    OnKLinesUpdated?.Invoke(this, GetKLines());
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing message: {ex.Message}");
            }
        }

        public List<KLine> GetKLines()
        {
            lock (_lockObject)
            {
                return new List<KLine>(_kLines);
            }
        }

        public void ClearKLines()
        {
            lock (_lockObject)
            {
                _kLines.Clear();
            }
        }
    }

    public class BinanceKLineMessage
    {
        public string e { get; set; } = string.Empty;
        public long E { get; set; }
        public string s { get; set; } = string.Empty;
        public KLineData? k { get; set; }
    }

    public class KLineData
    {
        public long t { get; set; }
        public long T { get; set; }
        public string s { get; set; } = string.Empty;
        public string i { get; set; } = string.Empty;
        public long f { get; set; }
        public long L { get; set; }
        public string o { get; set; } = string.Empty;
        public string c { get; set; } = string.Empty;
        public string h { get; set; } = string.Empty;
        public string l { get; set; } = string.Empty;
        public string v { get; set; } = string.Empty;
        public long n { get; set; }
        public bool x { get; set; }
        public string q { get; set; } = string.Empty;
        public string V { get; set; } = string.Empty;
        public string Q { get; set; } = string.Empty;
        public string B { get; set; } = string.Empty;
    }
}
