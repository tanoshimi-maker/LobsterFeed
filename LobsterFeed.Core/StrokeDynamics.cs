using System;

namespace LobsterFeed.Core
{
    public class StrokeDynamics
    {
        // MACD 能量指标
        public decimal AbsoluteEnergy { get; set; }  // 绝对能量和
        public decimal NetEnergy { get; set; }       // 净能量
        public decimal EnergyDensity { get; set; }   // 能量密度
        public decimal AreaRatio { get; set; }       // 当前笔面积与前一笔面积比
        public decimal PeakDecay { get; set; }       // 波峰高度衰减率
        public bool ZeroCrossStatus { get; set; }    // 是否穿越零轴

        // RSI 指标
        public decimal StartRsi { get; set; }        // 起始分型处的 RSI
        public decimal EndRsi { get; set; }          // 结束分型处的 RSI
        public string RsiDivergenceGrade { get; set; } = "None"; // RSI 背离等级
        public int DurationInExtreme { get; set; }   // 在超买/超卖区停留的 Bar 数
    }
}
