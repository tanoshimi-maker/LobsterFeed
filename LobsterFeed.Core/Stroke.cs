using System;

namespace LobsterFeed.Core
{
    public class Stroke
    {
        public int Id { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal StartPrice { get; set; }
        public decimal EndPrice { get; set; }
        public decimal High { get; set; }
        public decimal Low { get; set; }
        public decimal Slope { get; set; }
        public bool IsUp { get; set; }
        public int KLineCount { get; set; }
        public StrokeDynamics? Dynamics { get; set; }
    }
}
