using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using LobsterFeed.Core;

namespace LobsterFeed.Visualization.Controls
{
    public class KLineChart : Canvas
    {
        private List<KLine> _kLines = new List<KLine>();
        private List<Stroke> _strokes = new List<Stroke>();
        private List<ZhongShu> _zhongShus = new List<ZhongShu>();
        private List<(int Index, SignalType Type, decimal Price)> _signals = new List<(int Index, SignalType Type, decimal Price)>();
        private decimal _minPrice;
        private decimal _maxPrice;
        private double _candleWidth = 10;
        private double _candleGap = 2;
        private double _leftMargin = 60;
        private double _rightMargin = 20;
        private double _topMargin = 30;
        private double _bottomMargin = 60;
        
        // 缩放和拖动相关
        private double _scale = 1.0;
        private double _offsetX = 0;
        private double _offsetY = 0;
        private double _lastMouseX = 0;
        private double _lastMouseY = 0;
        private bool _isDragging = false;
        private bool _isZoomingY = false;
        private int _hoveredKLineIndex = -1;

        // 悬停提示
        private Border _tooltip;
        private TextBlock _tooltipText;

        public KLineChart()
        {
            Background = Brushes.Transparent;
            MouseWheel += KLineChart_MouseWheel;
            PreviewMouseWheel += KLineChart_PreviewMouseWheel;
            MouseDown += KLineChart_MouseDown;
            MouseMove += KLineChart_MouseMove;
            MouseUp += KLineChart_MouseUp;
            MouseLeave += KLineChart_MouseLeave;
            
            // 初始化悬停提示
            _tooltip = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)),
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8),
                Visibility = Visibility.Hidden
            };
            
            _tooltipText = new TextBlock
            {
                Foreground = Brushes.White,
                FontSize = 12
            };
            
            _tooltip.Child = _tooltipText;
            Children.Add(_tooltip);
        }

        private void KLineChart_MouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            var point = e.GetPosition(this);
            var mouseXInChart = point.X - _leftMargin;
            if (mouseXInChart < 0) return;

            var chartWidth = ActualWidth - _leftMargin - _rightMargin;
            if (chartWidth <= 0) return;

            var zoomFactor = e.Delta > 0 ? 1.1 : 0.9;
            _scale *= zoomFactor;
            _scale = Math.Max(0.5, Math.Min(5.0, _scale));

            var anchorOffsetFromLeft = mouseXInChart - _offsetX;
            _offsetX = mouseXInChart - anchorOffsetFromLeft * zoomFactor;

            var totalKLineWidth = _kLines.Count * (_candleWidth * _scale + _candleGap * _scale);
            var maxOffsetX = Math.Min(0, chartWidth - totalKLineWidth);
            _offsetX = Math.Max(maxOffsetX, Math.Min(0, _offsetX));

            InvalidateVisual();
        }

        private void KLineChart_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            KLineChart_MouseWheel(sender, e);
        }

        private void KLineChart_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                _isDragging = true;
                _lastMouseX = e.GetPosition(this).X;
                _lastMouseY = e.GetPosition(this).Y;
                Cursor = System.Windows.Input.Cursors.Hand;
            }
            else if (e.RightButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                _isZoomingY = true;
                _lastMouseY = e.GetPosition(this).Y;
                Cursor = System.Windows.Input.Cursors.SizeNS;
            }
        }

        private void KLineChart_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            var currentPoint = e.GetPosition(this);
            
            if (_isDragging)
            {
                var deltaX = currentPoint.X - _lastMouseX;
                var deltaY = currentPoint.Y - _lastMouseY;
                _offsetX += deltaX;
                
                var priceRange = _maxPrice - _minPrice;
                var chartHeight = ActualHeight - _topMargin - _bottomMargin;
                if (chartHeight > 0)
                {
                    var priceDelta = (decimal)(deltaY / chartHeight * (double)priceRange);
                    _minPrice += priceDelta;
                    _maxPrice += priceDelta;
                }
                
                _lastMouseX = currentPoint.X;
                _lastMouseY = currentPoint.Y;
                InvalidateVisual();
            }
            else if (_isZoomingY)
            {
                var deltaY = currentPoint.Y - _lastMouseY;
                var priceRange = _maxPrice - _minPrice;
                var scaleFactor = 1 - deltaY / 200.0;
                scaleFactor = Math.Max(0.5, Math.Min(2.0, scaleFactor));

                var midPrice = (_maxPrice + _minPrice) / 2;
                var newPriceRange = priceRange * (decimal)scaleFactor;
                _minPrice = midPrice - newPriceRange / 2;
                _maxPrice = midPrice + newPriceRange / 2;

                _lastMouseY = currentPoint.Y;
                InvalidateVisual();
            }
            else
            {
                UpdateHoveredKLineIndex(currentPoint);
                UpdateTooltip(currentPoint);
            }
        }

        private void KLineChart_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            _isDragging = false;
            _isZoomingY = false;
            Cursor = System.Windows.Input.Cursors.Arrow;
        }

        private void KLineChart_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
        {
            _isDragging = false;
            _isZoomingY = false;
            _hoveredKLineIndex = -1;
            _tooltip.Visibility = Visibility.Hidden;
            Cursor = System.Windows.Input.Cursors.Arrow;
        }

        private void UpdateHoveredKLineIndex(Point point)
        {
            if (_kLines.Count == 0) return;
            
            var chartWidth = ActualWidth - _leftMargin - _rightMargin;
            var chartHeight = ActualHeight - _topMargin - _bottomMargin;
            
            if (point.X < _leftMargin || point.X > _leftMargin + chartWidth ||
                point.Y < _topMargin || point.Y > _topMargin + chartHeight)
            {
                _hoveredKLineIndex = -1;
                return;
            }
            
            var scaledCandleWidth = _candleWidth * _scale;
            var scaledCandleGap = _candleGap * _scale;
            var mouseXInChart = point.X - _leftMargin - _offsetX;
            var index = (int)(mouseXInChart / (scaledCandleWidth + scaledCandleGap));
            
            _hoveredKLineIndex = Math.Max(0, Math.Min(_kLines.Count - 1, index));
        }

        private void UpdateTooltip(Point point)
        {
            if (_hoveredKLineIndex < 0 || _hoveredKLineIndex >= _kLines.Count)
            {
                _tooltip.Visibility = Visibility.Hidden;
                return;
            }
            
            var kLine = _kLines[_hoveredKLineIndex];
            _tooltipText.Text = $"时间: {kLine.Timestamp.ToString("yyyy-MM-dd HH:mm")}\n" +
                              $"开盘: {kLine.Open:F2}\n" +
                              $"最高: {kLine.High:F2}\n" +
                              $"最低: {kLine.Low:F2}\n" +
                              $"收盘: {kLine.Close:F2}";
            
            _tooltip.Width = _tooltipText.ActualWidth + 16;
            _tooltip.Height = _tooltipText.ActualHeight + 16;
            
            Canvas.SetLeft(_tooltip, point.X + 10);
            Canvas.SetTop(_tooltip, point.Y + 10);
            
            _tooltip.Visibility = Visibility.Visible;
        }

        public static readonly DependencyProperty TimeFrameProperty =
            DependencyProperty.Register(nameof(TimeFrame), typeof(string), typeof(KLineChart),
                new PropertyMetadata("5m", OnTimeFrameChanged));

        public string TimeFrame
        {
            get => (string)GetValue(TimeFrameProperty);
            set => SetValue(TimeFrameProperty, value);
        }

        private static void OnTimeFrameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is KLineChart chart)
            {
                chart.InvalidateVisual();
            }
        }

        public void SetData(List<KLine> kLines, List<Stroke> strokes, List<ZhongShu> zhongShus,
            List<(int Index, SignalType Type, decimal Price)> signals)
        {
            _kLines = kLines ?? new List<KLine>();
            _strokes = strokes ?? new List<Stroke>();
            _zhongShus = zhongShus ?? new List<ZhongShu>();
            _signals = signals ?? new List<(int Index, SignalType Type, decimal Price)>();

            if (_kLines.Count > 0)
            {
                _minPrice = _kLines.Min(k => k.Low) * 0.998m;
                _maxPrice = _kLines.Max(k => k.High) * 1.002m;
            }

            // 重置缩放和拖动状态
            _scale = 1.0;
            _offsetX = 0;
            _offsetY = 0;

            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            var width = ActualWidth;
            var height = ActualHeight;

            if (width <= 0 || height <= 0) return;

            var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            if (_kLines == null || _kLines.Count == 0)
            {
                var noDataText = new FormattedText("No Data", System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight, new Typeface("Segoe UI"), 16, Brushes.Gray, pixelsPerDip);
                dc.DrawText(noDataText, new Point(width / 2 - 30, height / 2));
                return;
            }

            var chartWidth = width - _leftMargin - _rightMargin;
            var chartHeight = height - _topMargin - _bottomMargin;

            _candleWidth = Math.Max(3, (chartWidth - _candleGap * _kLines.Count) / _kLines.Count);

            DrawGrid(dc, chartWidth, chartHeight, pixelsPerDip);
            DrawKLines(dc, chartWidth, chartHeight);
            DrawStrokes(dc, chartWidth, chartHeight);
            DrawZhongShus(dc, chartWidth, chartHeight);
            DrawSignals(dc, chartWidth, chartHeight, pixelsPerDip);
            DrawPriceAxis(dc, chartHeight, pixelsPerDip);
            DrawTimeAxis(dc, chartWidth, chartHeight, pixelsPerDip);
        }

        private void DrawGrid(DrawingContext dc, double chartWidth, double chartHeight, double pixelsPerDip)
        {
            var gridPen = new Pen(Brushes.LightGray, 0.5);
            gridPen.Freeze();

            for (int i = 0; i <= 5; i++)
            {
                var y = _topMargin + chartHeight * i / 5;
                dc.DrawLine(gridPen, new Point(_leftMargin, y), new Point(_leftMargin + chartWidth, y));
            }

            // 计算时间标签间隔，确保标签不会重叠
            int labelInterval = Math.Max(1, _kLines.Count / 10);
            for (int i = 0; i < _kLines.Count; i += labelInterval)
            {
                var scaledCandleWidth = _candleWidth * _scale;
                var scaledCandleGap = _candleGap * _scale;
                var x = _leftMargin + _offsetX + i * (scaledCandleWidth + scaledCandleGap) + scaledCandleWidth / 2;
                
                if (x >= _leftMargin && x <= _leftMargin + chartWidth)
                {
                    dc.DrawLine(gridPen, new Point(x, _topMargin), new Point(x, _topMargin + chartHeight));
                }
            }
        }

        private void DrawKLines(DrawingContext dc, double chartWidth, double chartHeight)
        {
            var bullBrush = new SolidColorBrush(Color.FromRgb(0, 200, 83));
            var bearBrush = new SolidColorBrush(Color.FromRgb(255, 82, 82));
            var hoverBrush = new SolidColorBrush(Color.FromRgb(75, 175, 255));
            bullBrush.Freeze();
            bearBrush.Freeze();
            hoverBrush.Freeze();

            for (int i = 0; i < _kLines.Count; i++)
            {
                var kLine = _kLines[i];
                var scaledCandleWidth = _candleWidth * _scale;
                var scaledCandleGap = _candleGap * _scale;
                var x = _leftMargin + _offsetX + i * (scaledCandleWidth + scaledCandleGap) + scaledCandleWidth / 2;

                var openY = PriceToY(kLine.Open, chartHeight);
                var closeY = PriceToY(kLine.Close, chartHeight);
                var highY = PriceToY(kLine.High, chartHeight);
                var lowY = PriceToY(kLine.Low, chartHeight);

                var brush = i == _hoveredKLineIndex ? hoverBrush : (kLine.Close >= kLine.Open ? bullBrush : bearBrush);
                var pen = new Pen(brush, 1);
                pen.Freeze();

                dc.DrawLine(pen, new Point(x, highY), new Point(x, lowY));

                var bodyTop = Math.Min(openY, closeY);
                var bodyHeight = Math.Max(1, Math.Abs(closeY - openY));
                dc.DrawRectangle(brush, pen, new Rect(x - scaledCandleWidth / 2, bodyTop, scaledCandleWidth, bodyHeight));
            }
        }

        private void DrawStrokes(DrawingContext dc, double chartWidth, double chartHeight)
        {
            var upStrokePen = new Pen(Brushes.DodgerBlue, 2);
            var downStrokePen = new Pen(Brushes.Orange, 2);
            upStrokePen.Freeze();
            downStrokePen.Freeze();

            foreach (var stroke in _strokes)
            {
                var startIndex = FindKLineIndex(stroke.StartTime);
                var endIndex = FindKLineIndex(stroke.EndTime);

                if (startIndex < 0 || endIndex < 0) continue;
                if (startIndex >= _kLines.Count || endIndex >= _kLines.Count) continue;

                var scaledCandleWidth = _candleWidth * _scale;
                var scaledCandleGap = _candleGap * _scale;
                var startX = _leftMargin + _offsetX + startIndex * (scaledCandleWidth + scaledCandleGap) + scaledCandleWidth / 2;
                var endX = _leftMargin + _offsetX + endIndex * (scaledCandleWidth + scaledCandleGap) + scaledCandleWidth / 2;

                var startY = PriceToY(stroke.StartPrice, chartHeight);
                var endY = PriceToY(stroke.EndPrice, chartHeight);

                var pen = stroke.IsUp ? upStrokePen : downStrokePen;
                dc.DrawLine(pen, new Point(startX, startY), new Point(endX, endY));

                var arrowSize = 6;
                var angle = Math.Atan2(endY - startY, endX - startX);
                if (stroke.IsUp)
                {
                    var arrowX = endX - arrowSize * Math.Cos(angle - Math.PI / 6);
                    var arrowY = endY - arrowSize * Math.Sin(angle - Math.PI / 6);
                    dc.DrawLine(pen, new Point(endX, endY), new Point(arrowX, arrowY));
                    arrowX = endX - arrowSize * Math.Cos(angle + Math.PI / 6);
                    arrowY = endY - arrowSize * Math.Sin(angle + Math.PI / 6);
                    dc.DrawLine(pen, new Point(endX, endY), new Point(arrowX, arrowY));
                }
            }
        }

        private void DrawZhongShus(DrawingContext dc, double chartWidth, double chartHeight)
        {
            var zhongShuBrush = new SolidColorBrush(Color.FromArgb(40, 255, 215, 0));
            var zhongShuPen = new Pen(Brushes.Gold, 1);
            zhongShuBrush.Freeze();
            zhongShuPen.Freeze();

            foreach (var zs in _zhongShus)
            {
                var startIndex = FindKLineIndex(zs.StartTime);
                var endIndex = FindKLineIndex(zs.EndTime);

                if (startIndex < 0 || endIndex < 0) continue;
                if (startIndex >= _kLines.Count || endIndex >= _kLines.Count) continue;

                var scaledCandleWidth = _candleWidth * _scale;
                var scaledCandleGap = _candleGap * _scale;
                var startX = _leftMargin + _offsetX + startIndex * (scaledCandleWidth + scaledCandleGap);
                var endX = _leftMargin + _offsetX + endIndex * (scaledCandleWidth + scaledCandleGap) + scaledCandleWidth;

                var highY = PriceToY(zs.High, chartHeight);
                var lowY = PriceToY(zs.Low, chartHeight);

                var rect = new Rect(startX, highY, endX - startX, lowY - highY);
                dc.DrawRectangle(zhongShuBrush, zhongShuPen, rect);
            }
        }

        private void DrawSignals(DrawingContext dc, double chartWidth, double chartHeight, double pixelsPerDip)
        {
            var buyBrush = new SolidColorBrush(Color.FromRgb(0, 230, 118));
            var sellBrush = new SolidColorBrush(Color.FromRgb(255, 23, 68));
            buyBrush.Freeze();
            sellBrush.Freeze();

            foreach (var signal in _signals)
            {
                if (signal.Index < 0 || signal.Index >= _kLines.Count) continue;

                var scaledCandleWidth = _candleWidth * _scale;
                var scaledCandleGap = _candleGap * _scale;
                var x = _leftMargin + _offsetX + signal.Index * (scaledCandleWidth + scaledCandleGap) + scaledCandleWidth / 2;
                var y = PriceToY(signal.Price, chartHeight);

                var brush = signal.Type.ToString().StartsWith("Buy") ? buyBrush : sellBrush;
                var text = signal.Type.ToString();

                var formattedText = new FormattedText(text, System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight, new Typeface("Segoe UI"), 10, brush, pixelsPerDip);

                var textY = signal.Type.ToString().StartsWith("Buy") ? y + 5 : y - formattedText.Height - 5;
                dc.DrawText(formattedText, new Point(x - formattedText.Width / 2, textY));

                var triangleSize = 8;
                if (signal.Type.ToString().StartsWith("Buy"))
                {
                    var points = new PointCollection
                    {
                        new Point(x, y + triangleSize),
                        new Point(x - triangleSize / 2, y + triangleSize + triangleSize / 2),
                        new Point(x + triangleSize / 2, y + triangleSize + triangleSize / 2)
                    };
                    dc.DrawGeometry(brush, null, CreatePolygonGeometry(points));
                }
                else
                {
                    var points = new PointCollection
                    {
                        new Point(x, y - triangleSize),
                        new Point(x - triangleSize / 2, y - triangleSize - triangleSize / 2),
                        new Point(x + triangleSize / 2, y - triangleSize - triangleSize / 2)
                    };
                    dc.DrawGeometry(brush, null, CreatePolygonGeometry(points));
                }
            }
        }

        private void DrawPriceAxis(DrawingContext dc, double chartHeight, double pixelsPerDip)
        {
            var axisBrush = Brushes.Gray;
            var priceRange = _maxPrice - _minPrice;

            for (int i = 0; i <= 5; i++)
            {
                var price = _minPrice + priceRange * i / 5;
                var y = _topMargin + chartHeight * (5 - i) / 5;

                var text = new FormattedText(price.ToString("F2"), System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight, new Typeface("Segoe UI"), 10, axisBrush, pixelsPerDip);

                dc.DrawText(text, new Point(5, y - text.Height / 2));
            }
        }

        private void DrawTimeAxis(DrawingContext dc, double chartWidth, double chartHeight, double pixelsPerDip)
        {
            var axisBrush = Brushes.Gray;
            
            // 计算时间标签间隔，确保标签不会重叠
            int labelInterval = Math.Max(1, _kLines.Count / 10);
            
            for (int i = 0; i < _kLines.Count; i += labelInterval)
            {
                var scaledCandleWidth = _candleWidth * _scale;
                var scaledCandleGap = _candleGap * _scale;
                var x = _leftMargin + _offsetX + i * (scaledCandleWidth + scaledCandleGap) + scaledCandleWidth / 2;
                
                if (x >= _leftMargin && x <= _leftMargin + chartWidth)
                {
                    var kLine = _kLines[i];
                    var timeText = kLine.Timestamp.ToString("MM-dd HH:mm");
                    var formattedText = new FormattedText(timeText, System.Globalization.CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight, new Typeface("Segoe UI"), 9, axisBrush, pixelsPerDip);
                    
                    dc.DrawText(formattedText, new Point(x - formattedText.Width / 2, _topMargin + chartHeight + 5));
                }
            }
        }

        private double PriceToY(decimal price, double chartHeight)
        {
            var priceRange = _maxPrice - _minPrice;
            if (priceRange == 0) return _topMargin + chartHeight / 2;

            var ratio = (double)((price - _minPrice) / priceRange);
            return _topMargin + chartHeight * (1 - ratio);
        }

        private int FindKLineIndex(DateTime time)
        {
            for (int i = 0; i < _kLines.Count; i++)
            {
                if (_kLines[i].Timestamp == time)
                    return i;
            }
            return -1;
        }

        private Geometry CreatePolygonGeometry(PointCollection points)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(points[0], true, true);
                for (int i = 1; i < points.Count; i++)
                {
                    context.LineTo(points[i], true, false);
                }
            }
            geometry.Freeze();
            return geometry;
        }
    }
}
