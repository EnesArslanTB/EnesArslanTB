// fxcb list.txt : compiles many HLSL files with the genuine compiler. Lines: source|entry|target|output|flags(hex)
#include <windows.h>
#include <stdio.h>
#include <stdint.h>
typedef struct ID3D10Blob ID3D10Blob; typedef struct { HRESULT (WINAPI *QI)(ID3D10Blob*, const void*, void**); ULONG (WINAPI *AddRef)(ID3D10Blob*); ULONG (WINAPI *Release)(ID3D10Blob*); void* (WINAPI *Ptr)(ID3D10Blob*); SIZE_T (WINAPI *Size)(ID3D10Blob*); } BlobV; struct ID3D10Blob { BlobV* v; };
typedef HRESULT (WINAPI *Compile)(const void*, SIZE_T, const char*, const void*, void*, const char*, const char*, UINT, UINT, ID3D10Blob**, ID3D10Blob**);
typedef HRESULT (WINAPI *Disasm)(const void*, SIZE_T, UINT, const char*, ID3D10Blob**);
static char* slurp(const char* f, size_t* n) { FILE* h = fopen(f, "rb"); if (!h) return NULL; fseek(h, 0, SEEK_END); *n = ftell(h); fseek(h, 0, SEEK_SET); char* b = malloc(*n + 1); *n = fread(b, 1, *n, h); b[*n] = 0; fclose(h); return b; }
static CRITICAL_SECTION cs; static char** lines; static volatile LONG next_ = 0; static int nl; static Compile comp; static Disasm dis; static int asmOut;
static DWORD WINAPI work(void* p) {
  for (;;) { int i = InterlockedIncrement(&next_) - 1; if (i >= nl) return 0; char* s = _strdup(lines[i]); char* f[5] = {0}; int k = 0; char* q = s; while (q && k < 5) { f[k++] = q; q = strchr(q, '|'); if (q) *q++ = 0; } size_t n; char* t = slurp(f[0], &n); if (!t) { printf("FAIL %s: cannot open\n", f[0]); continue; }
    UINT flags = f[4] ? strtoul(f[4], NULL, 16) : 0; ID3D10Blob *code = NULL, *err = NULL; LARGE_INTEGER a, b, fr; QueryPerformanceFrequency(&fr); QueryPerformanceCounter(&a); HRESULT hr = comp(t, n, f[0], NULL, (void*)1, f[1], f[2], flags, 0, &code, &err); QueryPerformanceCounter(&b); double ms = (b.QuadPart - a.QuadPart) * 1000.0 / fr.QuadPart;
    EnterCriticalSection(&cs); printf("%s %s %s %.0fms", SUCCEEDED(hr) ? "OK" : "FAIL", f[0], f[2], ms); if (code) { printf(" %u bytes", (unsigned)code->v->Size(code)); FILE* o = fopen(f[3], "wb"); fwrite(code->v->Ptr(code), 1, code->v->Size(code), o); fclose(o); } printf("\n"); if (err) printf("%.*s\n", (int)err->v->Size(err) > 6000 ? 6000 : (int)err->v->Size(err), (char*)err->v->Ptr(err)); fflush(stdout); LeaveCriticalSection(&cs);
    if (code && asmOut) { ID3D10Blob* d = NULL; if (SUCCEEDED(dis(code->v->Ptr(code), code->v->Size(code), 0, NULL, &d))) { char nm[600]; snprintf(nm, 600, "%s.asm", f[3]); FILE* o = fopen(nm, "wb"); fwrite(d->v->Ptr(d), 1, d->v->Size(d) - 1, o); fclose(o); d->v->Release(d); } } if (code) code->v->Release(code); if (err) err->v->Release(err); free(t); free(s); }
}
int main(int c, char** v) {
  HMODULE m = LoadLibraryA(v[1]); if (!m) { printf("no compiler: %lu\n", GetLastError()); return 2; } comp = (Compile)GetProcAddress(m, "D3DCompile"); dis = (Disasm)GetProcAddress(m, "D3DDisassemble"); int threads = c > 3 ? atoi(v[3]) : 2; asmOut = c > 4; size_t n; char* t = slurp(v[2], &n); lines = malloc(sizeof(char*) * 100000); for (char* q = strtok(t, "\r\n"); q; q = strtok(NULL, "\r\n")) lines[nl++] = q; InitializeCriticalSection(&cs); HANDLE h[16]; for (int i = 0; i < threads; i++) h[i] = CreateThread(NULL, 64 << 20, work, NULL, 0x10000, NULL); WaitForMultipleObjects(threads, h, TRUE, INFINITE); return 0;
}
