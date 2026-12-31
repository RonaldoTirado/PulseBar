#include "taskbar_background.h"

namespace
{
struct NamedBackground
{
    LPCWSTR prefix;
    Background background;
};

constexpr NamedBackground NamedBackgrounds[] = {
    {L"normal|", Background::Normal},
    {L"transparent|", Background::Transparent},
    {L"black|", Background::Black},
};

bool TryParseProcessId(LPCWSTR text, DWORD* id)
{
    unsigned long long value = 0;
    int length = 0;

    for (; text[length] != L'\0'; length++)
    {
        if (length == 10 || text[length] < L'0' || text[length] > L'9')
        {
            return false;
        }

        value = value * 10 + static_cast<unsigned>(text[length] - L'0');
    }

    *id = static_cast<DWORD>(value);

    return value > 0 && value <= MAXDWORD;
}
}

bool TryParseCommand(LPCWSTR text, Command* command)
{
    if (!text)
    {
        return false;
    }

    for (const auto& named : NamedBackgrounds)
    {
        int length = lstrlenW(named.prefix);

        if (lstrlenW(text) > length && CompareStringOrdinal(text, length, named.prefix, length, FALSE) == CSTR_EQUAL)
        {
            command->background = named.background;
            return TryParseProcessId(text + length, &command->hostId);
        }
    }

    return false;
}
