using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using PastelParadeBmsViewer.Models;
using PastelParadeBmsViewer.Parsers;
using PastelParadeBmsViewer.Services;

namespace PastelParadeBmsViewer;

public partial class MainWindow : Window
{
    private List<StageChartEntry> _allCharts = [];
    private List<StageChartEntry> _filteredCharts = [];
    private StageChartEntry? _currentEntry;
    private string _currentBms = string.Empty;

    public MainWindow()
    {
        InitializeComponent();
        PathBox.Text = PastelParadeScanner.DefaultGamePath;
        _ = ScanAsync();
    }

    private void OnScanClicked(object? sender, RoutedEventArgs e) => _ = ScanAsync();

    private async Task ScanAsync()
    {
        string root = PathBox.Text ?? string.Empty;
        StatusText.Text = "스캔 중...";
        ChartList.ItemsSource = null;
        _currentEntry = null;
        _currentBms = string.Empty;
        ChartTitleText.Text = "채보를 선택하세요";
        ExportBmsBtn.IsEnabled = false;
        CopyBmsBtn.IsEnabled = false;
        ExportRawBtn.IsEnabled = false;

        try
        {
            var charts = await Task.Run(() => PastelParadeScanner.ScanCharts(root));
            _allCharts = charts.ToList();
            ApplyFilter();
            StatusText.Text = $"{_allCharts.Count}개 채보 발견";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"스캔 실패: {ex.Message}";
        }
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        string q = (SearchBox.Text ?? string.Empty).Trim();
        _filteredCharts = string.IsNullOrEmpty(q)
            ? _allCharts
            : _allCharts.Where(c =>
                c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                c.SourceFile.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        ChartList.ItemsSource = _filteredCharts.Select(c => $"{c.Name}  [{c.SourceFile}]").ToList();
    }

    private async void OnChartSelected(object? sender, SelectionChangedEventArgs e)
    {
        int idx = ChartList.SelectedIndex;
        if (idx < 0 || idx >= _filteredCharts.Count) return;

        var entry = _filteredCharts[idx];
        _currentEntry = entry;
        ChartTitleText.Text = entry.Name;
        StatusText.Text = $"{entry.Name} 변환 중...";

        try
        {
            var parsed = await Task.Run(() => MornBeatScoreParser.Parse(entry.Id, entry.Name, entry.RawScoreText, entry.Bpm));
            string bms = await Task.Run(() => BmsExporter.ToBms(parsed));
            _currentBms = bms;

            ChartInfoText.Text =
                $"출처 {entry.SourceFile}  |  BPM {parsed.InitialBpm:0.##}  |  마디 {parsed.MeasureCount}  |  이벤트 {parsed.Notes.Count}개";
            BmsPreviewBox.Text = bms;
            RawPreviewBox.Text = entry.RawScoreText;
            ExportBmsBtn.IsEnabled = true;
            CopyBmsBtn.IsEnabled = true;
            ExportRawBtn.IsEnabled = true;
            StatusText.Text = "로드 완료";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"파싱 실패: {ex.Message}";
        }
    }

    private async void OnExportBmsClicked(object? sender, RoutedEventArgs e)
    {
        if (_currentEntry == null || string.IsNullOrEmpty(_currentBms)) return;
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "BMS 파일 저장",
            SuggestedFileName = $"{_currentEntry.Name}.bms",
            DefaultExtension = "bms",
        });
        if (file == null) return;
        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false));
        await writer.WriteAsync(_currentBms);
        StatusText.Text = $"저장됨: {file.Name}";
    }

    private async void OnCopyBmsClicked(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_currentBms) || Clipboard == null) return;
        await Clipboard.SetTextAsync(_currentBms);
        StatusText.Text = "BMS 텍스트를 클립보드에 복사했습니다.";
    }

    private async void OnExportRawClicked(object? sender, RoutedEventArgs e)
    {
        if (_currentEntry == null) return;
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "원본 score.txt 저장",
            SuggestedFileName = $"{_currentEntry.Name}.txt",
            DefaultExtension = "txt",
        });
        if (file == null) return;
        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false));
        await writer.WriteAsync(_currentEntry.RawScoreText);
        StatusText.Text = $"저장됨: {file.Name}";
    }
}
