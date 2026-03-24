using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LobsterFeed.Core;
using LobsterFeed.Engine;
using LobsterFeed.DataFeed;

namespace LobsterFeed.Visualization;

public partial class MainWindow : Window
{
    private readonly ChanEngine _engine = new();
    private Symbol _currentSymbol = Symbol.ETH;
    private string _currentTimeFrame = "5min";
    private int _currentKLineCount = 200;
    private EngineResult? _lastResult;
    private bool _isInitialized = false;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        SizeChanged += MainWindow_SizeChanged;
        _isInitialized = true;
    }

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        FontSize = ActualWidth / 100;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshData();
    }

    private async Task RefreshData()
    {
        try
        {
            StatusTextBlock.Text = "Loading...";
            
            // 检查网络连接
            if (!await CheckInternetConnection())
            {
                StatusTextBlock.Text = "Internet error";
                InternetStatusTextBlock.Text = "Internet error";
                InternetStatusTextBlock.Foreground = Brushes.Red;
                return;
            }
            
            InternetStatusTextBlock.Text = "Connected";
            InternetStatusTextBlock.Foreground = Brushes.Green;

            var kLines = await LobsterFeed.DataFeed.DataFeed.GetKLinesAsync(_currentSymbol, _currentTimeFrame, _currentKLineCount);

            if (kLines == null || kLines.Count == 0)
            {
                StatusTextBlock.Text = "No data";
                return;
            }

            _lastResult = _engine.Analyze(kLines);

            KLineChart.SetData(
                _lastResult.ProcessedKLines,
                _lastResult.Strokes,
                _lastResult.ZhongShus,
                _lastResult.Signals);

            UpdateDisplay();
            StatusTextBlock.Text = $"Loaded {kLines.Count} K-lines";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = "Internet error";
            InternetStatusTextBlock.Text = "Internet error";
            InternetStatusTextBlock.Foreground = Brushes.Red;
            AIFeedTextBox.Text = $"Error: {ex.Message}";
        }
    }

    private async Task<bool> CheckInternetConnection()
    {
        try
        {
            using var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(5);
            var response = await client.GetAsync("https://api.binance.com/api/v3/ping");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private void UpdateDisplay()
    {
        if (_lastResult == null) return;

        AbsoluteEnergyText.Text = _lastResult.MACDDivergence.ToString("F2");
        RsiValueText.Text = _lastResult.RSI.ToString("F2");
        StrokeCountText.Text = _lastResult.Strokes.Count.ToString();
        ZhongShuCountText.Text = _lastResult.ZhongShus.Count.ToString();
        TrendText.Text = _lastResult.Signals.Count.ToString();

        var latestSignal = _lastResult.Signals.LastOrDefault();
        if (latestSignal != default)
        {
            SignalTypeText.Text = latestSignal.Type.ToString();
            SignalPriceText.Text = latestSignal.Price.ToString("F2");
        }

        AIFeedTextBox.Text = $"[Analysis Result]\nK-lines: {_lastResult.OriginalKLines.Count}\nStrokes: {_lastResult.Strokes.Count}\nZhongShus: {_lastResult.ZhongShus.Count}\nSignals: {_lastResult.Signals.Count}\nMACD Divergence: {_lastResult.MACDDivergence:F2}\nRSI: {_lastResult.RSI:F2}";
    }

    private void SymbolComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized || SymbolComboBox.SelectedIndex < 0) return;
        _currentSymbol = (Symbol)SymbolComboBox.SelectedIndex;
        _ = RefreshData();
    }

    private void TimeFrameComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized || TimeFrameComboBox.SelectedIndex < 0) return;
        var timeFrames = new[] { "5min", "30min", "4h", "1d", "1w", "1m" };
        _currentTimeFrame = timeFrames[TimeFrameComboBox.SelectedIndex];
        _ = RefreshData();
    }

    private void KLineCountComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized || KLineCountComboBox.SelectedIndex < 0) return;
        
        if (KLineCountComboBox.SelectedIndex == 5)
        {
            CustomKLineCountTextBox.Visibility = Visibility.Visible;
            CustomKLineCountTextBox.Focus();
            CustomKLineCountTextBox.SelectAll();
        }
        else
        {
            CustomKLineCountTextBox.Visibility = Visibility.Collapsed;
            var counts = new[] { 100, 150, 200, 250, 300 };
            _currentKLineCount = counts[KLineCountComboBox.SelectedIndex];
            _ = RefreshData();
        }
    }

    private void CustomKLineCountTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (int.TryParse(CustomKLineCountTextBox.Text, out var count) && count > 0 && count <= 1000)
            {
                _currentKLineCount = count;
                _ = RefreshData();
            }
            else
            {
                MessageBox.Show("Please enter a valid number (1-1000)", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await RefreshData();
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lastResult == null)
        {
            AIFeedTextBox.Text = "No data to export";
            return;
        }

        var json = System.Text.Json.JsonSerializer.Serialize(_lastResult, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        Clipboard.SetText(json);
        AIFeedTextBox.Text = "Data copied to clipboard!";
    }
}
