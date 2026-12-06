using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Core.ViewModels;

/// <summary>Sidebar footer output folder. Starts empty every launch (never remembered).</summary>
public sealed class OutputFolderViewModel : ObservableObject
{
    private readonly IDialogService _dialogs;

    public OutputFolderViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        BrowseCommand = new RelayCommand(() => Browse());
        OpenCommand = new RelayCommand(Open);
    }

    public string Path { get; set => Set(ref field, value); } = "";
    public RelayCommand BrowseCommand { get; }
    public RelayCommand OpenCommand { get; }

    public bool Browse()
    {
        var picked = _dialogs.PickFolder(Path.Length > 0 ? Path : null);
        if (string.IsNullOrEmpty(picked)) return false;
        Path = picked;
        return true;
    }

    /// <summary>Category subfolder for a save, or null when the user cancels the picker.</summary>
    public string? EnsureCategory(string category)
    {
        if (Path.Length == 0 && !Browse()) return null;
        if (!Directory.Exists(Path)) throw new IOException(Strings.FolderMissing);
        return Directory.CreateDirectory(System.IO.Path.Combine(Path, category)).FullName;
    }

    private void Open()
    {
        if (Path.Length == 0 && !Browse()) return;
        _dialogs.OpenFolder(Path);
    }
}
