using System.Runtime.InteropServices;

namespace Pulsebar.Taskbar.Tests;

[StructLayout(LayoutKind.Sequential)]
internal struct ParentChildRelation
{
    public ulong Parent;
    public ulong Child;
    public uint ChildIndex;
}

[StructLayout(LayoutKind.Sequential)]
internal struct VisualElement
{
    public ulong Handle;
    public nint FileName;
    public uint LineNumber;
    public uint ColumnNumber;
    public uint CharPosition;
    public nint Hash;
    public nint Type;
    public nint Name;
    public uint ChildCount;
}

[ComImport]
[Guid("AA7A8931-80E4-4FEC-8F3B-553F87B4966E")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IVisualTreeServiceCallback
{
    [PreserveSig]
    int OnVisualTreeChange(ParentChildRelation relation, VisualElement element, int mutation);
}

[ComImport]
[Guid("130F5136-EC43-4F61-89C7-9801A36D2E95")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IVisualTreeService2
{
    [PreserveSig]
    int AdviseVisualTreeChange(IVisualTreeServiceCallback callback);

    [PreserveSig]
    int UnadviseVisualTreeChange(IVisualTreeServiceCallback callback);

    [PreserveSig]
    int GetEnums(nint count, nint enums);

    [PreserveSig]
    int CreateInstance(
        [MarshalAs(UnmanagedType.BStr)] string type,
        [MarshalAs(UnmanagedType.BStr)] string value,
        out ulong instance);

    [PreserveSig]
    int GetPropertyValuesChain(ulong element, nint sourceCount, nint sources, nint valueCount, nint values);

    [PreserveSig]
    int SetProperty(ulong element, ulong value, uint property);

    [PreserveSig]
    int ClearProperty(ulong element, uint property);

    [PreserveSig]
    int GetCollectionCount(ulong collection, nint count);

    [PreserveSig]
    int GetCollectionElements(ulong collection, uint start, nint count, nint elements);

    [PreserveSig]
    int AddChild(ulong parent, ulong child, uint index);

    [PreserveSig]
    int RemoveChild(ulong parent, uint index);

    [PreserveSig]
    int ClearChildren(ulong parent);

    [PreserveSig]
    int GetPropertyIndex(ulong element, [MarshalAs(UnmanagedType.LPWStr)] string name, out uint property);
}

[ComImport]
[Guid("18C9E2B6-3F43-4116-9F2B-FF935D7770D2")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IXamlDiagnostics
{
    [PreserveSig]
    int GetDispatcher(nint dispatcher);

    [PreserveSig]
    int GetUiLayer(nint layer);

    [PreserveSig]
    int GetApplication(nint application);

    [PreserveSig]
    int GetIInspectableFromHandle(ulong handle, nint instance);

    [PreserveSig]
    int GetHandleFromIInspectable(nint instance, nint handle);

    [PreserveSig]
    int HitTest(nint area, nint count, nint handles);

    [PreserveSig]
    int RegisterInstance(nint instance, nint handle);

    [PreserveSig]
    int GetInitializationData([MarshalAs(UnmanagedType.BStr)] out string data);
}

[ComImport]
[Guid("FC4801A3-2BA9-11CF-A229-00AA003D7352")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IObjectWithSite
{
    [PreserveSig]
    int SetSite([MarshalAs(UnmanagedType.IUnknown)] object? site);
}

[ComImport]
[Guid("00000001-0000-0000-C000-000000000046")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IClassFactory
{
    [PreserveSig]
    int CreateInstance(nint outer, in Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object? instance);
}
