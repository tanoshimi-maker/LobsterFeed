using System;

namespace LobsterFeed.Core
{
    public enum Symbol
    {
        ETH,
        BTC,
        AVAX,
        XRP,
        ADA,
        BCH,
        SOL
    }

    public static class SymbolExtensions
    {
        public static string ToSymbolString(this Symbol symbol)
        {
            return symbol switch
            {
                Symbol.ETH => "ETH",
                Symbol.BTC => "BTC",
                Symbol.AVAX => "AVAX",
                Symbol.XRP => "XRP",
                Symbol.ADA => "ADA",
                Symbol.BCH => "BCH",
                Symbol.SOL => "SOL",
                _ => "ETH"
            };
        }
    }
}