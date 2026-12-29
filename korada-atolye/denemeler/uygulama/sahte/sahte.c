// a stand-in for the game's program: what it does stands in davran.txt beside it: "pencere 1500" shows the game's window after 1.5 s, "cik 3221225781" ends with that number, "bekle 0" does nothing for a long time, "gizli 1000 4000" has a window after 1 s that can be seen after 4 more
#include <windows.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
int WINAPI WinMain(HINSTANCE h, HINSTANCE p, LPSTR c, int n) { char w[32] = "pencere"; double v = 500, g = 0; FILE *f = fopen("davran.txt", "r"); if (f) { fscanf(f, "%31s %lf %lf", w, &v, &g); fclose(f); } if (!strcmp(w, "cik")) ExitProcess((UINT)(unsigned long long)v); if (!strcmp(w, "bekle")) { Sleep(200000); return 0; }
  Sleep((DWORD)v); WNDCLASSA k = {0}; k.lpfnWndProc = DefWindowProcA; k.hInstance = h; k.lpszClassName = "Chrome_WidgetWin_1"; k.hbrBackground = (HBRUSH)(COLOR_WINDOW + 1); RegisterClassA(&k); HWND y = CreateWindowA("Chrome_WidgetWin_1", "KAMODA", WS_OVERLAPPEDWINDOW | (g ? 0 : WS_VISIBLE), 60, 60, 500, 300, 0, 0, h, 0); if (g) { Sleep((DWORD)g); ShowWindow(y, SW_SHOW); } DWORD t = GetTickCount(); MSG m; while (GetTickCount() - t < 15000) { while (PeekMessageA(&m, 0, 0, 0, PM_REMOVE)) DispatchMessageA(&m); Sleep(20); } return 0; }
