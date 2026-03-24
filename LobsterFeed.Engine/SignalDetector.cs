using System.Collections.Generic;
using System.Linq;
using LobsterFeed.Core;

namespace LobsterFeed.Engine
{
    public class SignalDetector
    {
        public List<(int Index, SignalType Type, decimal Price)> DetectSignals(List<Stroke> strokes, List<ZhongShu> zhongShus)
        {
            var signals = new List<(int Index, SignalType Type, decimal Price)>();
            
            if (strokes.Count < 4 || zhongShus.Count == 0) return signals;

            for (int i = 3; i < strokes.Count; i++)
            {
                var current = strokes[i];
                var prev1 = strokes[i - 1];
                var prev2 = strokes[i - 2];
                var prev3 = strokes[i - 3];

                // 检查第一类买卖点
                var buy1 = CheckBuy1(prev3, prev2, prev1, current, zhongShus);
                if (buy1 != null)
                {
                    signals.Add(buy1.Value);
                }

                var sell1 = CheckSell1(prev3, prev2, prev1, current, zhongShus);
                if (sell1 != null)
                {
                    signals.Add(sell1.Value);
                }

                // 检查第二类买卖点
                var buy2 = CheckBuy2(prev2, prev1, current, zhongShus);
                if (buy2 != null)
                {
                    signals.Add(buy2.Value);
                }

                var sell2 = CheckSell2(prev2, prev1, current, zhongShus);
                if (sell2 != null)
                {
                    signals.Add(sell2.Value);
                }

                // 检查第三类买卖点
                var buy3 = CheckBuy3(prev1, current, zhongShus);
                if (buy3 != null)
                {
                    signals.Add(buy3.Value);
                }

                var sell3 = CheckSell3(prev1, current, zhongShus);
                if (sell3 != null)
                {
                    signals.Add(sell3.Value);
                }
            }

            return signals;
        }

        private (int Index, SignalType Type, decimal Price)? CheckBuy1(Stroke s1, Stroke s2, Stroke s3, Stroke s4, List<ZhongShu> zhongShus)
        {
            if (s1.IsUp && s2.IsUp && s3.IsUp && !s4.IsUp &&
                s4.EndPrice < s2.EndPrice && s4.EndPrice < s3.EndPrice &&
                IsLastZhongShuCompleted(zhongShus))
            {
                return (s4.Id, SignalType.Buy1, s4.EndPrice);
            }
            return null;
        }

        private (int Index, SignalType Type, decimal Price)? CheckSell1(Stroke s1, Stroke s2, Stroke s3, Stroke s4, List<ZhongShu> zhongShus)
        {
            if (!s1.IsUp && !s2.IsUp && !s3.IsUp && s4.IsUp &&
                s4.EndPrice > s2.EndPrice && s4.EndPrice > s3.EndPrice &&
                IsLastZhongShuCompleted(zhongShus))
            {
                return (s4.Id, SignalType.Sell1, s4.EndPrice);
            }
            return null;
        }

        private (int Index, SignalType Type, decimal Price)? CheckBuy2(Stroke s2, Stroke s3, Stroke s4, List<ZhongShu> zhongShus)
        {
            if (!s2.IsUp && !s3.IsUp && s4.IsUp &&
                s4.EndPrice > s2.EndPrice && s4.EndPrice < zhongShus.Last().High &&
                IsLastZhongShuCompleted(zhongShus))
            {
                return (s4.Id, SignalType.Buy2, s4.EndPrice);
            }
            return null;
        }

        private (int Index, SignalType Type, decimal Price)? CheckSell2(Stroke s2, Stroke s3, Stroke s4, List<ZhongShu> zhongShus)
        {
            if (s2.IsUp && s3.IsUp && !s4.IsUp &&
                s4.EndPrice < s2.EndPrice && s4.EndPrice > zhongShus.Last().Low &&
                IsLastZhongShuCompleted(zhongShus))
            {
                return (s4.Id, SignalType.Sell2, s4.EndPrice);
            }
            return null;
        }

        private (int Index, SignalType Type, decimal Price)? CheckBuy3(Stroke s3, Stroke s4, List<ZhongShu> zhongShus)
        {
            if (!s3.IsUp && s4.IsUp &&
                s4.EndPrice > s3.EndPrice && s4.EndPrice < zhongShus.Last().Low &&
                IsLastZhongShuCompleted(zhongShus))
            {
                return (s4.Id, SignalType.Buy3, s4.EndPrice);
            }
            return null;
        }

        private (int Index, SignalType Type, decimal Price)? CheckSell3(Stroke s3, Stroke s4, List<ZhongShu> zhongShus)
        {
            if (s3.IsUp && !s4.IsUp &&
                s4.EndPrice < s3.EndPrice && s4.EndPrice > zhongShus.Last().High &&
                IsLastZhongShuCompleted(zhongShus))
            {
                return (s4.Id, SignalType.Sell3, s4.EndPrice);
            }
            return null;
        }

        private bool IsLastZhongShuCompleted(List<ZhongShu> zhongShus)
        {
            if (zhongShus.Count == 0) return false;
            return zhongShus.Last().StrokeCount >= 3;
        }

        public decimal CalculateMACDDivergence(List<KLine> kLines)
        {
            if (kLines.Count < 26) return 0;

            var ema12 = CalculateEMA(kLines, 12);
            var ema26 = CalculateEMA(kLines, 26);
            var macdLine = ema12.Zip(ema26, (e12, e26) => e12 - e26).ToList();
            var signalLine = CalculateEMA(macdLine.Select(d => (decimal)d).ToList(), 9);
            var histogram = macdLine.Zip(signalLine, (macd, signal) => macd - (double)signal).ToList();

            var recentHistogram = histogram.TakeLast(10).ToList();
            var previousHistogram = histogram.Skip(10).Take(10).ToList();

            decimal recentArea = recentHistogram.Sum(h => System.Math.Abs((decimal)h));
            decimal previousArea = previousHistogram.Sum(h => System.Math.Abs((decimal)h));

            if (previousArea == 0) return 0;
            return (recentArea - previousArea) / previousArea * 100;
        }

        public decimal CalculateRSI(List<KLine> kLines, int period = 14)
        {
            if (kLines.Count < period + 1) return 50;

            var gains = new List<decimal>();
            var losses = new List<decimal>();

            for (int i = 1; i < kLines.Count; i++)
            {
                decimal change = kLines[i].Close - kLines[i - 1].Close;
                if (change > 0)
                {
                    gains.Add(change);
                    losses.Add(0);
                }
                else
                {
                    gains.Add(0);
                    losses.Add(System.Math.Abs(change));
                }
            }

            decimal avgGain = gains.Take(period).Average();
            decimal avgLoss = losses.Take(period).Average();

            for (int i = period; i < gains.Count; i++)
            {
                avgGain = (avgGain * (period - 1) + gains[i]) / period;
                avgLoss = (avgLoss * (period - 1) + losses[i]) / period;
            }

            if (avgLoss == 0) return 100;

            decimal rs = avgGain / avgLoss;
            return 100 - (100 / (1 + rs));
        }

        private List<double> CalculateEMA(List<KLine> kLines, int period)
        {
            var prices = kLines.Select(k => (double)k.Close).ToList();
            return CalculateEMA(prices, period);
        }

        private List<double> CalculateEMA(List<decimal> values, int period)
        {
            var prices = values.Select(v => (double)v).ToList();
            return CalculateEMA(prices, period);
        }

        private List<double> CalculateEMA(List<double> prices, int period)
        {
            var ema = new List<double>();
            if (prices.Count < period) return ema;

            double multiplier = 2.0 / (period + 1);

            ema.Add(prices.Take(period).Average());

            for (int i = period; i < prices.Count; i++)
            {
                double currentEma = (prices[i] - ema.Last()) * multiplier + ema.Last();
                ema.Add(currentEma);
            }

            return ema;
        }

        public StrokeDynamics CalculateStrokeDynamics(Stroke stroke, List<KLine> kLines, List<Stroke> previousStrokes)
        {
            var dynamics = new StrokeDynamics();

            // 计算笔对应的 K 线范围
            var startIndex = kLines.FindIndex(k => k.Timestamp == stroke.StartTime);
            var endIndex = kLines.FindIndex(k => k.Timestamp == stroke.EndTime);

            if (startIndex >= 0 && endIndex >= 0 && endIndex >= startIndex)
            {
                var strokeKLines = kLines.Skip(startIndex).Take(endIndex - startIndex + 1).ToList();

                // 计算 MACD 能量指标
                var macdResult = CalculateMacdEnergy(strokeKLines, stroke.IsUp);
                dynamics.AbsoluteEnergy = macdResult.absoluteEnergy;
                dynamics.NetEnergy = macdResult.netEnergy;
                dynamics.EnergyDensity = macdResult.energyDensity;
                dynamics.ZeroCrossStatus = macdResult.zeroCross;
                dynamics.PeakDecay = CalculatePeakDecay(strokeKLines);

                // 计算起始和结束点的 RSI
                dynamics.StartRsi = CalculateRSI(kLines.Take(startIndex + 1).ToList());
                dynamics.EndRsi = CalculateRSI(kLines.Take(endIndex + 1).ToList());

                // 计算 RSI 背离等级
                dynamics.RsiDivergenceGrade = CalculateRsiDivergenceGrade(stroke, kLines, startIndex, endIndex);
                dynamics.DurationInExtreme = CalculateDurationInExtreme(strokeKLines);

                // 计算与前一笔同向笔的面积比例
                dynamics.AreaRatio = CalculateAreaRatio(stroke, previousStrokes);
            }

            return dynamics;
        }

        private (decimal absoluteEnergy, decimal netEnergy, decimal energyDensity, bool zeroCross) CalculateMacdEnergy(List<KLine> kLines, bool isUp)
        {
            // 降低 K 线数量要求，使用更短的周期
            if (kLines.Count < 5) 
                return (0, 0, 0, false);

            try
            {
                // 使用更短的周期
                int shortPeriod = 6;
                int longPeriod = 12;
                int signalPeriod = 4;

                // 计算 EMA
                var emaShort = CalculateEMA(kLines, shortPeriod);
                var emaLong = CalculateEMA(kLines, longPeriod);
                
                if (emaShort.Count >= 1 && emaLong.Count >= 1)
                {
                    // 计算 MACD 线
                    var macdLine = new List<double>();
                    int minCount = System.Math.Min(emaShort.Count, emaLong.Count);
                    for (int i = 0; i < minCount; i++)
                    {
                        macdLine.Add(emaShort[emaShort.Count - minCount + i] - emaLong[emaLong.Count - minCount + i]);
                    }

                    // 计算信号线
                    if (macdLine.Count >= signalPeriod)
                    {
                        var signalLine = CalculateEMA(macdLine.Select(d => (decimal)d).ToList(), signalPeriod);
                        if (signalLine.Count >= 1)
                        {
                            // 计算直方图
                            var histogram = new List<double>();
                            int histCount = System.Math.Min(macdLine.Count, signalLine.Count);
                            for (int i = 0; i < histCount; i++)
                            {
                                histogram.Add(macdLine[macdLine.Count - histCount + i] - (double)signalLine[signalLine.Count - histCount + i]);
                            }

                            // 计算绝对能量和净能量
                            decimal absoluteEnergy = 0;
                            decimal netEnergy = 0;
                            bool zeroCross = false;
                            double previous = 0;

                            foreach (var h in histogram)
                            {
                                absoluteEnergy += System.Math.Abs((decimal)h);
                                netEnergy += (decimal)h;
                                
                                // 检查是否穿越零轴
                                if (previous * h < 0) {
                                    zeroCross = true;
                                }
                                previous = h;
                            }

                            // 计算能量密度
                            decimal energyDensity = kLines.Count > 0 ? absoluteEnergy / kLines.Count : 0;

                            return (absoluteEnergy, netEnergy, energyDensity, zeroCross);
                        }
                    }
                }
            }
            catch {}

            // 备用方案：直接计算价格变化的面积
            decimal absEnergy = 0;
            decimal netEnergyVal = 0;
            bool zeroCrossVal = false;
            decimal previousChange = 0;

            for (int i = 1; i < kLines.Count; i++)
            {
                decimal change = kLines[i].Close - kLines[i - 1].Close;
                absEnergy += System.Math.Abs(change);
                netEnergyVal += change;
                
                // 检查是否穿越零轴
                if (previousChange * change < 0)
                {
                    zeroCrossVal = true;
                }
                previousChange = change;
            }

            // 计算能量密度
            decimal energyDensityVal = kLines.Count > 0 ? absEnergy / kLines.Count : 0;

            return (absEnergy, netEnergyVal, energyDensityVal, zeroCrossVal);
        }

        private decimal CalculatePeakDecay(List<KLine> kLines)
        {
            // 降低 K 线数量要求，使用更短的周期
            if (kLines.Count < 10) return 0;

            // 使用更短的周期
            int shortPeriod = 6;
            int longPeriod = 12;
            int signalPeriod = 4;

            var emaShort = CalculateEMA(kLines, shortPeriod);
            var emaLong = CalculateEMA(kLines, longPeriod);
            
            if (emaShort.Count < 1 || emaLong.Count < 1) return 0;

            var macdLine = new List<double>();
            int minCount = System.Math.Min(emaShort.Count, emaLong.Count);
            for (int i = 0; i < minCount; i++)
            {
                macdLine.Add(emaShort[emaShort.Count - minCount + i] - emaLong[emaLong.Count - minCount + i]);
            }

            if (macdLine.Count < signalPeriod) return 0;
            
            var signalLine = CalculateEMA(macdLine.Select(d => (decimal)d).ToList(), signalPeriod);
            if (signalLine.Count < 1) return 0;

            var histogram = new List<double>();
            int histCount = System.Math.Min(macdLine.Count, signalLine.Count);
            for (int i = 0; i < histCount; i++)
            {
                histogram.Add(macdLine[macdLine.Count - histCount + i] - (double)signalLine[signalLine.Count - histCount + i]);
            }

            if (histogram.Count < 2) return 0;

            // 找到前半部分和后半部分的波峰
            int mid = histogram.Count / 2;
            double firstHalfPeak = histogram.Take(mid).Max(h => System.Math.Abs(h));
            double secondHalfPeak = histogram.Skip(mid).Max(h => System.Math.Abs(h));

            if (firstHalfPeak > 0)
            {
                return (decimal)(secondHalfPeak / firstHalfPeak);
            }

            return 0;
        }

        private string CalculateRsiDivergenceGrade(Stroke stroke, List<KLine> kLines, int startIndex, int endIndex)
        {
            if (startIndex <= 0 || endIndex >= kLines.Count - 1) return "None";

            // 计算起始和结束点的 RSI
            decimal startRsi = CalculateRSI(kLines.Take(startIndex + 1).ToList());
            decimal endRsi = CalculateRSI(kLines.Take(endIndex + 1).ToList());

            // 检查价格是否创新高/新低
            bool priceHigher = stroke.EndPrice > stroke.StartPrice;
            bool priceLower = stroke.EndPrice < stroke.StartPrice;

            // 检查 RSI 斜率（简单计算：(结束RSI - 起始RSI) / 笔的K线数）
            int kLineCount = endIndex - startIndex + 1;
            decimal rsiSlope = kLineCount > 0 ? (endRsi - startRsi) / kLineCount : 0;

            // 检查 RSI 是否背离
            if (stroke.IsUp) // 上涨笔
            {
                // 顶背离：价格创新高，RSI 不创新高
                if (priceHigher && endRsi < startRsi)
                {
                    // 超买区过滤
                    if (endRsi > 70)
                    {
                        // 检查斜率共振：RSI 斜率为负，说明减速
                        if (rsiSlope < 0)
                        {
                            return "Grade A";
                        }
                    }
                    else if (endRsi < 50)
                    {
                        // RSI 在 50 以下，视为无效背离
                        return "None";
                    }
                    else
                    {
                        return "Grade B";
                    }
                }
            }
            else // 下跌笔
            {
                // 底背离：价格创新低，RSI 不创新低
                if (priceLower && endRsi > startRsi)
                {
                    // 超卖区过滤
                    if (endRsi < 30)
                    {
                        // 检查斜率共振：RSI 斜率为正，说明减速
                        if (rsiSlope > 0)
                        {
                            return "Grade A";
                        }
                    }
                    else if (endRsi > 50)
                    {
                        // RSI 在 50 以上，视为无效背离
                        return "None";
                    }
                    else
                    {
                        return "Grade B";
                    }
                }
            }

            return "None";
        }

        private int CalculateDurationInExtreme(List<KLine> kLines)
        {
            int count = 0;
            for (int i = 14; i < kLines.Count; i++)
            {
                var rsi = CalculateRSI(kLines.Take(i + 1).ToList());
                if (rsi > 70 || rsi < 30)
                {
                    count++;
                }
            }
            return count;
        }

        private decimal CalculateAreaRatio(Stroke current, List<Stroke> previousStrokes)
        {
            // 找到前一笔同向笔
            var previousSameDirection = previousStrokes.LastOrDefault(s => s.IsUp == current.IsUp);
            if (previousSameDirection == null) return 0;

            // 直接使用笔的 Dynamics 属性中的 AbsoluteEnergy
            if (previousSameDirection.Dynamics != null && current.Dynamics != null)
            {
                decimal prevArea = previousSameDirection.Dynamics.AbsoluteEnergy;
                decimal currentArea = current.Dynamics.AbsoluteEnergy;

                if (prevArea > 0)
                {
                    return currentArea / prevArea;
                }
            }

            return 0;
        }
    }
}