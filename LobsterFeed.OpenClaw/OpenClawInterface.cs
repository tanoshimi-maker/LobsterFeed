using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using LobsterFeed.Core;
using LobsterFeed.Engine;
using LobsterFeed.Intelligence;
using LobsterFeed.MultiLevel;

namespace LobsterFeed.OpenClaw
{
    public class OpenClawInterface
    {
        private readonly AIFeedPreparer _feedPreparer;
        private readonly MultiLevelAnalyzer _multiLevelAnalyzer;

        public OpenClawInterface()
        {
            _feedPreparer = new AIFeedPreparer();
            _multiLevelAnalyzer = new MultiLevelAnalyzer();
        }

        public string PrepareOpenClawFeed(EngineResult engineResult, string timeFrame = "1h")
        {
            var feed = new OpenClawFeed
            {
                Timestamp = DateTime.UtcNow,
                TimeFrame = timeFrame,
                Symbol = "ETHUSDT",
                MarketStructure = PrepareMarketStructure(engineResult),
                TechnicalIndicators = PrepareTechnicalIndicators(engineResult),
                Signals = PrepareSignals(engineResult),
                RiskAssessment = PrepareRiskAssessment(engineResult),
                StrategicContext = PrepareStrategicContext(engineResult)
            };

            return JsonSerializer.Serialize(feed, new JsonSerializerOptions
            {
                WriteIndented = true
            });
        }

        public string PrepareMultiLevelOpenClawFeed(MultiLevelAnalysisResult multiLevelResult)
        {
            var feed = new MultiLevelOpenClawFeed
            {
                Timestamp = DateTime.UtcNow,
                Symbol = "ETHUSDT",
                LevelNesting = PrepareLevelNesting(multiLevelResult.LevelNesting),
                StrategicDirection = PrepareStrategicDirection(multiLevelResult.StrategicDirection),
                TimeFrameAnalysis = PrepareTimeFrameAnalysis(multiLevelResult.TimeFrameResults)
            };

            return JsonSerializer.Serialize(feed, new JsonSerializerOptions
            {
                WriteIndented = true
            });
        }

        private MarketStructureInfo PrepareMarketStructure(EngineResult result)
        {
            var info = new MarketStructureInfo();

            if (result.Strokes.Count > 0)
            {
                var lastStroke = result.Strokes.Last();
                info.CurrentTrend = lastStroke.IsUp ? "Bullish" : "Bearish";
                info.TrendStrength = CalculateTrendStrength(result.Strokes);
                info.LastStrokeEnergy = lastStroke.Dynamics?.AbsoluteEnergy ?? 0;
                info.LastStrokeEnergyDensity = lastStroke.Dynamics?.EnergyDensity ?? 0;
            }

            if (result.ZhongShus.Count > 0)
            {
                var lastZhongShu = result.ZhongShus.Last();
                info.CurrentZhongShuRange = $"{lastZhongShu.Low:F2} - {lastZhongShu.High:F2}";
                info.PositionInZhongShu = CalculatePositionInZhongShu(result.Strokes.LastOrDefault(), lastZhongShu);
            }

            return info;
        }

        private string CalculateTrendStrength(List<Stroke> strokes)
        {
            if (strokes.Count < 2) return "Weak";

            var lastStroke = strokes.Last();
            var prevStroke = strokes[strokes.Count - 2];

            if (lastStroke.IsUp != prevStroke.IsUp)
            {
                return "Reversing";
            }

            if (lastStroke.Dynamics?.AreaRatio > 1.2m)
            {
                return "Strong";
            }
            else if (lastStroke.Dynamics?.AreaRatio < 0.8m)
            {
                return "Weakening";
            }

            return "Moderate";
        }

        private string CalculatePositionInZhongShu(Stroke? stroke, ZhongShu zhongShu)
        {
            if (stroke == null) return "Unknown";

            var range = zhongShu.High - zhongShu.Low;
            var position = (stroke.EndPrice - zhongShu.Low) / range;

            if (position < 0.3m) return "LowerThird";
            if (position > 0.7m) return "UpperThird";
            return "Middle";
        }

        private TechnicalIndicatorsInfo PrepareTechnicalIndicators(EngineResult result)
        {
            return new TechnicalIndicatorsInfo
            {
                MACD = new MACDInfo
                {
                    Divergence = result.MACDDivergence,
                    ZeroCrossStatus = result.Strokes.LastOrDefault()?.Dynamics?.ZeroCrossStatus ?? false,
                    AreaRatio = result.Strokes.LastOrDefault()?.Dynamics?.AreaRatio ?? 0,
                    PeakDecay = result.Strokes.LastOrDefault()?.Dynamics?.PeakDecay ?? 0
                },
                RSI = new RSIInfo
                {
                    Value = result.RSI,
                    DivergenceGrade = result.Strokes.LastOrDefault()?.Dynamics?.RsiDivergenceGrade ?? "None",
                    DurationInExtreme = result.Strokes.LastOrDefault()?.Dynamics?.DurationInExtreme ?? 0
                }
            };
        }

        private List<SignalInfo> PrepareSignals(EngineResult result)
        {
            return result.Signals.Select(s => new SignalInfo
            {
                Type = s.Type.ToString(),
                Price = s.Price,
                Index = s.Index,
                Timestamp = DateTime.UtcNow
            }).ToList();
        }

        private RiskAssessmentInfo PrepareRiskAssessment(EngineResult result)
        {
            var risk = new RiskAssessmentInfo();

            if (result.Strokes.Count > 0)
            {
                var lastStroke = result.Strokes.Last();
                var dynamics = lastStroke.Dynamics;

                if (dynamics != null)
                {
                    if (dynamics.AreaRatio < 0.6m && dynamics.PeakDecay < 0.7m)
                    {
                        risk.DivergenceRisk = "High";
                    }
                    else if (dynamics.AreaRatio < 0.8m)
                    {
                        risk.DivergenceRisk = "Medium";
                    }
                    else
                    {
                        risk.DivergenceRisk = "Low";
                    }

                    risk.ZeroCrossRisk = dynamics.ZeroCrossStatus ? "LevelExpansion" : "Normal";

                    if (dynamics.RsiDivergenceGrade == "Grade A")
                    {
                        risk.RsiRisk = "High";
                    }
                    else if (dynamics.RsiDivergenceGrade == "Grade B")
                    {
                        risk.RsiRisk = "Medium";
                    }
                    else
                    {
                        risk.RsiRisk = "Low";
                    }
                }
            }

            return risk;
        }

        private StrategicContextInfo PrepareStrategicContext(EngineResult result)
        {
            return new StrategicContextInfo
            {
                RecommendedAction = DetermineRecommendedAction(result),
                Confidence = CalculateConfidence(result),
                TimeHorizon = "ShortTerm"
            };
        }

        private string DetermineRecommendedAction(EngineResult result)
        {
            if (result.Signals.Count == 0) return "Hold";

            var lastSignal = result.Signals.Last();
            switch (lastSignal.Type)
            {
                case SignalType.Buy1:
                case SignalType.Buy2:
                case SignalType.Buy3:
                    return "Buy";
                case SignalType.Sell1:
                case SignalType.Sell2:
                case SignalType.Sell3:
                    return "Sell";
                default:
                    return "Hold";
            }
        }

        private double CalculateConfidence(EngineResult result)
        {
            double confidence = 0.5;

            if (result.Strokes.Count > 0)
            {
                var dynamics = result.Strokes.Last().Dynamics;
                if (dynamics != null)
                {
                    if (dynamics.AreaRatio > 1.0m) confidence += 0.1;
                    else if (dynamics.AreaRatio < 0.6m) confidence -= 0.1;

                    if (dynamics.RsiDivergenceGrade == "Grade A") confidence += 0.2;
                    else if (dynamics.RsiDivergenceGrade == "Grade B") confidence += 0.1;
                }
            }

            if (result.Signals.Count > 0)
            {
                confidence += 0.1;
            }

            return Math.Clamp(confidence, 0, 1);
        }

        private LevelNestingInfo PrepareLevelNesting(LobsterFeed.MultiLevel.LevelNestingInfo nesting)
        {
            return new LevelNestingInfo
            {
                CurrentLevelPosition = nesting.CurrentLevelInHigherLevel,
                HigherLevelDirection = nesting.HigherLevelDirection,
                ShouldTrade = nesting.ShouldTrade
            };
        }

        private StrategicDirectionInfo PrepareStrategicDirection(LobsterFeed.MultiLevel.StrategicDirectionInfo direction)
        {
            return new StrategicDirectionInfo
            {
                OverallDirection = direction.OverallDirection,
                Confidence = direction.Confidence
            };
        }

        private Dictionary<string, TimeFrameAnalysisInfo> PrepareTimeFrameAnalysis(Dictionary<string, TimeFrameResult> results)
        {
            return results.ToDictionary(
                kvp => kvp.Key,
                kvp => new TimeFrameAnalysisInfo
                {
                    StrokeCount = kvp.Value.StrokeCount,
                    ZhongShuCount = kvp.Value.ZhongShuCount,
                    SignalCount = kvp.Value.SignalCount,
                    MACDDivergence = kvp.Value.MACDDivergence,
                    RSI = kvp.Value.RSI,
                    LastStrokeDirection = kvp.Value.LastStroke?.IsUp == true ? "Up" : "Down"
                }
            );
        }
    }

    public class OpenClawFeed
    {
        public DateTime Timestamp { get; set; }
        public string TimeFrame { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public MarketStructureInfo MarketStructure { get; set; } = new MarketStructureInfo();
        public TechnicalIndicatorsInfo TechnicalIndicators { get; set; } = new TechnicalIndicatorsInfo();
        public List<SignalInfo> Signals { get; set; } = new List<SignalInfo>();
        public RiskAssessmentInfo RiskAssessment { get; set; } = new RiskAssessmentInfo();
        public StrategicContextInfo StrategicContext { get; set; } = new StrategicContextInfo();
    }

    public class MarketStructureInfo
    {
        public string CurrentTrend { get; set; } = "Neutral";
        public string TrendStrength { get; set; } = "Weak";
        public decimal LastStrokeEnergy { get; set; }
        public decimal LastStrokeEnergyDensity { get; set; }
        public string CurrentZhongShuRange { get; set; } = string.Empty;
        public string PositionInZhongShu { get; set; } = "Unknown";
    }

    public class TechnicalIndicatorsInfo
    {
        public MACDInfo MACD { get; set; } = new MACDInfo();
        public RSIInfo RSI { get; set; } = new RSIInfo();
    }

    public class MACDInfo
    {
        public decimal Divergence { get; set; }
        public bool ZeroCrossStatus { get; set; }
        public decimal AreaRatio { get; set; }
        public decimal PeakDecay { get; set; }
    }

    public class RSIInfo
    {
        public decimal Value { get; set; }
        public string DivergenceGrade { get; set; } = "None";
        public int DurationInExtreme { get; set; }
    }

    public class SignalInfo
    {
        public string Type { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Index { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class RiskAssessmentInfo
    {
        public string DivergenceRisk { get; set; } = "Low";
        public string ZeroCrossRisk { get; set; } = "Normal";
        public string RsiRisk { get; set; } = "Low";
    }

    public class StrategicContextInfo
    {
        public string RecommendedAction { get; set; } = "Hold";
        public double Confidence { get; set; }
        public string TimeHorizon { get; set; } = "ShortTerm";
    }

    public class MultiLevelOpenClawFeed
    {
        public DateTime Timestamp { get; set; }
        public string Symbol { get; set; } = string.Empty;
        public LevelNestingInfo LevelNesting { get; set; } = new LevelNestingInfo();
        public StrategicDirectionInfo StrategicDirection { get; set; } = new StrategicDirectionInfo();
        public Dictionary<string, TimeFrameAnalysisInfo> TimeFrameAnalysis { get; set; } = new Dictionary<string, TimeFrameAnalysisInfo>();
    }

    public class LevelNestingInfo
    {
        public string CurrentLevelPosition { get; set; } = "Unknown";
        public string HigherLevelDirection { get; set; } = "Unknown";
        public bool ShouldTrade { get; set; }
    }

    public class StrategicDirectionInfo
    {
        public string OverallDirection { get; set; } = "Neutral";
        public double Confidence { get; set; }
    }

    public class TimeFrameAnalysisInfo
    {
        public int StrokeCount { get; set; }
        public int ZhongShuCount { get; set; }
        public int SignalCount { get; set; }
        public decimal MACDDivergence { get; set; }
        public decimal RSI { get; set; }
        public string LastStrokeDirection { get; set; } = "Neutral";
    }
}
