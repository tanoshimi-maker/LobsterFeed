using System;
using System.Collections.Generic;
using System.Linq;
using LobsterFeed.Core;
using LobsterFeed.Engine;

namespace LobsterFeed.Intelligence
{
    public class AIFeedPreparer
    {
        public string PrepareAIFeed(EngineResult engineResult, string symbol)
        {
            var feed = new AIFeed {
                Timestamp = DateTime.UtcNow,
                Symbol = symbol,
                OriginalKLineCount = engineResult.OriginalKLines.Count,
                ProcessedKLineCount = engineResult.ProcessedKLines.Count,
                FractalCount = engineResult.Fractals.Count,
                StrokeCount = engineResult.Strokes.Count,
                ZhongShuCount = engineResult.ZhongShus.Count,
                SignalCount = engineResult.Signals.Count,
                MacdDivergence = engineResult.MACDDivergence,
                Rsi = engineResult.RSI,
                Strokes = new List<StrokeFeed>(),
                Signals = new List<SignalFeed>()
            };

            foreach (var stroke in engineResult.Strokes)
            {
                var strokeFeed = new StrokeFeed {
                    Id = stroke.Id,
                    IsUp = stroke.IsUp,
                    StartTime = stroke.StartTime,
                    EndTime = stroke.EndTime,
                    StartPrice = stroke.StartPrice,
                    EndPrice = stroke.EndPrice,
                    Slope = stroke.Slope,
                    KLineCount = stroke.KLineCount,
                    Dynamics = null
                };

                if (stroke.Dynamics != null)
                {
                    strokeFeed.Dynamics = new StrokeDynamicsFeed {
                        AbsoluteEnergy = stroke.Dynamics.AbsoluteEnergy,
                        NetEnergy = stroke.Dynamics.NetEnergy,
                        EnergyDensity = stroke.Dynamics.EnergyDensity,
                        AreaRatio = stroke.Dynamics.AreaRatio,
                        PeakDecay = stroke.Dynamics.PeakDecay,
                        ZeroCrossStatus = stroke.Dynamics.ZeroCrossStatus,
                        StartRsi = stroke.Dynamics.StartRsi,
                        EndRsi = stroke.Dynamics.EndRsi,
                        RsiDivergenceGrade = stroke.Dynamics.RsiDivergenceGrade,
                        DurationInExtreme = stroke.Dynamics.DurationInExtreme
                    };
                }

                feed.Strokes.Add(strokeFeed);
            }

            foreach (var signal in engineResult.Signals)
            {
                var signalFeed = new SignalFeed {
                    Index = signal.Index,
                    Type = signal.Type.ToString(),
                    Price = signal.Price
                };

                feed.Signals.Add(signalFeed);
            }

            return System.Text.Json.JsonSerializer.Serialize(feed, new System.Text.Json.JsonSerializerOptions {
                WriteIndented = true
            });
        }
    }

    public class AIFeed
    {
        public DateTime Timestamp { get; set; }
        public string Symbol { get; set; } = "ETH";
        public int OriginalKLineCount { get; set; }
        public int ProcessedKLineCount { get; set; }
        public int FractalCount { get; set; }
        public int StrokeCount { get; set; }
        public int ZhongShuCount { get; set; }
        public int SignalCount { get; set; }
        public decimal MacdDivergence { get; set; }
        public decimal Rsi { get; set; }
        public List<StrokeFeed> Strokes { get; set; } = new List<StrokeFeed>();
        public List<SignalFeed> Signals { get; set; } = new List<SignalFeed>();
    }

    public class StrokeFeed
    {
        public int Id { get; set; }
        public bool IsUp { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal StartPrice { get; set; }
        public decimal EndPrice { get; set; }
        public decimal Slope { get; set; }
        public int KLineCount { get; set; }
        public StrokeDynamicsFeed? Dynamics { get; set; }
    }

    public class StrokeDynamicsFeed
    {
        public decimal AbsoluteEnergy { get; set; }
        public decimal NetEnergy { get; set; }
        public decimal EnergyDensity { get; set; }
        public decimal AreaRatio { get; set; }
        public decimal PeakDecay { get; set; }
        public bool ZeroCrossStatus { get; set; }
        public decimal StartRsi { get; set; }
        public decimal EndRsi { get; set; }
        public string RsiDivergenceGrade { get; set; } = "None";
        public int DurationInExtreme { get; set; }
    }

    public class SignalFeed
    {
        public int Index { get; set; }
        public string Type { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}
