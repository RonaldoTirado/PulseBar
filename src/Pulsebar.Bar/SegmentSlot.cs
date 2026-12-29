using System.ComponentModel;

namespace Pulsebar.Bar;

internal sealed class SegmentSlot(BarSegment segment) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public BarSegment Segment { get; private set; } = segment;

    public void Update(BarSegment segment)
    {
        if (segment == Segment)
        {
            return;
        }

        Segment = segment;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Segment)));
    }
}
