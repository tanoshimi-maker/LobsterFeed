using System.Collections.Generic;
using System.Linq;
using LobsterFeed.Core;

namespace LobsterFeed.Engine
{
    public class StrokeGenerator
    {
        public List<Stroke> GenerateStrokes(List<KLine> kLines, List<(int Index, FractalType Type, decimal Value)> fractals)
        {
            var strokes = new List<Stroke>();
            
            if (fractals.Count < 2) return strokes;

            var validFractals = new List<(int Index, FractalType Type, decimal Value)>();
            validFractals.Add(fractals[0]);

            for (int i = 1; i < fractals.Count; i++)
            {
                var current = fractals[i];
                var previous = validFractals[validFractals.Count - 1];

                if (current.Type != previous.Type)
                {
                    validFractals.Add(current);
                }
                else
                {
                    if ((current.Type == FractalType.Top && current.Value > previous.Value) ||
                        (current.Type == FractalType.Bottom && current.Value < previous.Value))
                    {
                        validFractals[validFractals.Count - 1] = current;
                    }
                }
            }

            for (int i = 0; i < validFractals.Count - 1; i++)
            {
                var start = validFractals[i];
                var end = validFractals[i + 1];

                if (start.Type == FractalType.Bottom && end.Type == FractalType.Top)
                {
                    var stroke = CreateStroke(kLines, start, end, true, i + 1);
                    if (stroke != null)
                    {
                        strokes.Add(stroke);
                    }
                }
                else if (start.Type == FractalType.Top && end.Type == FractalType.Bottom)
                {
                    var stroke = CreateStroke(kLines, start, end, false, i + 1);
                    if (stroke != null)
                    {
                        strokes.Add(stroke);
                    }
                }
            }

            return strokes;
        }

        private Stroke CreateStroke(List<KLine> kLines, (int Index, FractalType Type, decimal Value) start, (int Index, FractalType Type, decimal Value) end, bool isUp, int id)
        {
            var startKLine = kLines[start.Index];
            var endKLine = kLines[end.Index];
            var kLinesInStroke = kLines.Skip(start.Index).Take(end.Index - start.Index + 1).ToList();

            var stroke = new Stroke
            {
                Id = id,
                StartTime = startKLine.Timestamp,
                EndTime = endKLine.Timestamp,
                StartPrice = start.Value,
                EndPrice = end.Value,
                High = kLinesInStroke.Max(k => k.High),
                Low = kLinesInStroke.Min(k => k.Low),
                IsUp = isUp,
                KLineCount = kLinesInStroke.Count
            };

            stroke.Slope = CalculateSlope(stroke);
            return stroke;
        }

        private decimal CalculateSlope(Stroke stroke)
        {
            var timeDiff = (stroke.EndTime - stroke.StartTime).TotalMinutes;
            if (timeDiff == 0) return 0;
            return (stroke.EndPrice - stroke.StartPrice) / (decimal)timeDiff;
        }

        public decimal CalculatePriceDeviation(Stroke current, List<Stroke> previousStrokes)
        {
            if (previousStrokes.Count < 3) return 0;

            var lastThree = previousStrokes.TakeLast(3).ToList();
            decimal avgPrice = (lastThree.Sum(s => s.EndPrice)) / 3;
            return System.Math.Abs(current.EndPrice - avgPrice) / avgPrice * 100;
        }
    }
}