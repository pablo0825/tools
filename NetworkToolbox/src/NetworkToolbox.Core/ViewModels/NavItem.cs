namespace NetworkToolbox.Core.ViewModels;

/// <summary>One sidebar entry. <see cref="Key"/> is also the screenshot file name.</summary>
public sealed class NavItem(string key, string title, string icon, object page) : ObservableObject
{
    public string Key { get; } = key;
    public string Title { get; } = title;
    public string Icon { get; } = icon;
    public object Page { get; } = page;

    public bool HasDot { get; set => Set(ref field, value); }
}
