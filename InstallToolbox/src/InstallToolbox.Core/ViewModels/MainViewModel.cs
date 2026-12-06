using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Core.ViewModels;

/// <summary>State and commands of the main page.</summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly IDetectionService _detection;
    private bool _isIdle = true;
    private bool _isNpcapNeeded;
    private string _statusText = "";

    public MainViewModel(IReadOnlyList<Package> catalog, IDetectionService detection)
    {
        _detection = detection;
        Rows = [.. catalog.Select(p => new PackageRowViewModel(p, _ => Task.CompletedTask, _ => Task.CompletedTask))];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => IsIdle);
        foreach (var row in Rows) row.PropertyChanged += (_, _) => OnPropertyChanged(nameof(AllMissingSelected));
    }

    public IReadOnlyList<PackageRowViewModel> Rows { get; }
    public AsyncRelayCommand RefreshCommand { get; }

    public string InstalledCountText => Strings.InstalledCount(Rows.Count(r => r.IsInstalled));
    public string MissingCountText => Strings.MissingCount(MissingRows.Count);
    public bool HasMissing => MissingRows.Count > 0;
    public bool IsNpcapNeeded { get => _isNpcapNeeded; private set => SetProperty(ref _isNpcapNeeded, value); }
    public bool HasStatusText => _statusText.Length > 0;

    public bool IsIdle
    {
        get => _isIdle;
        private set { if (SetProperty(ref _isIdle, value)) OnIdleChanged(); }
    }

    public string StatusText
    {
        get => _statusText;
        private set { if (SetProperty(ref _statusText, value)) OnPropertyChanged(nameof(HasStatusText)); }
    }

    /// <summary>Header checkbox: checks or clears every row that is not installed.</summary>
    public bool AllMissingSelected
    {
        get => MissingRows.Count > 0 && MissingRows.All(r => r.IsChecked);
        set
        {
            foreach (var row in MissingRows) row.IsChecked = value;
            OnPropertyChanged();
        }
    }

    private List<PackageRowViewModel> MissingRows => [.. Rows.Where(r => r.IsMissing)];

    public Task InitializeAsync() => DetectAsync();

    private Task RefreshAsync() => DetectAsync();

    private async Task DetectAsync()
    {
        var states = await _detection.DetectAsync();
        foreach (var row in Rows) row.SetState(states.GetValueOrDefault(row.Package.Id) ?? PackageState.Missing(row.Package.Id));
        IsNpcapNeeded = IsWiresharkInstalled() && !_detection.IsNpcapInstalled();
        OnPropertyChanged(nameof(InstalledCountText));
        OnPropertyChanged(nameof(MissingCountText));
        OnPropertyChanged(nameof(HasMissing));
    }

    private bool IsWiresharkInstalled() => Rows.Any(r => r.Package.Id == PackageCatalog.WiresharkId && r.IsInstalled);

    private void OnIdleChanged()
    {
        foreach (var row in Rows) row.SetIdle(IsIdle);
        RefreshCommand.RaiseCanExecuteChanged();
    }
}
