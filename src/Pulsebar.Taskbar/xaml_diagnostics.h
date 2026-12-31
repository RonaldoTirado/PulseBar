#pragma once

#include <windows.h>
#include <inspectable.h>

using InstanceHandle = unsigned __int64;

struct SourceInfo
{
    BSTR FileName;
    unsigned int LineNumber;
    unsigned int ColumnNumber;
    unsigned int CharPosition;
    BSTR Hash;
};

struct VisualElement
{
    InstanceHandle Handle;
    SourceInfo Source;
    BSTR Type;
    BSTR Name;
    unsigned int ChildCount;
};

struct ParentChildRelation
{
    InstanceHandle Parent;
    InstanceHandle Child;
    unsigned int ChildIndex;
};

enum VisualMutationType
{
    Add,
    Remove,
};

struct IVisualTreeServiceCallback : IUnknown
{
    virtual HRESULT STDMETHODCALLTYPE OnVisualTreeChange(
        ParentChildRelation relation, VisualElement element, VisualMutationType mutation) = 0;
};

struct IVisualTreeServiceCallback2 : IVisualTreeServiceCallback
{
    virtual HRESULT STDMETHODCALLTYPE OnElementStateChanged(InstanceHandle element, int state, LPCWSTR context) = 0;
};

struct IVisualTreeService2 : IUnknown
{
    virtual HRESULT STDMETHODCALLTYPE AdviseVisualTreeChange(IVisualTreeServiceCallback* callback) = 0;
    virtual HRESULT STDMETHODCALLTYPE UnadviseVisualTreeChange(IVisualTreeServiceCallback* callback) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetEnums(unsigned int* count, void** enums) = 0;
    virtual HRESULT STDMETHODCALLTYPE CreateInstance(BSTR type, BSTR value, InstanceHandle* instance) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetPropertyValuesChain(
        InstanceHandle element, unsigned int* sourceCount, void** sources, unsigned int* valueCount, void** values) = 0;
    virtual HRESULT STDMETHODCALLTYPE SetProperty(InstanceHandle element, InstanceHandle value, unsigned int property) = 0;
    virtual HRESULT STDMETHODCALLTYPE ClearProperty(InstanceHandle element, unsigned int property) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetCollectionCount(InstanceHandle collection, unsigned int* count) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetCollectionElements(
        InstanceHandle collection, unsigned int start, unsigned int* count, void** elements) = 0;
    virtual HRESULT STDMETHODCALLTYPE AddChild(InstanceHandle parent, InstanceHandle child, unsigned int index) = 0;
    virtual HRESULT STDMETHODCALLTYPE RemoveChild(InstanceHandle parent, unsigned int index) = 0;
    virtual HRESULT STDMETHODCALLTYPE ClearChildren(InstanceHandle parent) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetPropertyIndex(InstanceHandle element, LPCWSTR name, unsigned int* property) = 0;
};

struct IXamlDiagnostics : IUnknown
{
    virtual HRESULT STDMETHODCALLTYPE GetDispatcher(IInspectable** dispatcher) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetUiLayer(IInspectable** layer) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetApplication(IInspectable** application) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetIInspectableFromHandle(InstanceHandle handle, IInspectable** instance) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetHandleFromIInspectable(IInspectable* instance, InstanceHandle* handle) = 0;
    virtual HRESULT STDMETHODCALLTYPE HitTest(RECT area, unsigned int* count, InstanceHandle** handles) = 0;
    virtual HRESULT STDMETHODCALLTYPE RegisterInstance(IInspectable* instance, InstanceHandle* handle) = 0;
    virtual HRESULT STDMETHODCALLTYPE GetInitializationData(BSTR* data) = 0;
};

inline constexpr IID VisualTreeServiceCallbackId =
    {0xAA7A8931, 0x80E4, 0x4FEC, {0x8F, 0x3B, 0x55, 0x3F, 0x87, 0xB4, 0x96, 0x6E}};
inline constexpr IID VisualTreeServiceCallback2Id =
    {0xBAD9EB88, 0xAE77, 0x4397, {0xB9, 0x48, 0x5F, 0xA2, 0xDB, 0x0A, 0x19, 0xEA}};
inline constexpr IID VisualTreeService2Id =
    {0x130F5136, 0xEC43, 0x4F61, {0x89, 0xC7, 0x98, 0x01, 0xA3, 0x6D, 0x2E, 0x95}};
inline constexpr IID XamlDiagnosticsId =
    {0x18C9E2B6, 0x3F43, 0x4116, {0x9F, 0x2B, 0xFF, 0x93, 0x5D, 0x77, 0x70, 0xD2}};
