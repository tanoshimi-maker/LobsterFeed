using System;

namespace LobsterFeed.Core
{
    public class KLine
    {
        public DateTime Timestamp { get; set; }
        public decimal Open { get; set; }
        public decimal High { get; set; }
        public decimal Low { get; set; }
        public decimal Close { get; set; }
        public decimal Volume { get; set; }
        public bool IsIncluded { get; set; }
        public KLine? IncludedBy { get; set; }
    }
}
