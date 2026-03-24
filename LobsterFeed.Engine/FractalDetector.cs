using System.Collections.Generic;
using LobsterFeed.Core;

namespace LobsterFeed.Engine
{
    public class FractalDetector
    {
        public List<(int Index, FractalType Type, decimal Value)> DetectFractals(List<KLine> kLines)
        {
            var fractals = new List<(int Index, FractalType Type, decimal Value)>();
            
            if (kLines.Count < 5) return fractals;

            for (int i = 2; i < kLines.Count - 2; i++)
            {
                var current = kLines[i];
                var prev1 = kLines[i - 1];
                var prev2 = kLines[i - 2];
                var next1 = kLines[i + 1];
                var next2 = kLines[i + 2];

                if (current.High > prev1.High && current.High > prev2.High &&
                    current.High > next1.High && current.High > next2.High)
                {
                    fractals.Add((i, FractalType.Top, current.High));
                }
                else if (current.Low < prev1.Low && current.Low < prev2.Low &&
                         current.Low < next1.Low && current.Low < next2.Low)
                {
                    fractals.Add((i, FractalType.Bottom, current.Low));
                }
            }

            return fractals;
        }

        public decimal CalculateFractalStrength(KLine center, KLine left1, KLine left2, KLine right1, KLine right2, FractalType type)
        {
            if (type == FractalType.Top)
            {
                decimal leftStrength = center.High - System.Math.Max(left1.High, left2.High);
                decimal rightStrength = center.High - System.Math.Max(right1.High, right2.High);
                return (leftStrength + rightStrength) / 2;
            }
            else if (type == FractalType.Bottom)
            {
                decimal leftStrength = System.Math.Min(left1.Low, left2.Low) - center.Low;
                decimal rightStrength = System.Math.Min(right1.Low, right2.Low) - center.Low;
                return (leftStrength + rightStrength) / 2;
            }
            return 0;
        }
    }
}