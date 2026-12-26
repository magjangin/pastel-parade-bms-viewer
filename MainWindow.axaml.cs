using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Hwa.Jackets;
using PastelParadeBmsViewer.Models;
using PastelParadeBmsViewer.Parsers;
using PastelParadeBmsViewer.Services;

namespace PastelParadeBmsViewer;

public partial class MainWindow : Window
{
    private static readonly UTF8Encoding Utf8NoBom = new(false);

    private List<StageChartEntry> _allCharts = [];
    private List<StageChartEntry> _filteredCharts = [];
    private StageChartEntry? _currentEntry;
    private WriteableBitmap? _currentCoverBitmap;
    private WriteableBitmap? _activeExportBitmap;
    private bool _disposeExportBitmapOnFinish;
    private string _currentBms = string.Empty;
    private string _currentWarning = string.Empty;
    // 늦게 끝난 이전 스캔/로드 결과가 현재 상태를 덮어쓰지 않도록 요청 세대 번호로 구분
    private int _scanGeneration;
    private int _chartLoadGeneration;
    private bool _exportBusy;
    private bool _isClosed;

    public MainWindow()
    {
        InitializeComponent();
        var jackets = new JacketLoader("pastel-parade"); // 곡 목록의 자켓을 읽는다.
        Closed += (_, _) => jackets.Dispose();
        InitGuide();
        PathBox.Text = PastelParadeScanner.DefaultGamePath;
        _ = ScanAsync();
    }

    private void OnScanClicked(object? sender, RoutedEventArgs e) => _ = ScanAsync();

    private async Task ScanAsync()
    {
        int scanGen = ++_scanGeneration;
        string root = PathBox.Text ?? string.Empty;
        StatusText.Text = "스캔 중...";
        _chartLoadGeneration++;
        ChartList.ItemsSource = null;
        _currentEntry = null;
        _currentBms = string.Empty;
        _currentWarning = string.Empty;
        SetCoverBitmap(null);
        NoCoverText.IsVisible = true;
        ChartTitleText.Text = "채보를 선택하세요";
        ChartInfoText.Text = "스테이지 채보를 선택하면 커버, BMS, 원본 score.txt가 표시됩니다.";
        BmsPreviewBox.Text = string.Empty;
        RawPreviewBox.Text = string.Empty;
        UpdateExportButtons();

        try
        {
            var charts = await Task.Run(() => PastelParadeScanner.ScanCharts(root));
            if (scanGen != _scanGeneration || _isClosed) return;
            _allCharts = charts.ToList();
            ApplyFilter();
            StatusText.Text = $"{_allCharts.Count}개 채보 발견";
        }
        catch (Exception ex)
        {
            if (scanGen == _scanGeneration && !_isClosed)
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
                c.SourceFile.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                c.GameTitle?.Contains(q, StringComparison.OrdinalIgnoreCase) == true ||
                c.MusicTitle?.Contains(q, StringComparison.OrdinalIgnoreCase) == true).ToList();
        ChartList.ItemsSource = _filteredCharts.Select(c => c.GameTitle != null
            ? new SongRow(c.GameTitle, c.MusicTitle, $"{c.Name}  ·  {c.SourceFile}", c.Jacket)
            : new SongRow(c.Name, null, c.SourceFile, c.Jacket)).ToList();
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
        SetCoverBitmap(null);
        NoCoverText.IsVisible = true;
        ChartTitleText.Text = string.Join(" - ", new[] { entry.GameTitle, entry.MusicTitle, entry.Name }.Where(x => !string.IsNullOrWhiteSpace(x)));
        ChartInfoText.Text = string.Empty;
        BmsPreviewBox.Text = string.Empty;
        RawPreviewBox.Text = string.Empty;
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
            if (generation != _chartLoadGeneration || _isClosed) return; // 그 사이 다른 채보가 선택되거나 창이 닫힘

            if (coverTask.Result is { } c)
            {
                var wb = new WriteableBitmap(
                    new PixelSize(c.Width, c.Height),
                    new Vector(96, 96),
                    PixelFormat.Bgra8888,
                    AlphaFormat.Unpremul);
                try
                {
                    using (var fb = wb.Lock())
                    {
                        int stride = c.Width * 4;
                        if (fb.RowBytes == stride)
                        {
                            Marshal.Copy(c.Bgra, 0, fb.Address, Math.Min(c.Bgra.Length, fb.RowBytes * c.Height));
                        }
                        else
                        {
                            int copyBytes = Math.Min(stride, fb.RowBytes);
                            for (int y = 0; y < c.Height; y++)
                                Marshal.Copy(c.Bgra, y * stride, fb.Address + y * fb.RowBytes, copyBytes);
                        }
                    }
                    SetCoverBitmap(wb);
                    NoCoverText.IsVisible = false;
                }
                catch
                {
                    wb.Dispose();
                    throw;
                }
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
            if (generation == _chartLoadGeneration && !_isClosed)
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
            if (file == null || _isClosed) return;
            await using var stream = await file.OpenWriteAsync();
            if (stream.CanSeek) stream.SetLength(0);
            await using var writer = new StreamWriter(stream, Utf8NoBom);
            await writer.WriteAsync(bms);
            if (!_isClosed)
                StatusText.Text = WithWarning($"저장됨: {file.Name}", warning);
        }
        catch (Exception ex)
        {
            if (!_isClosed)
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
            if (!_isClosed)
                StatusText.Text = "BMS 텍스트를 클립보드에 복사했습니다.";
        }
        catch (Exception ex)
        {
            if (!_isClosed)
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
            if (file == null || _isClosed) return;
            await using var stream = await file.OpenWriteAsync();
            if (stream.CanSeek) stream.SetLength(0);
            await using var writer = new StreamWriter(stream, Utf8NoBom);
            await writer.WriteAsync(entry.RawScoreText);
            if (!_isClosed)
                StatusText.Text = $"저장됨: {file.Name}";
        }
        catch (Exception ex)
        {
            if (!_isClosed)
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
        _activeExportBitmap = coverBmp;
        _disposeExportBitmapOnFinish = false;
        BeginExport();
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "추출할 상위 폴더 선택",
                AllowMultiple = false
            });
            if (folders.Count == 0 || _isClosed) return;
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
            await File.WriteAllTextAsync(Path.Combine(outDir, bmsName), bms, Utf8NoBom);
            await File.WriteAllTextAsync(Path.Combine(outDir, "score.txt"), entry.RawScoreText, Utf8NoBom);
            if (coverBmp != null)
            {
                await using var fs = File.Create(Path.Combine(outDir, "cover.png"));
                coverBmp.Save(fs, new PngBitmapEncoderOptions());
            }
            if (!_isClosed)
                StatusText.Text = WithWarning($"추출 완료: {outDir} (커버 {(coverBmp != null ? "O" : "X")})", warning);
        }
        catch (Exception ex)
        {
            if (!_isClosed)
                StatusText.Text = $"추출 실패: {ex.Message}";
        }
        finally
        {
            _activeExportBitmap = null;
            if (_disposeExportBitmapOnFinish)
            {
                _disposeExportBitmapOnFinish = false;
                coverBmp?.Dispose();
            }
            EndExport();
        }
    }

    private void SetCoverBitmap(WriteableBitmap? next)
    {
        var previous = _currentCoverBitmap;
        _currentCoverBitmap = next;
        CoverImage.Source = next;
        if (previous != null && !ReferenceEquals(previous, next))
        {
            if (ReferenceEquals(previous, _activeExportBitmap))
                _disposeExportBitmapOnFinish = true;
            else
                previous.Dispose();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _isClosed = true;
        _scanGeneration++;
        _chartLoadGeneration++;
        SetCoverBitmap(null);
        base.OnClosed(e);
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
