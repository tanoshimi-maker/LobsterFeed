using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LobsterFeed.Core;
using LobsterFeed.Engine;
using LobsterFeed.Intelligence;

namespace LobsterFeed.RealTime
{
    public class RealTimeAnalyzer
    {
        private readonly ChanEngine _engine;
        private readonly AIFeedPreparer _feedPreparer;
        private readonly List<KLine> _kLines;
        private readonly object _lockObject = new object();
        private EngineResult? _lastResult;
        private DateTime _lastAnalysisTime;
        private string _symbol = "ETH";

        public string Symbol
        {
            get => _symbol;
            set => _symbol = value;
        }

        public event EventHandler<RealTimeAnalysisResult>? OnAnalysisCompleted;
        public event EventHandler<string>? OnAIFeedReady;

        public RealTimeAnalyzer()
        {
            _engine = new ChanEngine();
            _feedPreparer = new AIFeedPreparer();
            _kLines = new List<KLine>();
        }

        public void AddKLine(KLine kLine)
        {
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

                if (_kLines.Count > 500)
                {
                    _kLines.RemoveAt(0);
                }
            }

            Analyze();
        }

        public void AddKLines(List<KLine> kLines)
        {
            lock (_lockObject)
            {
                foreach (var kLine in kLines)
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

                while (_kLines.Count > 500)
                {
                    _kLines.RemoveAt(0);
                }
            }

            Analyze();
        }

        private void Analyze()
        {
            List<KLine> kLinesCopy;
            lock (_lockObject)
            {
                kLinesCopy = new List<KLine>(_kLines);
            }

            if (kLinesCopy.Count < 10) return;

            try
            {
                var result = _engine.Analyze(kLinesCopy);
                _lastResult = result;
                _lastAnalysisTime = DateTime.UtcNow;

                var aiFeed = _feedPreparer.PrepareAIFeed(result, _symbol);

                var lastKLine = kLinesCopy.LastOrDefault();
                var lastStroke = result.Strokes.LastOrDefault();
                var lastSignal = result.Signals.LastOrDefault();

                var realTimeResult = new RealTimeAnalysisResult
                {
                    Timestamp = _lastAnalysisTime,
                    KLineCount = kLinesCopy.Count,
                    LatestPrice = lastKLine?.Close ?? 0,
                    LatestStroke = lastStroke,
                    LatestSignal = lastSignal,
                    MacdDivergence = result.MACDDivergence,
                    Rsi = result.RSI,
                    AIFeed = aiFeed
                };

                OnAnalysisCompleted?.Invoke(this, realTimeResult);
                OnAIFeedReady?.Invoke(this, aiFeed);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Analysis error: {ex.Message}");
            }
        }

        public EngineResult? GetLastResult()
        {
            return _lastResult;
        }

        public DateTime GetLastAnalysisTime()
        {
            return _lastAnalysisTime;
        }

        public void Clear()
        {
            lock (_lockObject)
            {
                _kLines.Clear();
            }
            _lastResult = null;
        }
    }

    public class RealTimeAnalysisResult
    {
        public DateTime Timestamp { get; set; }
        public int KLineCount { get; set; }
        public decimal LatestPrice { get; set; }
        public Stroke? LatestStroke { get; set; }
        public (int Index, SignalType Type, decimal Price)? LatestSignal { get; set; }
        public decimal MacdDivergence { get; set; }
        public decimal Rsi { get; set; }
        public string AIFeed { get; set; } = string.Empty;
    }
}
