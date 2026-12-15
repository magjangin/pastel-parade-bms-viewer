using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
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
    private WriteableBitmap? _currentCoverBitmap;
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
        _currentCoverBitmap = null;
        _currentBms = string.Empty;
        CoverImage.Source = null;
        NoCoverText.IsVisible = true;
        ChartTitleText.Text = "채보를 선택하세요";
        ExportBmsBtn.IsEnabled = false;
        CopyBmsBtn.IsEnabled = false;
        ExportRawBtn.IsEnabled = false;
        ExportPkgBtn.IsEnabled = false;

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
        _currentCoverBitmap = null;
        CoverImage.Source = null;
        NoCoverText.IsVisible = true;
        ChartTitleText.Text = entry.Name;
        StatusText.Text = $"{entry.Name} 로드 중...";

        try
        {
            var coverTask = Task.Run(() => PastelParadeScanner.LoadCoverBgra(entry));
            var parseTask = Task.Run(() =>
            {
                var parsed = MornBeatScoreParser.Parse(entry.Id, entry.Name, entry.RawScoreText, entry.Bpm);
                string bms = BmsExporter.ToBms(parsed);
                return (parsed, bms);
            });
            await Task.WhenAll(coverTask, parseTask);

            if (coverTask.Result is { } c)
            {
                var wb = new WriteableBitmap(
                    new PixelSize(c.Width, c.Height),
                    new Vector(96, 96),
                    PixelFormat.Bgra8888,
                    AlphaFormat.Unpremul);
                using (var fb = wb.Lock())
                    Marshal.Copy(c.Bgra, 0, fb.Address, Math.Min(c.Bgra.Length, fb.RowBytes * c.Height));
                _currentCoverBitmap = wb;
                CoverImage.Source = wb;
                NoCoverText.IsVisible = false;
            }

            var (parsed, bms) = parseTask.Result;
            _currentBms = bms;

            ChartInfoText.Text =
                $"출처 {entry.SourceFile}  |  BPM {parsed.InitialBpm:0.##}  |  마디 {parsed.MeasureCount}  |  이벤트 {parsed.Notes.Count}개  |  커버 {entry.CoverName ?? "없음"}";
            BmsPreviewBox.Text = bms;
            RawPreviewBox.Text = entry.RawScoreText;
            ExportBmsBtn.IsEnabled = true;
            CopyBmsBtn.IsEnabled = true;
            ExportRawBtn.IsEnabled = true;
            ExportPkgBtn.IsEnabled = true;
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

    private async void OnExportPackageClicked(object? sender, RoutedEventArgs e)
    {
        if (_currentEntry == null || string.IsNullOrEmpty(_currentBms)) return;

        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "추출할 상위 폴더 선택",
            AllowMultiple = false
        });
        if (folders.Count == 0) return;
        string? parentDir = folders[0].TryGetLocalPath();
        if (string.IsNullOrEmpty(parentDir)) return;

        try
        {
            string outDir = Path.Combine(parentDir, _currentEntry.Name);
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, $"{_currentEntry.Name}.bms"), _currentBms, new System.Text.UTF8Encoding(false));
            File.WriteAllText(Path.Combine(outDir, "score.txt"), _currentEntry.RawScoreText, new System.Text.UTF8Encoding(false));
            if (_currentCoverBitmap != null)
            {
                await using var fs = File.Create(Path.Combine(outDir, "cover.png"));
                _currentCoverBitmap.Save(fs, new PngBitmapEncoderOptions());
            }
            StatusText.Text = $"추출 완료: {outDir} (커버 {(_currentCoverBitmap != null ? "O" : "X")})";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"추출 실패: {ex.Message}";
        }
    }
}
