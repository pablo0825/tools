using System.Collections.ObjectModel;
using System.Text;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Core.ViewModels;

public sealed class ScanViewModel : ObservableObject
{
    private readonly INetworkInfo _network;
    private readonly IScanner _advanced, _basic;
    private readonly IScanImageExporter _images;
    private readonly OutputFolderViewModel _folder;
    private List<ScanRow> _rows = [];
    private string? _raw;
    private string _title = "";
    private CancellationTokenSource? _stop;

    public ScanViewModel(INetworkInfo network, IScanner advanced, IScanner basic, IScanImageExporter images, OutputFolderViewModel folder)
    {
        (_network, _advanced, _basic, _images, _folder) = (network, advanced, basic, images, folder);
        StartCommand = new AsyncRelayCommand(RunAsync, () => !IsRunning);
        StopCommand = new RelayCommand(Stop, () => IsRunning);
        SaveCsvCommand = new RelayCommand(SaveCsv, CanSave);
        SaveImageCommand = new RelayCommand(SaveImages, CanSave);
    }

    public IReadOnlyList<string> Modes { get; } = [Strings.ModeAdvanced, Strings.ModeBasicPing];
    public ObservableCollection<ScanTarget> Adapters { get; } = [];
    public ObservableCollection<ScanRow> VisibleRows { get; } = [];
    public BannerState Banner { get; } = new(BannerKind.Idle, Strings.NotStarted);
    public AsyncRelayCommand StartCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand SaveCsvCommand { get; }
    public RelayCommand SaveImageCommand { get; }

    public ScanTarget? SelectedAdapter
    {
        get;
        set { if (Set(ref field, value) && value is not null) (FirstIp, LastIp) = (value.First, value.Last); }
    }

    public string FirstIp { get; set => Set(ref field, value); } = "";
    public string LastIp { get; set => Set(ref field, value); } = "";
    public int ModeIndex { get; set => Set(ref field, value); }
    public bool OnlineOnly { get; set { if (Set(ref field, value)) ApplyFilter(); } }
    public int Total { get; private set => Set(ref field, value); }
    public int OnlineCount { get; private set => Set(ref field, value); }
    public int NoReplyCount { get; private set => Set(ref field, value); }
    public bool HasSummary { get; private set => Set(ref field, value); }
    public string SaveNote { get; private set => Set(ref field, value); } = "";
    public bool CanEdit => !IsRunning;
    public bool IsRunning { get; private set { if (Set(ref field, value)) OnRunningChanged(); } }

    public void Stop() => _stop?.Cancel();

    public void LoadAdapters()
    {
        try
        {
            Adapters.Clear();
            var adapters = AdapterOrder.ForDisplay(_network.GetAdapters(), false);
            foreach (var target in adapters.Select(ScanTarget.FromAdapter).OfType<ScanTarget>()) Adapters.Add(target);
            SelectedAdapter = Adapters.FirstOrDefault();
        }
        catch (Exception ex) { Banner.Error(ex.Message); }
    }

    private async Task RunAsync()
    {
        ScanRange range;
        try { range = ScanRange.Parse(FirstIp.Trim(), LastIp.Trim()); }
        catch (ArgumentException ex) { Banner.Error(ex.Message); return; }
        Begin(range);
        try { ShowResult(await Scanner().RunAsync(range, Progress(range), _stop!.Token), range); }
        catch (Exception ex) { Banner.Error(ex.Message); }
        finally { IsRunning = false; }
    }

    private IScanner Scanner() => ModeIndex == 0 ? _advanced : _basic;

    private IProgress<int> Progress(ScanRange range) => new Progress<int>(done =>
    {
        if (IsRunning) Banner.Show(BannerKind.Running, Strings.Scanning, Strings.PingProgress(done, range.Count));
    });

    private void Begin(ScanRange range)
    {
        _stop = new CancellationTokenSource();
        (_rows, _raw, HasSummary, SaveNote) = ([], null, false, "");
        ApplyFilter();
        Banner.Show(BannerKind.Running, Strings.Scanning, ModeIndex == 0 ? Strings.ScannerRunning : Strings.PingProgress(0, range.Count));
        IsRunning = true;
    }

    private void ShowResult(ScanOutcome outcome, ScanRange range)
    {
        (_rows, _raw) = (outcome.Rows, outcome.RawPath);
        _title = Strings.ImageTitle(range.Text, outcome.Cancelled);
        ApplyFilter();
        OnlineCount = _rows.Count(r => r.Online);
        (Total, NoReplyCount, HasSummary) = (_rows.Count, _rows.Count - OnlineCount, true);
        Banner.Show(BannerKind.Done, outcome.Cancelled ? Strings.ScanStopped : Strings.ScanDone);
    }

    private void ApplyFilter()
    {
        VisibleRows.Clear();
        foreach (var row in _rows.Where(r => r.Online || !OnlineOnly)) VisibleRows.Add(row);
    }

    private bool CanSave() => !IsRunning && _rows.Count > 0;

    private void SaveCsv() => SaveTo(folder =>
    {
        var path = OutputPaths.New(folder, "scan", "csv");
        File.WriteAllText(path, ScanCsv.Format(_rows), new UTF8Encoding(true));
        if (_raw is not null && File.Exists(_raw)) File.Copy(_raw, path + ".raw.txt");
        return Strings.SavedFile(Path.GetFileName(path));
    });

    private void SaveImages() => SaveTo(folder => Strings.SavedImages(_images.Export(_rows, folder, _title).Count));

    private void SaveTo(Func<string, string> save)
    {
        try
        {
            var folder = _folder.EnsureCategory(Strings.CategoryScan);
            if (folder is not null) SaveNote = save(folder);
        }
        catch (Exception ex) { Banner.Error(ex.Message); }
    }

    private void OnRunningChanged()
    {
        OnPropertyChanged(nameof(CanEdit));
        StartCommand.RaiseCanExecuteChanged();
        StopCommand.RaiseCanExecuteChanged();
        SaveCsvCommand.RaiseCanExecuteChanged();
        SaveImageCommand.RaiseCanExecuteChanged();
    }
}
