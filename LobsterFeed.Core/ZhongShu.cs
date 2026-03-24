using System;
using System.Collections.Generic;

namespace LobsterFeed.Core
{
    public class ZhongShu
    {
        public int Id { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal High { get; set; }
        public decimal Low { get; set; }
        public decimal Mid { get; set; }
        public int StrokeCount { get; set; }
        public int KLineCount { get; set; }
        public List<Stroke> Strokes { get; set; } = new List<Stroke>();
    }
}
