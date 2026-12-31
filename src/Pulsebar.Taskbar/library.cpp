#include "session.h"

namespace
{
constexpr CLSID SessionClass = {0x2F7C1B64, 0x9A3E, 0x4D58, {0xB1, 0x07, 0x6C, 0xE4, 0x52, 0x8D, 0x3A, 0x91}};

class SessionFactory final : public IClassFactory
{
public:
    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID id, void** result) override
    {
        if (!result)
        {
            return E_POINTER;
        }

        bool isSupported = IsEqualIID(id, IID_IUnknown) || IsEqualIID(id, IID_IClassFactory);
        *result = isSupported ? this : nullptr;

        return isSupported ? S_OK : E_NOINTERFACE;
    }

    ULONG STDMETHODCALLTYPE AddRef() override
    {
        return 2;
    }

    ULONG STDMETHODCALLTYPE Release() override
    {
        return 1;
    }

    HRESULT STDMETHODCALLTYPE CreateInstance(IUnknown* outer, REFIID id, void** result) override
    {
        if (!result)
        {
            return E_POINTER;
        }

        *result = nullptr;

        if (outer)
        {
            return CLASS_E_NOAGGREGATION;
        }

        Session* session = new Session();

        if (!session)
        {
            return E_OUTOFMEMORY;
        }

        HRESULT found = session->QueryInterface(id, result);
        session->Release();

        return found;
    }

    HRESULT STDMETHODCALLTYPE LockServer(BOOL) override
    {
        return S_OK;
    }
};

constinit SessionFactory g_factory;
}

STDAPI DllGetClassObject(REFCLSID type, REFIID id, void** result)
{
    if (!result)
    {
        return E_POINTER;
    }

    *result = nullptr;

    return IsEqualCLSID(type, SessionClass) ? g_factory.QueryInterface(id, result) : CLASS_E_CLASSNOTAVAILABLE;
}

STDAPI DllCanUnloadNow()
{
    return S_FALSE;
}

BOOL APIENTRY DllMain(HMODULE module, DWORD reason, void*)
{
    if (reason == DLL_PROCESS_ATTACH)
    {
        DisableThreadLibraryCalls(module);
    }

    return TRUE;
}
