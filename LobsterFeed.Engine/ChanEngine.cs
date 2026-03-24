using System.Collections.Generic;
using LobsterFeed.Core;

namespace LobsterFeed.Engine
{
    public class ChanEngine
    {
        private readonly InclusionHandler _inclusionHandler;
        private readonly FractalDetector _fractalDetector;
        private readonly StrokeGenerator _strokeGenerator;
        private readonly ZhongShuGenerator _zhongShuGenerator;
        private readonly SignalDetector _signalDetector;

        public ChanEngine()
        {
            _inclusionHandler = new InclusionHandler();
            _fractalDetector = new FractalDetector();
            _strokeGenerator = new StrokeGenerator();
            _zhongShuGenerator = new ZhongShuGenerator();
            _signalDetector = new SignalDetector();
        }

        public EngineResult Analyze(List<KLine> kLines)
        {
            var result = new EngineResult();

            result.OriginalKLines = kLines;
            result.ProcessedKLines = _inclusionHandler.HandleInclusions(kLines);
            result.Fractals = _fractalDetector.DetectFractals(result.ProcessedKLines);
            result.Strokes = _strokeGenerator.GenerateStrokes(result.ProcessedKLines, result.Fractals);
            
            for (int i = 0; i < result.Strokes.Count; i++)
            {
                var stroke = result.Strokes[i];
                var previousStrokes = result.Strokes.Take(i).ToList();
                stroke.Dynamics = _signalDetector.CalculateStrokeDynamics(stroke, result.ProcessedKLines, previousStrokes);
            }
            
            result.ZhongShus = _zhongShuGenerator.GenerateZhongShu(result.Strokes);
            result.Signals = _signalDetector.DetectSignals(result.Strokes, result.ZhongShus);
            result.MACDDivergence = _signalDetector.CalculateMACDDivergence(result.ProcessedKLines);
            result.RSI = _signalDetector.CalculateRSI(result.ProcessedKLines);

            return result;
        }
    }

    public class EngineResult
    {
        public List<KLine> OriginalKLines { get; set; } = new List<KLine>();
        public List<KLine> ProcessedKLines { get; set; } = new List<KLine>();
        public List<(int Index, FractalType Type, decimal Value)> Fractals { get; set; } = new List<(int Index, FractalType Type, decimal Value)>();
        public List<Stroke> Strokes { get; set; } = new List<Stroke>();
        public List<ZhongShu> ZhongShus { get; set; } = new List<ZhongShu>();
        public List<(int Index, SignalType Type, decimal Price)> Signals { get; set; } = new List<(int Index, SignalType Type, decimal Price)>();
        public decimal MACDDivergence { get; set; }
        public decimal RSI { get; set; }
    }
}
