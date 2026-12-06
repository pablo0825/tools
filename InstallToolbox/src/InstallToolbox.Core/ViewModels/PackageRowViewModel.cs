using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.ViewModels;

/// <summary>One row of the package table.</summary>
public sealed class PackageRowViewModel : ObservableObject
{
    private PackageState _state;
    private VersionResult? _latest;
    private bool _isChecking;
    private bool _isChecked;
    private bool _isIdle = true;

    public PackageRowViewModel(Package package, Func<PackageRowViewModel, Task> install, Func<PackageRowViewModel, Task> remove)
    {
        Package = package;
        _state = PackageState.Missing(package.Id);
        InstallCommand = new AsyncRelayCommand(() => install(this), () => _isIdle && IsMissing && LatestVersion != null);
        RemoveCommand = new AsyncRelayCommand(() => remove(this), () => _isIdle && IsInstalled);
    }

    public Package Package { get; }
    public PackageState State => _state;
    public AsyncRelayCommand InstallCommand { get; }
    public AsyncRelayCommand RemoveCommand { get; }

    public string Name => Package.Name;
    public bool IsInstalled => _state.Installed;
    public bool IsMissing => !_state.Installed;
    public bool IsSelectable => IsMissing && _isIdle;
    public string? LatestVersion => _latest?.Version;
    public string VersionText => IsInstalled ? _state.Version : LatestVersion ?? MissingVersionText;
    public string? VersionTip => IsInstalled || string.IsNullOrEmpty(_latest?.Error) ? null : _latest.Error;
    public string StatusText => IsInstalled ? Strings.StatusInstalled : Strings.StatusMissing;
    public string SelectTip => Strings.SelectPackage(Name);
    public string InstallTip => Strings.InstallPackage(Name);
    public string RemoveTip => Strings.RemovePackage(Name);

    public bool IsChecked
    {
        get => _isChecked;
        set => SetProperty(ref _isChecked, value && IsMissing);
    }

    private string MissingVersionText => _isChecking ? Strings.VersionChecking : Strings.VersionUnknown;

    public void SetState(PackageState state)
    {
        _state = state;
        if (state.Installed) IsChecked = false;
        RaiseAll();
    }

    public void SetLatest(VersionResult? latest)
    {
        _latest = latest;
        RaiseAll();
    }

    public void SetChecking(bool checking)
    {
        _isChecking = checking;
        RaiseAll();
    }

    public void SetIdle(bool idle)
    {
        _isIdle = idle;
        RaiseAll();
    }

    private void RaiseAll()
    {
        OnPropertyChanged(string.Empty);
        InstallCommand.RaiseCanExecuteChanged();
        RemoveCommand.RaiseCanExecuteChanged();
    }
}
