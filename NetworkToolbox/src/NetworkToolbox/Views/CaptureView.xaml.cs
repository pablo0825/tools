using System.Collections.Specialized;
using System.Windows.Controls;
using System.Windows.Threading;

namespace NetworkToolbox.Views;

public partial class CaptureView : UserControl
{
    private bool _scrollQueued;

    public CaptureView()
    {
        InitializeComponent();
        ((INotifyCollectionChanged)PacketGrid.Items).CollectionChanged += (_, _) => QueueScrollToEnd();
    }

    /// <summary>The preview is replaced in bulk; scroll once after the batch, not per row.</summary>
    private void QueueScrollToEnd()
    {
        if (_scrollQueued) return;
        _scrollQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            _scrollQueued = false;
            if (PacketGrid.Items.Count > 0) PacketGrid.ScrollIntoView(PacketGrid.Items[^1]);
        });
    }
}
