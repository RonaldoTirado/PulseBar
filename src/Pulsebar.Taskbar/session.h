#pragma once

#include <ocidl.h>
#include "taskbar_background.h"
#include "xaml_diagnostics.h"

class HandleSet
{
public:
    bool Add(InstanceHandle handle);
    bool Contains(InstanceHandle handle);
    void Remove(InstanceHandle handle);
    void Clear();

private:
    static constexpr int Capacity = 32;

    int Find(InstanceHandle handle) const;

    SRWLOCK _lock = SRWLOCK_INIT;
    InstanceHandle _items[Capacity] = {};
    int _count = 0;
};

class Session final : public IObjectWithSite, public IVisualTreeServiceCallback2
{
public:
    void* operator new(size_t size) noexcept;
    void operator delete(void* memory) noexcept;

    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID id, void** result) override;
    ULONG STDMETHODCALLTYPE AddRef() override;
    ULONG STDMETHODCALLTYPE Release() override;

    HRESULT STDMETHODCALLTYPE SetSite(IUnknown* site) override;
    HRESULT STDMETHODCALLTYPE GetSite(REFIID id, void** result) override;

    HRESULT STDMETHODCALLTYPE OnVisualTreeChange(
        ParentChildRelation relation, VisualElement element, VisualMutationType mutation) override;
    HRESULT STDMETHODCALLTYPE OnElementStateChanged(InstanceHandle element, int state, LPCWSTR context) override;

private:
    ~Session();

    static DWORD WINAPI RunThread(void* session);

    HRESULT Start(const Command& command);
    void Run();
    void ApplyToAll();
    void Stop();
    void WaitForRelease();
    void ReportIfApplied();
    void ApplyToPanel(InstanceHandle panel);
    void ApplyToShape(InstanceHandle shape, bool isFill);
    HRESULT Change(InstanceHandle element, LPCWSTR property, LPCWSTR type, LPCWSTR value);

    LONG _references = 1;
    IVisualTreeService2* _tree = nullptr;
    Background _background = Background::Normal;
    HANDLE _host = nullptr;
    HANDLE _stop = nullptr;
    HANDLE _applied = nullptr;
    HANDLE _previousStop = nullptr;
    HANDLE _previousThread = nullptr;
    LONG _isApplied = 0;
    HandleSet _controls;
    HandleSet _panels;
};
