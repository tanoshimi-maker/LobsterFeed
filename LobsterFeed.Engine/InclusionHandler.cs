using System.Collections.Generic;
using LobsterFeed.Core;

namespace LobsterFeed.Engine
{
    public class InclusionHandler
    {
        public List<KLine> HandleInclusions(List<KLine> kLines)
        {
            if (kLines.Count < 2) return kLines;

            var result = new List<KLine>();
            result.Add(kLines[0]);

            for (int i = 1; i < kLines.Count; i++)
            {
                var current = kLines[i];
                var previous = result[result.Count - 1];

                if (IsIncluded(previous, current))
                {
                    var merged = MergeKLines(previous, current);
                    result[result.Count - 1] = merged;
                }
                else
                {
                    result.Add(current);
                }
            }

            return result;
        }

        private bool IsIncluded(KLine prev, KLine current)
        {
            return (current.High <= prev.High && current.Low >= prev.Low) ||
                   (current.High >= prev.High && current.Low <= prev.Low);
        }

        private KLine MergeKLines(KLine prev, KLine current)
        {
            bool isUpTrend = prev.Close >= prev.Open;
            
            var merged = new KLine
            {
                Timestamp = current.Timestamp,
                Open = prev.Open,
                Close = current.Close,
                Volume = prev.Volume + current.Volume,
                IsIncluded = true,
                IncludedBy = prev
            };

            merged.High = System.Math.Max(prev.High, current.High);
            merged.Low = System.Math.Min(prev.Low, current.Low);

            return merged;
        }
    }
}