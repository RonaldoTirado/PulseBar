#pragma once

#include <windows.h>

enum class Background
{
    Normal,
    Transparent,
    Black,
};

struct Command
{
    Background background;
    DWORD hostId;
};

bool TryParseCommand(LPCWSTR text, Command* command);
