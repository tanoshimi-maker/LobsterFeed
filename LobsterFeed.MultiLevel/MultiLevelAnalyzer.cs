using System;
using System.Collections.Generic;
using System.Linq;
using LobsterFeed.Core;
using LobsterFeed.Engine;

namespace LobsterFeed.MultiLevel
{
    public class MultiLevelAnalyzer
    {
        private readonly Dictionary<string, TimeFrameAnalyzer> _timeFrameAnalyzers;
        private readonly List<string> _timeFrames;

        public MultiLevelAnalyzer()
        {
            _timeFrameAnalyzers = new Dictionary<string, TimeFrameAnalyzer>();
            _timeFrames = new List<string> { "1m", "5m", "15m", "1h", "4h", "1d" };

            foreach (var tf in _timeFrames)
            {
                _timeFrameAnalyzers[tf] = new TimeFrameAnalyzer(tf);
            }
        }

        public void AddKLines(string timeFrame, List<KLine> kLines)
        {
            if (_timeFrameAnalyzers.ContainsKey(timeFrame))
            {
                _timeFrameAnalyzers[timeFrame].AddKLines(kLines);
            }
        }

        public MultiLevelAnalysisResult Analyze()
        {
            var result = new MultiLevelAnalysisResult
            {
                TimeFrameResults = new Dictionary<string, TimeFrameResult>(),
                LevelNesting = new LevelNestingInfo(),
                StrategicDirection = new StrategicDirectionInfo()
            };

            foreach (var tf in _timeFrames)
            {
                var analyzer = _timeFrameAnalyzers[tf];
                var tfResult = analyzer.Analyze();
                result.TimeFrameResults[tf] = tfResult;
            }

            result.LevelNesting = CalculateLevelNesting(result.TimeFrameResults);
            result.StrategicDirection = CalculateStrategicDirection(result.TimeFrameResults);

            return result;
        }

        private LevelNestingInfo CalculateLevelNesting(Dictionary<string, TimeFrameResult> results)
        {
            var nesting = new LevelNestingInfo();

            var maxTimeFrame = _timeFrames.Last();
            var maxResult = results[maxTimeFrame];

            var currentTimeFrame = "1h";
            var currentResult = results[currentTimeFrame];

            if (maxResult.LastStroke != null && currentResult.LastStroke != null)
            {
                nesting.CurrentLevelInHigherLevel = CalculatePositionInHigherLevel(
                    currentResult.LastStroke,
                    maxResult.LastStroke,
                    maxResult.PreviousStroke);

                nesting.HigherLevelDirection = maxResult.LastStroke.IsUp ? "Up" : "Down";

                nesting.ShouldTrade = ShouldTrade(currentResult.LastStroke, maxResult.LastStroke);
            }

            return nesting;
        }

        private string CalculatePositionInHigherLevel(Stroke currentStroke, Stroke higherStroke, Stroke? higherPreviousStroke)
        {
            if (higherPreviousStroke == null) return "Unknown";

            var currentStart = currentStroke.StartPrice;
            var higherStart = higherPreviousStroke.EndPrice;
            var higherEnd = higherStroke.EndPrice;

            if (higherStroke.IsUp)
            {
                if (currentStart < higherStart) return "BelowStart";
                if (currentStart > higherEnd) return "AboveEnd";
                return "WithinRange";
            }
            else
            {
                if (currentStart > higherStart) return "AboveStart";
                if (currentStart < higherEnd) return "BelowEnd";
                return "WithinRange";
            }
        }

        private bool ShouldTrade(Stroke currentStroke, Stroke higherStroke)
        {
            if (higherStroke.IsUp && !currentStroke.IsUp)
            {
                return false;
            }

            if (!higherStroke.IsUp && currentStroke.IsUp)
            {
                return false;
            }

            return true;
        }

        private StrategicDirectionInfo CalculateStrategicDirection(Dictionary<string, TimeFrameResult> results)
        {
            var direction = new StrategicDirectionInfo();

            var directions = new List<bool>();
            foreach (var tf in _timeFrames)
            {
                var lastStroke = results[tf].LastStroke;
                if (lastStroke != null)
                {
                    directions.Add(lastStroke.IsUp);
                }
            }

            if (directions.Count > 0)
            {
                var upCount = directions.Count(d => d);
                var downCount = directions.Count - upCount;

                if (upCount > downCount)
                {
                    direction.OverallDirection = "Bullish";
                    direction.Confidence = (double)upCount / directions.Count;
                }
                else if (downCount > upCount)
                {
                    direction.OverallDirection = "Bearish";
                    direction.Confidence = (double)downCount / directions.Count;
                }
                else
                {
                    direction.OverallDirection = "Neutral";
                    direction.Confidence = 0.5;
                }
            }

            return direction;
        }
    }

    public class TimeFrameAnalyzer
    {
        private readonly string _timeFrame;
        private readonly ChanEngine _engine;
        private readonly List<KLine> _kLines;

        public TimeFrameAnalyzer(string timeFrame)
        {
            _timeFrame = timeFrame;
            _engine = new ChanEngine();
            _kLines = new List<KLine>();
        }

        public void AddKLines(List<KLine> kLines)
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

        public TimeFrameResult Analyze()
        {
            var result = new TimeFrameResult();

            if (_kLines.Count < 10) return result;

            try
            {
                var engineResult = _engine.Analyze(_kLines);

                result.KLineCount = _kLines.Count;
                result.StrokeCount = engineResult.Strokes.Count;
                result.ZhongShuCount = engineResult.ZhongShus.Count;
                result.SignalCount = engineResult.Signals.Count;
                result.MACDDivergence = engineResult.MACDDivergence;
                result.RSI = engineResult.RSI;

                if (engineResult.Strokes.Count > 0)
                {
                    result.LastStroke = engineResult.Strokes.Last();
                    if (engineResult.Strokes.Count > 1)
                    {
                        result.PreviousStroke = engineResult.Strokes[engineResult.Strokes.Count - 2];
                    }
                }

                if (engineResult.Signals.Count > 0)
                {
                    result.LastSignal = engineResult.Signals.Last();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error analyzing {_timeFrame}: {ex.Message}");
            }

            return result;
        }
    }

    public class MultiLevelAnalysisResult
    {
        public Dictionary<string, TimeFrameResult> TimeFrameResults { get; set; } = new Dictionary<string, TimeFrameResult>();
        public LevelNestingInfo LevelNesting { get; set; } = new LevelNestingInfo();
        public StrategicDirectionInfo StrategicDirection { get; set; } = new StrategicDirectionInfo();
    }

    public class TimeFrameResult
    {
        public int KLineCount { get; set; }
        public int StrokeCount { get; set; }
        public int ZhongShuCount { get; set; }
        public int SignalCount { get; set; }
        public decimal MACDDivergence { get; set; }
        public decimal RSI { get; set; }
        public Stroke? LastStroke { get; set; }
        public Stroke? PreviousStroke { get; set; }
        public (int Index, SignalType Type, decimal Price)? LastSignal { get; set; }
    }

    public class LevelNestingInfo
    {
        public string CurrentLevelInHigherLevel { get; set; } = "Unknown";
        public string HigherLevelDirection { get; set; } = "Unknown";
        public bool ShouldTrade { get; set; }
    }

    public class StrategicDirectionInfo
    {
        public string OverallDirection { get; set; } = "Neutral";
        public double Confidence { get; set; }
    }
}
