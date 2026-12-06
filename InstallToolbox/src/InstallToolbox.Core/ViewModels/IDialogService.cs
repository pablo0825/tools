namespace InstallToolbox.Core.ViewModels;

/// <summary>Message boxes, implemented by the view layer.</summary>
public interface IDialogService
{
    bool Confirm(string message);

    void Inform(string message);
}
