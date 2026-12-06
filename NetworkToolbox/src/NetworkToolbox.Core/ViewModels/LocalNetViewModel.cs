using System.Collections.ObjectModel;
using System.Text;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Core.ViewModels;

public sealed class LocalNetViewModel : ObservableObject
{
    private readonly INetworkInfo _network;
    private readonly IpconfigService _ipconfig;
    private readonly OutputFolderViewModel _folder;
    private IReadOnlyList<AdapterInfo> _all = [];
    private string _ipconfigText = "";

    public LocalNetViewModel(INetworkInfo network, IpconfigService ipconfig, OutputFolderViewModel folder)
    {
        (_network, _ipconfig, _folder) = (network, ipconfig, folder);
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        SaveCommand = new RelayCommand(Save);
    }

    public ObservableCollection<AdapterInfo> Rows { get; } = [];
    public BannerState Banner { get; } = new();
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand SaveCommand { get; }

    public bool ShowAll
    {
        get;
        set { if (Set(ref field, value)) ApplyFilter(); }
    }

    public async Task RefreshAsync()
    {
        try
        {
            _all = _network.GetAdapters();
            ApplyFilter();
            _ipconfigText = await _ipconfig.ReadAllAsync(CancellationToken.None);
            Banner.Show(BannerKind.Hidden, "");
        }
        catch (Exception ex) { Banner.Error(ex.Message); }
    }

    private void ApplyFilter()
    {
        Rows.Clear();
        foreach (var adapter in AdapterOrder.ForDisplay(_all, ShowAll)) Rows.Add(adapter);
    }

    private void Save()
    {
        try
        {
            var folder = _folder.EnsureCategory(Strings.CategoryLocalNet);
            if (folder is null) return;
            var path = OutputPaths.New(folder, "ipconfig", "txt");
            File.WriteAllText(path, LocalNetReport.Format(AdapterOrder.ForDisplay(_all, true), _ipconfigText, DateTime.Now), Encoding.UTF8);
            Banner.Show(BannerKind.Done, Strings.SavedTitle, Path.GetFileName(path));
        }
        catch (Exception ex) { Banner.Error(ex.Message); }
    }
}
