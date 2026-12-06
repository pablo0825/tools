using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.ViewModels;

/// <summary>What a page's status banner shows: colour, bold title and plain text.</summary>
public sealed class BannerState : ObservableObject
{
    public BannerKind Kind { get; private set => Set(ref field, value); }
    public string Title { get; private set => Set(ref field, value); } = "";
    public string Text { get; private set => Set(ref field, value); } = "";

    public BannerState(BannerKind kind = BannerKind.Hidden, string title = "") => Show(kind, title);

    public void Show(BannerKind kind, string title, string text = "")
    {
        Kind = kind;
        Title = title;
        Text = text;
    }

    public void Error(string message) => Show(BannerKind.Error, Strings.ErrorTitle, message);
}
