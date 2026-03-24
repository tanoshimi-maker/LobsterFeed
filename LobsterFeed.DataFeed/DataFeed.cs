using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using LobsterFeed.Core;

namespace LobsterFeed.DataFeed
{
    public static class DataFeed
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        public static async Task<List<KLine>> GetKLinesAsync(Symbol symbol, string timeframe, int limit)
        {
            var symbolStr = symbol.ToString().ToLower();
            var interval = timeframe switch
            {
                "5min" => "5m",
                "30min" => "30m",
                "4h" => "4h",
                "1d" => "1d",
                "1w" => "1w",
                "1m" => "1M",
                _ => "5m"
            };

            var url = $"https://api.binance.com/api/v3/klines?symbol={symbolStr.ToUpper()}USDT&interval={interval}&limit={limit}";

            try
            {
                var response = await _httpClient.GetStringAsync(url);
                var klines = JsonSerializer.Deserialize<List<JsonElement>>(response);

                var result = new List<KLine>();
                foreach (var k in klines)
                {
                    var openTime = k[0].GetInt64();
                    var open = decimal.Parse(k[1].GetString()!);
                    var high = decimal.Parse(k[2].GetString()!);
                    var low = decimal.Parse(k[3].GetString()!);
                    var close = decimal.Parse(k[4].GetString()!);
                    var volume = decimal.Parse(k[5].GetString()!);

                    var utcTime = DateTimeOffset.FromUnixTimeMilliseconds(openTime).DateTime;
                    var beijingTime = TimeZoneInfo.ConvertTimeFromUtc(utcTime, TimeZoneInfo.FindSystemTimeZoneById("China Standard Time"));
                    
                    result.Add(new KLine
                    {
                        Timestamp = beijingTime,
                        Open = open,
                        High = high,
                        Low = low,
                        Close = close,
                        Volume = volume
                    });
                }

                return result;
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to fetch K-lines: {ex.Message}");
            }
        }
    }
}