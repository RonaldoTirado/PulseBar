#include "session.h"

namespace
{
SRWLOCK g_lock = SRWLOCK_INIT;
HANDLE g_currentStop = nullptr;
HANDLE g_currentThread = nullptr;
bool g_isChanged = false;

bool TryBegin(Background background)
{
    AcquireSRWLockExclusive(&g_lock);
    bool canBegin = background == Background::Normal || !g_isChanged;
    g_isChanged = g_isChanged || background != Background::Normal;
    ReleaseSRWLockExclusive(&g_lock);

    return canBegin;
}

void End()
{
    AcquireSRWLockExclusive(&g_lock);
    g_isChanged = false;
    ReleaseSRWLockExclusive(&g_lock);
}

bool Equals(LPCWSTR text, LPCWSTR expected)
{
    return text && CompareStringOrdinal(text, -1, expected, -1, FALSE) == CSTR_EQUAL;
}

void Close(HANDLE handle)
{
    if (handle)
    {
        CloseHandle(handle);
    }
}

HANDLE Duplicate(HANDLE handle)
{
    HANDLE copy = nullptr;
    DuplicateHandle(GetCurrentProcess(), handle, GetCurrentProcess(), &copy, 0, FALSE, DUPLICATE_SAME_ACCESS);

    return copy;
}
}

bool HandleSet::Add(InstanceHandle handle)
{
    AcquireSRWLockExclusive(&_lock);
    bool isKnown = Find(handle) >= 0;
    bool canAdd = !isKnown && _count < Capacity;

    if (canAdd)
    {
        _items[_count++] = handle;
    }

    ReleaseSRWLockExclusive(&_lock);

    return isKnown || canAdd;
}

bool HandleSet::Contains(InstanceHandle handle)
{
    AcquireSRWLockShared(&_lock);
    bool isKnown = Find(handle) >= 0;
    ReleaseSRWLockShared(&_lock);

    return isKnown;
}

void HandleSet::Remove(InstanceHandle handle)
{
    AcquireSRWLockExclusive(&_lock);
    int index = Find(handle);

    if (index >= 0)
    {
        _items[index] = _items[--_count];
    }

    ReleaseSRWLockExclusive(&_lock);
}

void HandleSet::Clear()
{
    AcquireSRWLockExclusive(&_lock);
    _count = 0;
    ReleaseSRWLockExclusive(&_lock);
}

int HandleSet::Find(InstanceHandle handle) const
{
    for (int i = 0; i < _count; i++)
    {
        if (_items[i] == handle)
        {
            return i;
        }
    }

    return -1;
}
void* Session::operator new(size_t size) noexcept
{
    return HeapAlloc(GetProcessHeap(), 0, size);
}

void Session::operator delete(void* memory) noexcept
{
    HeapFree(GetProcessHeap(), 0, memory);
}

Session::~Session()
{
    if (_tree)
    {
        _tree->Release();
    }

    Close(_host);
    Close(_stop);
    Close(_applied);
    Close(_previousStop);
    Close(_previousThread);
}

HRESULT Session::QueryInterface(REFIID id, void** result)
{
    if (!result)
    {
        return E_POINTER;
    }

    *result = nullptr;

    if (IsEqualIID(id, IID_IUnknown) || IsEqualIID(id, IID_IObjectWithSite))
    {
        *result = static_cast<IObjectWithSite*>(this);
    }
    else if (IsEqualIID(id, VisualTreeServiceCallbackId) || IsEqualIID(id, VisualTreeServiceCallback2Id))
    {
        *result = static_cast<IVisualTreeServiceCallback2*>(this);
    }
    else
    {
        return E_NOINTERFACE;
    }

    AddRef();

    return S_OK;
}

ULONG Session::AddRef()
{
    return static_cast<ULONG>(InterlockedIncrement(&_references));
}

ULONG Session::Release()
{
    LONG references = InterlockedDecrement(&_references);

    if (references == 0)
    {
        delete this;
    }

    return static_cast<ULONG>(references);
}

HRESULT Session::SetSite(IUnknown* site)
{
    if (!site)
    {
        return S_OK;
    }

    if (_tree)
    {
        return E_UNEXPECTED;
    }

    IXamlDiagnostics* diagnostics = nullptr;
    HRESULT result = site->QueryInterface(XamlDiagnosticsId, reinterpret_cast<void**>(&diagnostics));

    if (FAILED(result))
    {
        return result;
    }

    BSTR data = nullptr;
    Command command = {};
    result = diagnostics->GetInitializationData(&data);
    diagnostics->Release();

    if (SUCCEEDED(result) && !TryParseCommand(data, &command))
    {
        result = E_INVALIDARG;
    }

    SysFreeString(data);

    if (SUCCEEDED(result))
    {
        result = site->QueryInterface(VisualTreeService2Id, reinterpret_cast<void**>(&_tree));
    }

    return SUCCEEDED(result) ? Start(command) : result;
}

HRESULT Session::GetSite(REFIID, void** result)
{
    if (!result)
    {
        return E_POINTER;
    }

    *result = nullptr;

    return E_NOTIMPL;
}

HRESULT Session::Start(const Command& command)
{
    WCHAR name[64];
    wsprintfW(name, L"Local\\Pulsebar.Taskbar.Applied.%lu", command.hostId);

    _background = command.background;
    _host = OpenProcess(SYNCHRONIZE, FALSE, command.hostId);
    _applied = OpenEventW(EVENT_MODIFY_STATE, FALSE, name);
    _stop = CreateEventW(nullptr, TRUE, FALSE, nullptr);

    if (!_host || !_applied || !_stop)
    {
        return E_ACCESSDENIED;
    }

    HANDLE stop = Duplicate(_stop);

    if (!stop)
    {
        return E_OUTOFMEMORY;
    }

    if (!TryBegin(_background))
    {
        Close(stop);
        return HRESULT_FROM_WIN32(ERROR_BUSY);
    }

    AddRef();
    HANDLE thread = CreateThread(nullptr, 0, RunThread, this, CREATE_SUSPENDED, nullptr);

    if (!thread)
    {
        if (_background != Background::Normal)
        {
            End();
        }

        Release();
        Close(stop);
        return E_OUTOFMEMORY;
    }

    AcquireSRWLockExclusive(&g_lock);
    _previousStop = g_currentStop;
    _previousThread = g_currentThread;
    g_currentStop = stop;
    g_currentThread = thread;
    ResumeThread(thread);
    ReleaseSRWLockExclusive(&g_lock);

    return S_OK;
}

DWORD WINAPI Session::RunThread(void* session)
{
    static_cast<Session*>(session)->Run();
    static_cast<Session*>(session)->Release();

    return 0;
}

void Session::Run()
{
    if (_previousThread)
    {
        SetEvent(_previousStop);
        WaitForSingleObject(_previousThread, INFINITE);
    }

    ApplyToAll();

    if (_background == Background::Normal)
    {
        Stop();
        ReportIfApplied();
        return;
    }

    ReportIfApplied();
    WaitForRelease();
    Stop();
    End();
}

void Session::WaitForRelease()
{
    HANDLE handles[] = {_stop, _host};

    if (WaitForMultipleObjects(2, handles, FALSE, INFINITE) != WAIT_OBJECT_0)
    {
        Stop();
        _background = Background::Normal;
        ApplyToAll();
    }
}

void Session::ReportIfApplied()
{
    if (InterlockedCompareExchange(&_isApplied, 0, 0))
    {
        SetEvent(_applied);
    }
}

void Session::ApplyToAll()
{
    _controls.Clear();
    _panels.Clear();
    _tree->AdviseVisualTreeChange(this);
}

void Session::Stop()
{
    _tree->UnadviseVisualTreeChange(this);
}

HRESULT Session::OnVisualTreeChange(ParentChildRelation relation, VisualElement element, VisualMutationType mutation)
{
    if (mutation == Remove)
    {
        _controls.Remove(element.Handle);
        _panels.Remove(element.Handle);
        return S_OK;
    }

    if (Equals(element.Type, L"Taskbar.TaskbarBackground") && Equals(element.Name, L"BackgroundControl"))
    {
        _controls.Add(element.Handle);
    }
    else if (Equals(element.Type, L"Windows.UI.Xaml.Controls.Grid") && _controls.Contains(relation.Parent))
    {
        ApplyToPanel(element.Handle);
    }
    else if (Equals(element.Type, L"Windows.UI.Xaml.Shapes.Rectangle") && _panels.Contains(relation.Parent))
    {
        bool isFill = Equals(element.Name, L"BackgroundFill");

        if (isFill || Equals(element.Name, L"BackgroundStroke"))
        {
            ApplyToShape(element.Handle, isFill);
        }
    }

    return S_OK;
}

HRESULT Session::OnElementStateChanged(InstanceHandle, int, LPCWSTR)
{
    return S_OK;
}

void Session::ApplyToPanel(InstanceHandle panel)
{
    LPCWSTR color = _background == Background::Black ? L"#FF000000" : nullptr;

    if (SUCCEEDED(Change(panel, L"Panel.Background", L"Windows.UI.Xaml.Media.SolidColorBrush", color)))
    {
        _panels.Add(panel);
    }
}

void Session::ApplyToShape(InstanceHandle shape, bool isFill)
{
    LPCWSTR opacity = _background == Background::Normal ? nullptr : L"0";

    if (SUCCEEDED(Change(shape, L"UIElement.Opacity", L"Windows.Foundation.Double", opacity)) && isFill)
    {
        InterlockedExchange(&_isApplied, 1);
    }
}

HRESULT Session::Change(InstanceHandle element, LPCWSTR property, LPCWSTR type, LPCWSTR value)
{
    unsigned int index = 0;
    HRESULT result = _tree->GetPropertyIndex(element, property, &index);

    if (FAILED(result))
    {
        return result;
    }

    if (!value)
    {
        return _tree->ClearProperty(element, index);
    }

    BSTR typeName = SysAllocString(type);
    BSTR valueText = SysAllocString(value);
    InstanceHandle instance = 0;
    result = typeName && valueText ? _tree->CreateInstance(typeName, valueText, &instance) : E_OUTOFMEMORY;
    SysFreeString(typeName);
    SysFreeString(valueText);

    return SUCCEEDED(result) ? _tree->SetProperty(element, instance, index) : result;
}
