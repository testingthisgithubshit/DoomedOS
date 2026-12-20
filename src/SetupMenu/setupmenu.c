#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <shellapi.h>
#include "branding.h"

#define BTN_INSTALL   0
#define BTN_CMD       1
#define BTN_DISKPART  2
#define BTN_REGEDIT   3
#define BTN_NOTEPAD   4
#define BTN_TASKMGR   5
#define BTN_DRVLOAD   6
#define BTN_RESTART   7
#define BTN_SHUTDOWN  8
#define BTN_COUNT     9

typedef struct {
    int id;
    const wchar_t *label;
    const wchar_t *hint;
    int kind; /* 0 = primary, 1 = tool, 2 = power */
    RECT rc;
} MenuButton;

static MenuButton g_buttons[BTN_COUNT] = {
    { BTN_INSTALL,  L"Install Windows",        L"Enter", 0, {0,0,0,0} },
    { BTN_CMD,      L"Command Prompt",         L"1",     1, {0,0,0,0} },
    { BTN_DISKPART, L"DiskPart",               L"2",     1, {0,0,0,0} },
    { BTN_REGEDIT,  L"Registry Editor",        L"3",     1, {0,0,0,0} },
    { BTN_NOTEPAD,  L"Notepad",                L"4",     1, {0,0,0,0} },
    { BTN_TASKMGR,  L"Task Manager",           L"5",     1, {0,0,0,0} },
    { BTN_DRVLOAD,  L"Load Driver (drvload)",  L"6",     1, {0,0,0,0} },
    { BTN_RESTART,  L"Restart",                L"R",     2, {0,0,0,0} },
    { BTN_SHUTDOWN, L"Shut Down",              L"S",     2, {0,0,0,0} }
};

static int g_hover = -1;
static int g_pressed = -1;
static int g_focus = BTN_INSTALL;
static BOOL g_legacy = FALSE;
static UINT g_dpi = 96;
static wchar_t g_status[160] = L"Ready";

static int S(int px) {
    return MulDiv(px, (int)g_dpi, 96);
}

static BOOL FileExistsW(const wchar_t *path) {
    DWORD attr = GetFileAttributesW(path);
    return (attr != INVALID_FILE_ATTRIBUTES) && !(attr & FILE_ATTRIBUTE_DIRECTORY);
}

static BOOL RunProcessW(wchar_t *cmdLine, BOOL waitForExit) {
    STARTUPINFOW si;
    PROCESS_INFORMATION pi;
    ZeroMemory(&si, sizeof(si));
    ZeroMemory(&pi, sizeof(pi));
    si.cb = sizeof(si);
    if (!CreateProcessW(NULL, cmdLine, NULL, NULL, FALSE, 0, NULL, NULL, &si, &pi)) {
        return FALSE;
    }
    if (waitForExit) {
        WaitForSingleObject(pi.hProcess, INFINITE);
    }
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    return TRUE;
}

static BOOL FindSetupExe(wchar_t *outPath, DWORD cap) {
    wchar_t sysDrive[8] = L"X:";
    DWORD n = GetEnvironmentVariableW(L"SYSTEMDRIVE", sysDrive, 8);
    if (n == 0 || n >= 8) {
        lstrcpyW(sysDrive, L"X:");
    }
    const wchar_t *first = g_legacy ? L"\\sources\\setup.exe" : L"\\setup.exe";
    const wchar_t *second = g_legacy ? L"\\setup.exe" : L"\\sources\\setup.exe";
    wsprintfW(outPath, L"%s%s", sysDrive, first);
    if (FileExistsW(outPath)) return TRUE;
    wsprintfW(outPath, L"%s%s", sysDrive, second);
    if (FileExistsW(outPath)) return TRUE;

    for (wchar_t drive = L'C'; drive <= L'Z'; drive++) {
        if (cap < 32) break;
        wsprintfW(outPath, L"%c:\\sources\\setup.exe", drive);
        if (FileExistsW(outPath)) return TRUE;
    }
    return FALSE;
}

static void ExecuteAction(HWND hwnd, int id) {
    wchar_t cmd[512];
    switch (id) {
        case BTN_INSTALL: {
            wchar_t exe[MAX_PATH];
            if (!FindSetupExe(exe, MAX_PATH)) {
                MessageBoxW(hwnd, L"Windows Setup (setup.exe) could not be found on this media.", PRODUCT_NAME L" Setup Menu", MB_OK | MB_ICONERROR);
                return;
            }
            wsprintfW(cmd, L"\"%s\"", exe);
            ShowWindow(hwnd, SW_HIDE);
            RunProcessW(cmd, TRUE);
            ShowWindow(hwnd, SW_SHOW);
            SetForegroundWindow(hwnd);
            return;
        }
        case BTN_CMD:
            lstrcpyW(cmd, L"cmd.exe /k \"cd /d %SYSTEMDRIVE%\\\"");
            RunProcessW(cmd, FALSE);
            return;
        case BTN_DISKPART:
            lstrcpyW(cmd, L"cmd.exe /k diskpart.exe");
            RunProcessW(cmd, FALSE);
            return;
        case BTN_REGEDIT:
            lstrcpyW(cmd, L"regedit.exe");
            RunProcessW(cmd, FALSE);
            return;
        case BTN_NOTEPAD:
            lstrcpyW(cmd, L"notepad.exe");
            RunProcessW(cmd, FALSE);
            return;
        case BTN_TASKMGR:
            lstrcpyW(cmd, L"taskmgr.exe");
            RunProcessW(cmd, FALSE);
            return;
        case BTN_DRVLOAD:
            lstrcpyW(cmd, L"cmd.exe /k \"echo Load a storage or network driver: & echo   drvload.exe D:\\path\\to\\driver.inf & echo.\"");
            RunProcessW(cmd, FALSE);
            return;
        case BTN_RESTART:
            if (MessageBoxW(hwnd, L"Restart this computer now?", PRODUCT_NAME L" Setup Menu", MB_YESNO | MB_ICONQUESTION) == IDYES) {
                lstrcpyW(cmd, L"wpeutil.exe reboot");
                RunProcessW(cmd, FALSE);
            }
            return;
        case BTN_SHUTDOWN:
            if (MessageBoxW(hwnd, L"Shut down this computer now?", PRODUCT_NAME L" Setup Menu", MB_YESNO | MB_ICONQUESTION) == IDYES) {
                lstrcpyW(cmd, L"wpeutil.exe shutdown");
                RunProcessW(cmd, FALSE);
            }
            return;
        default:
            return;
    }
}

static void LayoutButtons(int w, int h) {
    int pad = S(28);
    int cardL = pad;
    int cardR = w - pad;
    int innerL = cardL + S(24);
    int innerR = cardR - S(24);
    int innerW = innerR - innerL;

    /* Primary Install button */
    int y = S(108);
    int primaryH = S(52);
    SetRect(&g_buttons[BTN_INSTALL].rc, innerL, y, innerR, y + primaryH);

    /* 2-column grid for 6 tools */
    y += primaryH + S(32);
    int gapX = S(12);
    int gapY = S(10);
    int colW = (innerW - gapX) / 2;
    int toolH = S(42);
    for (int i = 0; i < 6; i++) {
        int col = i % 2;
        int row = i / 2;
        int bx = innerL + col * (colW + gapX);
        int by = y + row * (toolH + gapY);
        SetRect(&g_buttons[BTN_CMD + i].rc, bx, by, bx + colW, by + toolH);
    }

    /* Power row at bottom of card */
    int pwrY = h - S(96);
    int pwrH = S(38);
    SetRect(&g_buttons[BTN_RESTART].rc, innerL, pwrY, innerL + colW, pwrY + pwrH);
    SetRect(&g_buttons[BTN_SHUTDOWN].rc, innerL + colW + gapX, pwrY, innerR, pwrY + pwrH);
}

static HFONT MakeFont(int ptHeight, int weight) {
    return CreateFontW(-S(ptHeight), 0, 0, 0, weight, FALSE, FALSE, FALSE,
        DEFAULT_CHARSET, OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY,
        DEFAULT_PITCH | FF_SWISS, L"Segoe UI");
}

static void FillRoundBox(HDC hdc, RECT rc, int radius, COLORREF fill, COLORREF border, int borderW) {
    HBRUSH br = CreateSolidBrush(fill);
    HPEN pen = CreatePen(PS_SOLID, borderW, border);
    HGDIOBJ oldBr = SelectObject(hdc, br);
    HGDIOBJ oldPen = SelectObject(hdc, pen);
    RoundRect(hdc, rc.left, rc.top, rc.right, rc.bottom, radius, radius);
    SelectObject(hdc, oldBr);
    SelectObject(hdc, oldPen);
    DeleteObject(br);
    DeleteObject(pen);
}

static void PaintMenu(HDC hdc, int w, int h) {
    LayoutButtons(w, h);

    /* Background #14161B */
    RECT full = { 0, 0, w, h };
    HBRUSH bg = CreateSolidBrush(RGB(20, 22, 27));
    FillRect(hdc, &full, bg);
    DeleteObject(bg);

    /* Card #1E222B */
    RECT card = { S(28), S(24), w - S(28), h - S(44) };
    FillRoundBox(hdc, card, S(12), RGB(30, 34, 43), RGB(48, 55, 70), 1);

    /* Top accent strip */
    RECT accent = { S(52), S(24), w - S(52), S(27) };
    HBRUSH accBr = CreateSolidBrush(RGB(0, 120, 212));
    FillRect(hdc, &accent, accBr);
    DeleteObject(accBr);

    SetBkMode(hdc, TRANSPARENT);
    HFONT fTitle = MakeFont(22, FW_SEMIBOLD);
    HFONT fSub = MakeFont(13, FW_NORMAL);
    HFONT fSec = MakeFont(11, FW_BOLD);
    HFONT fPrimary = MakeFont(15, FW_SEMIBOLD);
    HFONT fBtn = MakeFont(13, FW_MEDIUM);
    HFONT fHint = MakeFont(11, FW_SEMIBOLD);

    /* Title & Subtitle */
    HGDIOBJ oldFont = SelectObject(hdc, fTitle);
    SetTextColor(hdc, RGB(244, 246, 250));
    RECT rTitle = { S(52), S(40), w - S(52), S(74) };
    DrawTextW(hdc, PRODUCT_NAME L" Setup Menu", -1, &rTitle, DT_LEFT | DT_VCENTER | DT_SINGLELINE);

    SelectObject(hdc, fSub);
    SetTextColor(hdc, RGB(152, 162, 179));
    RECT rSub = { S(52), S(74), w - S(52), S(96) };
    DrawTextW(hdc, g_legacy ? L"Windows PE Setup Environment (Legacy Installer)" : L"Windows PE Setup Environment", -1, &rSub, DT_LEFT | DT_VCENTER | DT_SINGLELINE);

    /* Section label */
    SelectObject(hdc, fSec);
    SetTextColor(hdc, RGB(125, 136, 155));
    RECT rSec = { S(52), S(168), w - S(52), S(188) };
    DrawTextW(hdc, L"SYSTEM TOOLS", -1, &rSec, DT_LEFT | DT_VCENTER | DT_SINGLELINE);

    /* Buttons */
    for (int i = 0; i < BTN_COUNT; i++) {
        MenuButton *b = &g_buttons[i];
        BOOL hov = (g_hover == i);
        BOOL prs = (g_pressed == i);
        BOOL foc = (g_focus == i);

        COLORREF fill, border, fg, hintBg, hintFg;
        if (b->kind == 0) {
            fill = prs ? RGB(0, 90, 158) : hov ? RGB(24, 136, 224) : RGB(0, 120, 212);
            border = foc ? RGB(140, 205, 255) : fill;
            fg = RGB(255, 255, 255);
            hintBg = RGB(0, 92, 164);
            hintFg = RGB(224, 240, 255);
        } else if (b->kind == 2) {
            fill = prs ? RGB(52, 32, 36) : hov ? RGB(68, 43, 49) : RGB(44, 34, 38);
            border = foc ? RGB(214, 108, 122) : RGB(84, 56, 63);
            fg = RGB(240, 218, 222);
            hintBg = RGB(58, 41, 46);
            hintFg = RGB(210, 165, 173);
        } else {
            fill = prs ? RGB(30, 35, 45) : hov ? RGB(49, 57, 73) : RGB(38, 44, 56);
            border = foc ? RGB(0, 120, 212) : RGB(58, 66, 84);
            fg = RGB(232, 237, 245);
            hintBg = RGB(28, 32, 42);
            hintFg = RGB(154, 166, 188);
        }

        FillRoundBox(hdc, b->rc, S(8), fill, border, foc ? 2 : 1);

        SelectObject(hdc, b->kind == 0 ? fPrimary : fBtn);
        SetTextColor(hdc, fg);
        RECT rLbl = b->rc;
        rLbl.left += S(16);
        rLbl.right -= S(58);
        DrawTextW(hdc, b->label, -1, &rLbl, DT_LEFT | DT_VCENTER | DT_SINGLELINE);

        /* Shortcut pill on the right */
        int pillW = (b->kind == 0) ? S(48) : S(26);
        int pillH = S(22);
        int pillY = (b->rc.top + b->rc.bottom - pillH) / 2;
        RECT rPill = { b->rc.right - S(12) - pillW, pillY, b->rc.right - S(12), pillY + pillH };
        FillRoundBox(hdc, rPill, S(5), hintBg, hintBg, 1);
        SelectObject(hdc, fHint);
        SetTextColor(hdc, hintFg);
        DrawTextW(hdc, b->hint, -1, &rPill, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
    }

    /* Footer status bar */
    SelectObject(hdc, fHint);
    SetTextColor(hdc, RGB(130, 140, 158));
    RECT rFoot = { S(32), h - S(36), w - S(32), h - S(10) };
    DrawTextW(hdc, g_status, -1, &rFoot, DT_LEFT | DT_VCENTER | DT_SINGLELINE);

    SelectObject(hdc, oldFont);
    DeleteObject(fTitle);
    DeleteObject(fSub);
    DeleteObject(fSec);
    DeleteObject(fPrimary);
    DeleteObject(fBtn);
    DeleteObject(fHint);
}

static BOOL SaveScreenshotBmp(const wchar_t *path, int w, int h) {
    BITMAPINFO bmi;
    ZeroMemory(&bmi, sizeof(bmi));
    bmi.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
    bmi.bmiHeader.biWidth = w;
    bmi.bmiHeader.biHeight = h;
    bmi.bmiHeader.biPlanes = 1;
    bmi.bmiHeader.biBitCount = 32;
    bmi.bmiHeader.biCompression = BI_RGB;

    void *bits = NULL;
    HDC screen = GetDC(NULL);
    HDC mem = CreateCompatibleDC(screen);
    HBITMAP bmp = CreateDIBSection(screen, &bmi, DIB_RGB_COLORS, &bits, NULL, 0);
    if (!bmp || !bits) {
        if (bmp) DeleteObject(bmp);
        DeleteDC(mem);
        ReleaseDC(NULL, screen);
        return FALSE;
    }
    HGDIOBJ old = SelectObject(mem, bmp);
    PaintMenu(mem, w, h);
    SelectObject(mem, old);

    DWORD imgSize = (DWORD)(w * h * 4);
    BITMAPFILEHEADER bfh;
    ZeroMemory(&bfh, sizeof(bfh));
    bfh.bfType = 0x4D42;
    bfh.bfOffBits = sizeof(BITMAPFILEHEADER) + sizeof(BITMAPINFOHEADER);
    bfh.bfSize = bfh.bfOffBits + imgSize;

    HANDLE f = CreateFileW(path, GENERIC_WRITE, 0, NULL, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, NULL);
    BOOL ok = FALSE;
    if (f != INVALID_HANDLE_VALUE) {
        DWORD written = 0;
        ok = WriteFile(f, &bfh, sizeof(bfh), &written, NULL) &&
             WriteFile(f, &bmi.bmiHeader, sizeof(bmi.bmiHeader), &written, NULL) &&
             WriteFile(f, bits, imgSize, &written, NULL);
        CloseHandle(f);
    }

    DeleteObject(bmp);
    DeleteDC(mem);
    ReleaseDC(NULL, screen);
    return ok;
}

static int HitTest(int x, int y) {
    POINT pt = { x, y };
    for (int i = 0; i < BTN_COUNT; i++) {
        if (PtInRect(&g_buttons[i].rc, pt)) return i;
    }
    return -1;
}

static LRESULT CALLBACK WndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    switch (msg) {
        case WM_PAINT: {
            PAINTSTRUCT ps;
            HDC hdc = BeginPaint(hwnd, &ps);
            RECT rc;
            GetClientRect(hwnd, &rc);
            int w = rc.right - rc.left;
            int h = rc.bottom - rc.top;
            HDC mem = CreateCompatibleDC(hdc);
            HBITMAP bmp = CreateCompatibleBitmap(hdc, w, h);
            HGDIOBJ old = SelectObject(mem, bmp);
            PaintMenu(mem, w, h);
            BitBlt(hdc, 0, 0, w, h, mem, 0, 0, SRCCOPY);
            SelectObject(mem, old);
            DeleteObject(bmp);
            DeleteDC(mem);
            EndPaint(hwnd, &ps);
            return 0;
        }
        case WM_ERASEBKGND:
            return 1;
        case WM_MOUSEMOVE: {
            int x = (short)LOWORD(lp);
            int y = (short)HIWORD(lp);
            int h = HitTest(x, y);
            if (h != g_hover) {
                g_hover = h;
                InvalidateRect(hwnd, NULL, FALSE);
            }
            return 0;
        }
        case WM_LBUTTONDOWN: {
            int x = (short)LOWORD(lp);
            int y = (short)HIWORD(lp);
            int h = HitTest(x, y);
            if (h >= 0) {
                g_pressed = h;
                g_focus = h;
                SetCapture(hwnd);
                InvalidateRect(hwnd, NULL, FALSE);
            }
            return 0;
        }
        case WM_LBUTTONUP: {
            if (g_pressed >= 0) {
                int x = (short)LOWORD(lp);
                int y = (short)HIWORD(lp);
                int hit = HitTest(x, y);
                int id = g_pressed;
                g_pressed = -1;
                ReleaseCapture();
                InvalidateRect(hwnd, NULL, FALSE);
                if (hit == id) ExecuteAction(hwnd, id);
            }
            return 0;
        }
        case WM_KEYDOWN: {
            if (wp == VK_RETURN || wp == VK_SPACE) {
                ExecuteAction(hwnd, g_focus >= 0 ? g_focus : BTN_INSTALL);
                return 0;
            }
            if (wp == VK_TAB || wp == VK_DOWN || wp == VK_RIGHT) {
                g_focus = (g_focus + 1) % BTN_COUNT;
                InvalidateRect(hwnd, NULL, FALSE);
                return 0;
            }
            if (wp == VK_UP || wp == VK_LEFT) {
                g_focus = (g_focus + BTN_COUNT - 1) % BTN_COUNT;
                InvalidateRect(hwnd, NULL, FALSE);
                return 0;
            }
            if (wp >= '1' && wp <= '6') {
                ExecuteAction(hwnd, BTN_CMD + (int)(wp - '1'));
                return 0;
            }
            if (wp == 'R') { ExecuteAction(hwnd, BTN_RESTART); return 0; }
            if (wp == 'S') { ExecuteAction(hwnd, BTN_SHUTDOWN); return 0; }
            return 0;
        }
        case WM_DESTROY:
            PostQuitMessage(0);
            return 0;
        default:
            return DefWindowProcW(hwnd, msg, wp, lp);
    }
}

int WINAPI wWinMain(HINSTANCE hInst, HINSTANCE hPrev, LPWSTR cmdLine, int nShow) {
    (void)hPrev;
    (void)cmdLine;

    /* Per-monitor DPI awareness if supported */
    HMODULE u32 = GetModuleHandleW(L"user32.dll");
    if (u32) {
        typedef BOOL (WINAPI *SetDpiCtxFn)(DPI_AWARENESS_CONTEXT);
        SetDpiCtxFn fn = (SetDpiCtxFn)(void *)GetProcAddress(u32, "SetProcessDpiAwarenessContext");
        if (fn) fn(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
        typedef UINT (WINAPI *GetSysDpiFn)(void);
        GetSysDpiFn dpiFn = (GetSysDpiFn)(void *)GetProcAddress(u32, "GetDpiForSystem");
        if (dpiFn) {
            UINT d = dpiFn();
            if (d >= 96) g_dpi = d;
        }
    }

#if defined(_M_ARM64)
    const wchar_t *arch = L"ARM64";
#else
    const wchar_t *arch = L"x64";
#endif
    wsprintfW(g_status, L"%s v%s  |  WinPE %s  |  Enter: Install  |  1-6: Tools  |  R: Restart  |  S: Shut Down",
        PRODUCT_NAME, PRODUCT_VERSION_STR, arch);

    int argc = 0;
    LPWSTR *argv = CommandLineToArgvW(GetCommandLineW(), &argc);
    const wchar_t *screenshotPath = NULL;
    for (int i = 1; i < argc; i++) {
        if (lstrcmpiW(argv[i], L"--legacy") == 0 || lstrcmpiW(argv[i], L"legacy") == 0) {
            g_legacy = TRUE;
        } else if (lstrcmpiW(argv[i], L"--screenshot") == 0 && i + 1 < argc) {
            screenshotPath = argv[++i];
        }
    }

    int winW = S(680);
    int winH = S(470);

    if (screenshotPath) {
        BOOL ok = SaveScreenshotBmp(screenshotPath, winW, winH);
        if (argv) LocalFree(argv);
        return ok ? 0 : 1;
    }

    WNDCLASSEXW wc;
    ZeroMemory(&wc, sizeof(wc));
    wc.cbSize = sizeof(wc);
    wc.lpfnWndProc = WndProc;
    wc.hInstance = hInst;
    wc.hCursor = LoadCursorW(NULL, IDC_ARROW);
    wc.lpszClassName = L"DoomedOSSetupMenuClass";
    RegisterClassExW(&wc);

    DWORD style = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX;
    RECT adj = { 0, 0, winW, winH };
    AdjustWindowRect(&adj, style, FALSE);
    int outerW = adj.right - adj.left;
    int outerH = adj.bottom - adj.top;
    int sx = (GetSystemMetrics(SM_CXSCREEN) - outerW) / 2;
    int sy = (GetSystemMetrics(SM_CYSCREEN) - outerH) / 2;

    HWND hwnd = CreateWindowExW(0, wc.lpszClassName, PRODUCT_NAME L" Setup Menu", style,
        sx, sy, outerW, outerH, NULL, NULL, hInst, NULL);
    if (!hwnd) {
        if (argv) LocalFree(argv);
        return 1;
    }

    ShowWindow(hwnd, nShow ? nShow : SW_SHOW);
    UpdateWindow(hwnd);

    MSG msg;
    while (GetMessageW(&msg, NULL, 0, 0) > 0) {
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }
    if (argv) LocalFree(argv);
    return (int)msg.wParam;
}
