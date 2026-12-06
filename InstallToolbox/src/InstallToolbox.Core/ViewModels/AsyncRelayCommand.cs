namespace InstallToolbox.Core.ViewModels;

/// <summary>Runs an async action; refuses to start again while it is still running.</summary>
public sealed class AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
    : RelayCommand(() => { }, canExecute)
{
    public bool IsRunning { get; private set; }

    public override bool CanExecute(object? parameter) => !IsRunning && base.CanExecute(parameter);

    public override async void Execute(object? parameter) => await ExecuteAsync();

    public async Task ExecuteAsync()
    {
        if (!CanExecute(null)) return;
        SetRunning(true);
        try { await execute(); }
        finally { SetRunning(false); }
    }

    private void SetRunning(bool value)
    {
        IsRunning = value;
        RaiseCanExecuteChanged();
    }
}
