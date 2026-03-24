using System.Collections.Generic;
using System.Linq;
using LobsterFeed.Core;

namespace LobsterFeed.Engine
{
    public class ZhongShuGenerator
    {
        public List<ZhongShu> GenerateZhongShu(List<Stroke> strokes)
        {
            var zhongShus = new List<ZhongShu>();
            
            if (strokes.Count < 3) return zhongShus;

            for (int i = 0; i < strokes.Count - 2; i++)
            {
                var s1 = strokes[i];
                var s2 = strokes[i + 1];
                var s3 = strokes[i + 2];

                if (HasOverlap(s1, s2, s3))
                {
                    var zhongShu = CreateZhongShu(strokes, i, i + 2);
                    if (zhongShu != null)
                    {
                        zhongShus.Add(zhongShu);
                    }
                }
            }

            return zhongShus;
        }

        private bool HasOverlap(Stroke s1, Stroke s2, Stroke s3)
        {
            decimal minHigh = System.Math.Min(s1.High, System.Math.Min(s2.High, s3.High));
            decimal maxLow = System.Math.Max(s1.Low, System.Math.Max(s2.Low, s3.Low));
            return minHigh > maxLow;
        }

        private ZhongShu CreateZhongShu(List<Stroke> strokes, int startIndex, int endIndex)
        {
            var relevantStrokes = strokes.Skip(startIndex).Take(endIndex - startIndex + 1).ToList();
            
            var zhongShu = new ZhongShu
            {
                Id = 0,
                StartTime = relevantStrokes.First().StartTime,
                EndTime = relevantStrokes.Last().EndTime,
                High = relevantStrokes.Max(s => s.High),
                Low = relevantStrokes.Min(s => s.Low),
                StrokeCount = relevantStrokes.Count,
                KLineCount = relevantStrokes.Sum(s => s.KLineCount),
                Strokes = relevantStrokes
            };

            zhongShu.Mid = (zhongShu.High + zhongShu.Low) / 2;
            return zhongShu;
        }

        public List<(ZhongShu Current, ZhongShu Previous, decimal OverlapPercentage)> CompareWithPreviousZhongShus(ZhongShu current, List<ZhongShu> previousZhongShus)
        {
            var comparisons = new List<(ZhongShu Current, ZhongShu Previous, decimal OverlapPercentage)>();
            
            var lastThree = previousZhongShus.TakeLast(3).ToList();
            foreach (var prev in lastThree)
            {
                decimal overlap = CalculateOverlap(current, prev);
                decimal overlapPercentage = overlap / ((current.High - current.Low) > 0 ? (current.High - current.Low) : 1) * 100;
                comparisons.Add((current, prev, overlapPercentage));
            }

            return comparisons;
        }

        private decimal CalculateOverlap(ZhongShu zs1, ZhongShu zs2)
        {
            decimal overlapStart = System.Math.Max(zs1.Low, zs2.Low);
            decimal overlapEnd = System.Math.Min(zs1.High, zs2.High);
            return overlapEnd > overlapStart ? overlapEnd - overlapStart : 0;
        }
    }
}