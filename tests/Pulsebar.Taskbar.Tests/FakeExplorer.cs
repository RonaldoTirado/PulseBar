using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace Pulsebar.Taskbar.Tests;

internal sealed class FakeExplorer
{
    public const ulong Panel = 2;
    public const ulong Fill = 3;
    public const ulong Stroke = 4;

    private const string Rectangle = "Windows.UI.Xaml.Shapes.Rectangle";
    private const string Grid = "Windows.UI.Xaml.Controls.Grid";
    private const string Control = "Taskbar.TaskbarBackground";

    private static readonly Element[] FlyoutElements =
    [
        new(11, 0, Control, "HoverFlyoutBackgroundControl"),
        new(12, 11, Grid, ""),
        new(13, 12, Rectangle, "BackgroundFill"),
        new(14, 12, Rectangle, "BackgroundStroke"),
        new(15, 0, Grid, ""),
        new(16, 15, Rectangle, "BackgroundFill"),
    ];

    public ConcurrentDictionary<(ulong Element, string Property), string> Changes { get; } = new();

    public bool HasTaskbar { get; init; } = true;

    public bool RejectsBrushes { get; init; }

    public IEnumerable<Element> Elements => HasTaskbar ? [.. CreateTaskbar(0), .. FlyoutElements] : FlyoutElements;

    public static IEnumerable<Element> CreateTaskbar(ulong offset)
    {
        return
        [
            new(offset + 1, 0, Control, "BackgroundControl"),
            new(offset + Panel, offset + 1, Grid, ""),
            new(offset + Fill, offset + Panel, Rectangle, "BackgroundFill"),
            new(offset + Stroke, offset + Panel, Rectangle, "BackgroundStroke"),
            new(offset + 5, offset + Panel, Rectangle, "Other"),
        ];
    }

    public sealed record Element(ulong Handle, ulong Parent, string Type, string Name);
}

[ComVisible(true)]
[ClassInterface(ClassInterfaceType.None)]
internal sealed class FakeConnection(FakeExplorer explorer, string data) : IXamlDiagnostics, IVisualTreeService2
{
    private const int Ok = 0;
    private const int Failed = unchecked((int)0x80004005);

    private static readonly string[] Properties = ["Panel.Background", "UIElement.Opacity"];

    private readonly ConcurrentDictionary<ulong, string> _instances = new();
    private int _lastInstance = 100;
    private volatile IVisualTreeServiceCallback? _callback;
    private volatile bool _wasAdvised;

    public bool IsAdvised => _callback is not null;

    public bool WasAdvised => _wasAdvised;

    public void Show(IEnumerable<FakeExplorer.Element> elements)
    {
        foreach (var element in elements)
        {
            var type = Marshal.StringToBSTR(element.Type);
            var name = Marshal.StringToBSTR(element.Name);
            var relation = new ParentChildRelation { Parent = element.Parent, Child = element.Handle };
            var visual = new VisualElement { Handle = element.Handle, Type = type, Name = name };
            _callback!.OnVisualTreeChange(relation, visual, mutation: 0);
            Marshal.FreeBSTR(type);
            Marshal.FreeBSTR(name);
        }
    }

    public int GetInitializationData(out string result)
    {
        result = data;
        return Ok;
    }

    public int AdviseVisualTreeChange(IVisualTreeServiceCallback callback)
    {
        _callback = callback;
        _wasAdvised = true;
        Show(explorer.Elements);
        return Ok;
    }

    public int UnadviseVisualTreeChange(IVisualTreeServiceCallback callback)
    {
        _callback = null;
        return Ok;
    }

    public int CreateInstance(string type, string value, out ulong instance)
    {
        instance = (ulong)Interlocked.Increment(ref _lastInstance);
        _instances[instance] = value;
        return explorer.RejectsBrushes && type.EndsWith("Brush", StringComparison.Ordinal) ? Failed : Ok;
    }

    public int GetPropertyIndex(ulong element, string name, out uint property)
    {
        var index = Array.IndexOf(Properties, name);
        property = (uint)Math.Max(index, 0);
        return index < 0 ? Failed : Ok;
    }

    public int SetProperty(ulong element, ulong value, uint property)
    {
        explorer.Changes[(element, Properties[property])] = _instances[value];
        return Ok;
    }

    public int ClearProperty(ulong element, uint property)
    {
        explorer.Changes.TryRemove((element, Properties[property]), out _);
        return Ok;
    }

    public int GetEnums(nint count, nint enums) => Failed;

    public int GetPropertyValuesChain(ulong element, nint sourceCount, nint sources, nint valueCount, nint values) => Failed;

    public int GetCollectionCount(ulong collection, nint count) => Failed;

    public int GetCollectionElements(ulong collection, uint start, nint count, nint elements) => Failed;

    public int AddChild(ulong parent, ulong child, uint index) => Failed;

    public int RemoveChild(ulong parent, uint index) => Failed;

    public int ClearChildren(ulong parent) => Failed;

    public int GetDispatcher(nint dispatcher) => Failed;

    public int GetUiLayer(nint layer) => Failed;

    public int GetApplication(nint application) => Failed;

    public int GetIInspectableFromHandle(ulong handle, nint instance) => Failed;

    public int GetHandleFromIInspectable(nint instance, nint handle) => Failed;

    public int HitTest(nint area, nint count, nint handles) => Failed;

    public int RegisterInstance(nint instance, nint handle) => Failed;
}
