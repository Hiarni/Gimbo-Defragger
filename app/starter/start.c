// Startet Gimbo Defragger (Aufgaben, Startmenü, Win+R, Explorer-Menü, Neustart) und mit --uninstaller dessen Deinstaller ohne die .NET-Variablen des Benutzers. DOTNET_*, COMPlus_*, CORECLR_* und COREHOST_*
// (EventPipe-Ausgabe, Host-Protokoll, Absturzabbild, Profiler, Startup-Hooks) wirken sonst mit Adminrechten, bevor Gimbo selbst etwas tun kann,
// und jedes Programm ohne Adminrechte kann sie in HKCU\Environment setzen.
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <wchar.h>

#pragma comment(lib, "user32.lib")

static const wchar_t* const Prefixes[] = { L"DOTNET_", L"COMPlus_", L"CORECLR_", L"COR_", L"COREHOST_" };

// Aufrufe, die Gimbo selbst oder der Deinstaller macht, und der Zeitplan nachts: dort hält ein Meldungsfenster nur auf
static const wchar_t* const Quiet[] = { L"--restart", L"--deinstallieren", L"--auto" };

static void ShowStartError(const wchar_t* exe, const wchar_t* args, DWORD error)
{
    for (int i = 0; i < (int)(sizeof Quiet / sizeof *Quiet); i++)
        if (wcsstr(args, Quiet[i])) return;
    wchar_t reason[512] = L"";
    FormatMessageW(FORMAT_MESSAGE_FROM_SYSTEM | FORMAT_MESSAGE_IGNORE_INSERTS, NULL, error, 0, reason, 512, NULL);
    BOOL german = PRIMARYLANGID(GetUserDefaultUILanguage()) == LANG_GERMAN;
    static wchar_t text[33000];
    swprintf_s(text, 33000, german ? L"Gimbo Defragger lässt sich nicht starten:\n%s\n\n%s" : L"Gimbo Defragger cannot be started:\n%s\n\n%s", exe, reason);
    MessageBoxW(NULL, text, L"Gimbo Defragger", MB_OK | MB_ICONERROR);
}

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

    // eigene Argumente unverändert weitergeben (Programmname überspringen wie Windows)
    wchar_t* rest = GetCommandLineW();
    if (*rest == L'"') { rest++; while (*rest && *rest != L'"') rest++; if (*rest) rest++; }
    else while (*rest && *rest != L' ' && *rest != L'\t') rest++;
    while (*rest == L' ' || *rest == L'\t') rest++;
    // Eintrag unter „Apps“ (stellt Gimbo um): der Deinstaller älterer Setups startet Gimbo direkt, er und alles, was er startet,
    // erben so die bereinigte Umgebung
    static const wchar_t Uninstaller[] = L"--uninstaller";
    size_t u = wcslen(Uninstaller);
    BOOL uninstall = _wcsnicmp(rest, Uninstaller, u) == 0 && (rest[u] == 0 || rest[u] == L' ' || rest[u] == L'\t');
    if (uninstall)
    {
        rest += u;
        while (*rest == L' ' || *rest == L'\t') rest++;
    }
    wcscpy_s(slash + 1, 32768 - (slash + 1 - exe), uninstall ? L"unins000.exe" : L"Gimbo Defragger.exe");

    size_t len = wcslen(exe) + wcslen(rest) + 4;
    wchar_t* line = (wchar_t*)HeapAlloc(GetProcessHeap(), 0, len * sizeof(wchar_t));
    if (!line) return 1;
    swprintf_s(line, len, L"\"%s\" %s", exe, rest);

    ClearRuntimeVariables();
    // Gimbo läuft im Programmordner (DLL-Suche); relative Pfade auf der Befehlszeile meinen aber den Ordner des Aufrufers
    static wchar_t cwd[32768];
    DWORD c = GetCurrentDirectoryW(32768, cwd);
    SetEnvironmentVariableW(L"GIMBO_CWD", c > 0 && c < 32768 ? cwd : NULL);
    // aus einer Konsole aufgerufen: an sie hängen, damit Gimbo dort Hilfe und Ergebnis ausgibt (es hängt sich an die Konsole seines
    // Aufrufers, also dieses Starters), und auf das Ende warten, um den Exit-Code weiterzugeben
    BOOL console = AttachConsole(ATTACH_PARENT_PROCESS);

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
    if (!CreateProcessW(exe, line, NULL, NULL, FALSE, 0, NULL, dir, &si, &pi))
    {
        DWORD error = GetLastError();
        ShowStartError(exe, rest, error);
        return (int)error;
    }
    CloseHandle(pi.hThread);
    // Deinstallieren: der Deinstaller wartet auf das Aufräumen, bevor er die Dateien löscht; auf ihn selbst (--uninstaller) nie warten,
    // auch nicht aus einer Konsole: der laufende Starter wäre gesperrt und bliebe samt Programmordner stehen
    DWORD code = 0;
    if (((console && !uninstall) || wcsstr(rest, L"--deinstallieren")) && WaitForSingleObject(pi.hProcess, INFINITE) == WAIT_OBJECT_0) GetExitCodeProcess(pi.hProcess, &code);
    CloseHandle(pi.hProcess);
    return (int)code;
}
