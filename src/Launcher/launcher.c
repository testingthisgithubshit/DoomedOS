/*
 * Top-level launcher: the only file at the root of the release folder.
 *
 *   <Product>.exe          this program (native, static CRT, no runtime needed)
 *   lib\<Product>.App.exe  the real .NET/WinUI app plus every runtime and Windows App SDK file
 *
 * It starts lib\<Product>.App.exe with the original arguments, the caller's working directory, the same
 * standard handles (so redirected CLI output still works) and show state, waits for it and returns its exit code.
 * The launcher manifest requires administrator approval, so there is exactly one UAC prompt and the app inherits
 * the elevated token. PRODUCT_NAME comes from branding.h, generated from Branding.props by scripts/package.ps1.
 */
#define WIN32_LEAN_AND_MEAN
#ifndef UNICODE
#define UNICODE
#endif
#ifndef _UNICODE
#define _UNICODE
#endif
#include <windows.h>
#include <shellapi.h>
#include "branding.h"

#define PATH_CHARS 32768
#define LAUNCH_FAILED 3

static wchar_t target[PATH_CHARS];

/* Returns the arguments after the program name, using the same program-name rule as CommandLineToArgvW. */
static const wchar_t *ArgumentTail(const wchar_t *p)
{
    if (*p == L'"') { p++; while (*p && *p != L'"') p++; if (*p) p++; }
    else { while (*p && *p != L' ' && *p != L'\t') p++; }
    while (*p == L' ' || *p == L'\t') p++;
    return p;
}

static BOOL Usable(HANDLE handle) { return handle != NULL && handle != INVALID_HANDLE_VALUE; }

static int Fail(BOOL cli, const wchar_t *what, DWORD code)
{
    wchar_t message[1024];
    wsprintfW(message, L"%s could not start: %s (error %lu).\r\nKeep %s.exe next to its lib folder; the exe does not work on its own.\r\n",
        PRODUCT_NAME, what, code, PRODUCT_NAME);
    HANDLE error = GetStdHandle(STD_ERROR_HANDLE);
    if (cli && Usable(error))
    {
        char utf8[4096];
        int bytes = WideCharToMultiByte(CP_UTF8, 0, message, -1, utf8, (int)sizeof utf8, NULL, NULL);
        DWORD written;
        if (bytes > 1) WriteFile(error, utf8, (DWORD)(bytes - 1), &written, NULL);
    }
    else MessageBoxW(NULL, message, PRODUCT_NAME, MB_OK | MB_ICONERROR);
    return LAUNCH_FAILED;
}

static int WaitFor(HANDLE process)
{
    DWORD code = LAUNCH_FAILED;
    WaitForSingleObject(process, INFINITE);
    if (!GetExitCodeProcess(process, &code)) code = LAUNCH_FAILED;
    CloseHandle(process);
    return (int)code;
}

int WINAPI wWinMain(HINSTANCE instance, HINSTANCE previous, PWSTR commandLine, int show)
{
    UNREFERENCED_PARAMETER(instance); UNREFERENCED_PARAMETER(previous); UNREFERENCED_PARAMETER(commandLine); UNREFERENCED_PARAMETER(show);
    const wchar_t *arguments = ArgumentTail(GetCommandLineW());
    BOOL cli = arguments[0] == L'-' || arguments[0] == L'/';
    /* Headless mode: join the caller's console so the app (which attaches to its parent's console) can print. */
    if (cli && !Usable(GetStdHandle(STD_OUTPUT_HANDLE))) AttachConsole(ATTACH_PARENT_PROCESS);

    DWORD length = GetModuleFileNameW(NULL, target, PATH_CHARS);
    if (length == 0 || length >= PATH_CHARS) return Fail(cli, L"cannot read its own path", GetLastError());
    wchar_t *slash = target + length;
    while (slash > target && *slash != L'\\') slash--;
    const wchar_t *relative = L"\\lib\\" PRODUCT_NAME L".App.exe";
    if ((size_t)(slash - target) + (size_t)lstrlenW(relative) + 1 > PATH_CHARS) return Fail(cli, L"path too long", ERROR_FILENAME_EXCED_RANGE);
    lstrcpyW(slash, relative);
    if (GetFileAttributesW(target) == INVALID_FILE_ATTRIBUTES) return Fail(cli, target, GetLastError());

    size_t size = (size_t)lstrlenW(target) + (size_t)lstrlenW(arguments) + 4;
    wchar_t *childLine = (wchar_t *)HeapAlloc(GetProcessHeap(), HEAP_ZERO_MEMORY, size * sizeof(wchar_t));
    if (!childLine) return Fail(cli, L"out of memory", ERROR_OUTOFMEMORY);
    lstrcpyW(childLine, L"\"");
    lstrcatW(childLine, target);
    lstrcatW(childLine, L"\"");
    if (arguments[0]) { lstrcatW(childLine, L" "); lstrcatW(childLine, arguments); }

    STARTUPINFOW own = { sizeof own };
    GetStartupInfoW(&own);
    STARTUPINFOW startup = { sizeof startup };
    if (own.dwFlags & STARTF_USESHOWWINDOW) { startup.dwFlags |= STARTF_USESHOWWINDOW; startup.wShowWindow = own.wShowWindow; }
    HANDLE input = GetStdHandle(STD_INPUT_HANDLE), output = GetStdHandle(STD_OUTPUT_HANDLE), error = GetStdHandle(STD_ERROR_HANDLE);
    BOOL redirected = (own.dwFlags & STARTF_USESTDHANDLES) != 0 && (Usable(output) || Usable(error));
    if (redirected)
    {
        startup.dwFlags |= STARTF_USESTDHANDLES;
        startup.hStdInput = input; startup.hStdOutput = output; startup.hStdError = error;
    }

    AllowSetForegroundWindow(ASFW_ANY);
    PROCESS_INFORMATION process = { 0 };
    if (CreateProcessW(target, childLine, NULL, NULL, redirected, 0, NULL, NULL, &startup, &process))
    {
        CloseHandle(process.hThread);
        return WaitFor(process.hProcess);
    }
    DWORD failure = GetLastError();
    if (failure == ERROR_ELEVATION_REQUIRED)
    {
        /* Only reachable if the launcher itself was started without elevation (manifest ignored). */
        SHELLEXECUTEINFOW elevate = { sizeof elevate };
        elevate.fMask = SEE_MASK_NOCLOSEPROCESS | SEE_MASK_FLAG_NO_UI;
        elevate.lpVerb = L"runas";
        elevate.lpFile = target;
        elevate.lpParameters = arguments;
        elevate.nShow = (own.dwFlags & STARTF_USESHOWWINDOW) ? own.wShowWindow : SW_SHOWNORMAL;
        if (ShellExecuteExW(&elevate) && elevate.hProcess) return WaitFor(elevate.hProcess);
        failure = GetLastError();
    }
    return Fail(cli, L"cannot start lib\\" PRODUCT_NAME L".App.exe", failure);
}
