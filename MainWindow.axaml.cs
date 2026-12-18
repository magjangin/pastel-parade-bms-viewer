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
    private string _currentWarning = string.Empty;
    // 늦게 끝난 이전 로드 결과가 현재 선택을 덮어쓰지 않도록 요청 세대 번호로 구분
    private int _chartLoadGeneration;
    private bool _exportBusy;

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
        _chartLoadGeneration++;
        ChartList.ItemsSource = null;
        _currentEntry = null;
        _currentCoverBitmap = null;
        _currentBms = string.Empty;
        _currentWarning = string.Empty;
        CoverImage.Source = null;
        NoCoverText.IsVisible = true;
        ChartTitleText.Text = "채보를 선택하세요";
        UpdateExportButtons();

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
        int generation = ++_chartLoadGeneration;
        _currentEntry = entry;
        _currentBms = string.Empty;
        _currentWarning = string.Empty;
        UpdateExportButtons();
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
                var export = BmsExporter.Export(parsed);
                return (parsed, export);
            });
            await Task.WhenAll(coverTask, parseTask);
            if (generation != _chartLoadGeneration) return; // 그 사이 다른 채보가 선택됨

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

            var (parsed, export) = parseTask.Result;
            string bms = export.Text;
            _currentBms = bms;
            _currentWarning = export.WarningText;

            ChartInfoText.Text =
                $"출처 {entry.SourceFile}  |  BPM {parsed.InitialBpm:0.##}  |  마디 {parsed.MeasureCount}  |  이벤트 {parsed.Notes.Count}개  |  커버 {entry.CoverName ?? "없음"}";
            BmsPreviewBox.Text = bms;
            RawPreviewBox.Text = entry.RawScoreText;
            UpdateExportButtons();
            StatusText.Text = WithWarning("로드 완료", _currentWarning);
        }
        catch (Exception ex)
        {
            if (generation == _chartLoadGeneration)
                StatusText.Text = $"파싱 실패: {ex.Message}";
        }
    }

    private async void OnExportBmsClicked(object? sender, RoutedEventArgs e)
    {
        if (_currentEntry == null || string.IsNullOrEmpty(_currentBms) || _exportBusy) return;
        var entry = _currentEntry;
        string bms = _currentBms;
        string warning = _currentWarning;
        BeginExport();
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "BMS 파일 저장",
                SuggestedFileName = FileNameSanitizer.Sanitize(entry.Name, "chart") + ".bms",
                DefaultExtension = "bms",
            });
            if (file == null) return;
            await using var stream = await file.OpenWriteAsync();
            await using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false));
            await writer.WriteAsync(bms);
            StatusText.Text = WithWarning($"저장됨: {file.Name}", warning);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"저장 실패: {ex.Message}";
        }
        finally
        {
            EndExport();
        }
    }

    private async void OnCopyBmsClicked(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_currentBms) || Clipboard == null || _exportBusy) return;
        string bms = _currentBms;
        BeginExport();
        try
        {
            await Clipboard.SetTextAsync(bms);
            StatusText.Text = "BMS 텍스트를 클립보드에 복사했습니다.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"복사 실패: {ex.Message}";
        }
        finally
        {
            EndExport();
        }
    }

    private async void OnExportRawClicked(object? sender, RoutedEventArgs e)
    {
        if (_currentEntry == null || _exportBusy) return;
        var entry = _currentEntry;
        BeginExport();
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "원본 score.txt 저장",
                SuggestedFileName = FileNameSanitizer.Sanitize(entry.Name, "score") + ".txt",
                DefaultExtension = "txt",
            });
            if (file == null) return;
            await using var stream = await file.OpenWriteAsync();
            await using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false));
            await writer.WriteAsync(entry.RawScoreText);
            StatusText.Text = $"저장됨: {file.Name}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"저장 실패: {ex.Message}";
        }
        finally
        {
            EndExport();
        }
    }

    private async void OnExportPackageClicked(object? sender, RoutedEventArgs e)
    {
        if (_currentEntry == null || string.IsNullOrEmpty(_currentBms) || _exportBusy) return;

        var entry = _currentEntry;
        string bms = _currentBms;
        string warning = _currentWarning;
        var coverBmp = _currentCoverBitmap;
        BeginExport();
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "추출할 상위 폴더 선택",
                AllowMultiple = false
            });
            if (folders.Count == 0) return;
            string? parentDir = folders[0].TryGetLocalPath();
            if (string.IsNullOrEmpty(parentDir)) return;

            string safeName = FileNameSanitizer.Sanitize(entry.Name, "chart");
            string outDir = Path.Combine(parentDir, safeName);
            Directory.CreateDirectory(outDir);
            // 에셋 이름이 score/cover라도 score.txt·cover.png와 겹치지 않도록 같은 이름 집합으로 관리
            var usedNames = FileNameSanitizer.CreateNameSet();
            usedNames.Add("score.txt");
            usedNames.Add("cover.png");
            string bmsName = FileNameSanitizer.MakeUniqueFileName(safeName, ".bms", usedNames, "chart");
            File.WriteAllText(Path.Combine(outDir, bmsName), bms, new System.Text.UTF8Encoding(false));
            File.WriteAllText(Path.Combine(outDir, "score.txt"), entry.RawScoreText, new System.Text.UTF8Encoding(false));
            if (coverBmp != null)
            {
                await using var fs = File.Create(Path.Combine(outDir, "cover.png"));
                coverBmp.Save(fs, new PngBitmapEncoderOptions());
            }
            StatusText.Text = WithWarning($"추출 완료: {outDir} (커버 {(coverBmp != null ? "O" : "X")})", warning);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"추출 실패: {ex.Message}";
        }
        finally
        {
            EndExport();
        }
    }

    private void BeginExport()
    {
        _exportBusy = true;
        UpdateExportButtons();
    }

    private void EndExport()
    {
        _exportBusy = false;
        UpdateExportButtons();
    }

    /// <summary>내보내기 중에는 버튼을 잠그고, 끝나면 현재 로드 상태에 맞춰 다시 켠다.</summary>
    private void UpdateExportButtons()
    {
        bool ready = !_exportBusy && _currentEntry != null && !string.IsNullOrEmpty(_currentBms);
        ExportBmsBtn.IsEnabled = ready;
        CopyBmsBtn.IsEnabled = ready;
        ExportRawBtn.IsEnabled = ready;
        ExportPkgBtn.IsEnabled = ready;
    }

    private static string WithWarning(string message, string warning) =>
        string.IsNullOrEmpty(warning) ? message : $"{message} — 경고: {warning}";
}
