// Startet Gimbo Defragger (Aufgaben, Startmenü, Win+R, Explorer-Menü, Neustart) ohne die .NET-Variablen des Benutzers. DOTNET_*, COMPlus_*, CORECLR_* und COREHOST_*
// (EventPipe-Ausgabe, Host-Protokoll, Absturzabbild, Profiler, Startup-Hooks) wirken sonst mit Adminrechten, bevor Gimbo selbst etwas tun kann,
// und jedes Programm ohne Adminrechte kann sie in HKCU\Environment setzen.
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <wchar.h>

static const wchar_t* const Prefixes[] = { L"DOTNET_", L"COMPlus_", L"CORECLR_", L"COR_", L"COREHOST_" };

static void ClearRuntimeVariables(void)
{
    wchar_t* block = GetEnvironmentStringsW();
    if (!block) return;
    // eine Kopie: Löschen während des Durchlaufs ändert sie nicht
    for (wchar_t* e = block; *e; e += wcslen(e) + 1)
    {
        for (int i = 0; i < (int)(sizeof Prefixes / sizeof *Prefixes); i++)
        {
            if (_wcsnicmp(e, Prefixes[i], wcslen(Prefixes[i])) != 0) continue;
            wchar_t* eq = wcschr(e, L'=');
            if (!eq) break;
            *eq = 0;
            SetEnvironmentVariableW(e, NULL);
            *eq = L'=';
            break;
        }
    }
    FreeEnvironmentStringsW(block);
}

int WINAPI wWinMain(HINSTANCE inst, HINSTANCE prev, PWSTR args, int show)
{
    (void)inst; (void)prev; (void)args; (void)show;
    static wchar_t exe[32768];
    DWORD n = GetModuleFileNameW(NULL, exe, 32768);
    if (n == 0 || n >= 32768 - 32) return 1;
    wchar_t* slash = wcsrchr(exe, L'\\');
    if (!slash) return 1;
    wcscpy_s(slash + 1, 32768 - (slash + 1 - exe), L"Gimbo Defragger.exe");

    // eigene Argumente unverändert weitergeben (Programmname überspringen wie Windows)
    wchar_t* rest = GetCommandLineW();
    if (*rest == L'"') { rest++; while (*rest && *rest != L'"') rest++; if (*rest) rest++; }
    else while (*rest && *rest != L' ' && *rest != L'\t') rest++;
    while (*rest == L' ' || *rest == L'\t') rest++;

    size_t len = wcslen(exe) + wcslen(rest) + 4;
    wchar_t* line = (wchar_t*)HeapAlloc(GetProcessHeap(), 0, len * sizeof(wchar_t));
    if (!line) return 1;
    swprintf_s(line, len, L"\"%s\" %s", exe, rest);

    ClearRuntimeVariables();

    wchar_t dir[32768];
    wcscpy_s(dir, 32768, exe);
    *wcsrchr(dir, L'\\') = 0;
    // wie gestartet (Verknüpfung, „Minimiert“): weitergeben, damit Taskleiste und Anheften zur Verknüpfung passen
    STARTUPINFOW own, si = { sizeof si };
    GetStartupInfoW(&own);
    si.dwFlags = own.dwFlags & (STARTF_USESHOWWINDOW | STARTF_TITLEISLINKNAME | STARTF_TITLEISAPPID | STARTF_PREVENTPINNING);
    si.wShowWindow = own.wShowWindow;
    si.lpTitle = own.lpTitle;
    PROCESS_INFORMATION pi;
    if (!CreateProcessW(exe, line, NULL, NULL, FALSE, 0, NULL, dir, &si, &pi)) return (int)GetLastError();
    CloseHandle(pi.hThread);
    // Deinstallieren: der Deinstaller wartet auf das Aufräumen, bevor er die Dateien löscht
    DWORD code = 0;
    if (wcsstr(rest, L"--deinstallieren") && WaitForSingleObject(pi.hProcess, INFINITE) == WAIT_OBJECT_0) GetExitCodeProcess(pi.hProcess, &code);
    CloseHandle(pi.hProcess);
    return (int)code;
}
