// Builds the shader pairs of a folder with the phone driver in use and prints what the driver says about each: dene <folder>
// A pair is N.vs + N.fs. Statistics arrive through KHR_debug (shader-db lines).
#include <EGL/egl.h>
#include <EGL/eglext.h>
#include <GLES3/gl31.h>
#include <GLES2/gl2ext.h>
#include <dirent.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <fcntl.h>

static const char *now = "";
static void msg(GLenum src, GLenum type, GLuint id, GLenum sev, GLsizei len, const GLchar *m, const void *u) { printf("  [%s] %s\n", now, m); }
static char *rd(const char *p) { FILE *f = fopen(p, "rb"); if (!f) return NULL; fseek(f, 0, SEEK_END); long n = ftell(f); rewind(f); char *b = malloc(n + 1); n = fread(b, 1, n, f); b[n] = 0; fclose(f); return b; }
static GLuint sh(GLenum t, const char *s, const char *n) { GLuint o = glCreateShader(t); glShaderSource(o, 1, &s, NULL); glCompileShader(o); GLint ok; glGetShaderiv(o, GL_COMPILE_STATUS, &ok); if (!ok) { char l[4000]; glGetShaderInfoLog(o, sizeof l, NULL, l); printf("  [%s] DERLENMEDI %s: %s\n", n, t == GL_VERTEX_SHADER ? "vs" : "fs", l); } return o; }
static int cmp(const void *a, const void *b) { return strcmp(*(char **)a, *(char **)b); }

int main(int c, char **v) {
  EGLDisplay d = EGL_NO_DISPLAY;
  PFNEGLGETPLATFORMDISPLAYEXTPROC gp = (PFNEGLGETPLATFORMDISPLAYEXTPROC)eglGetProcAddress("eglGetPlatformDisplayEXT");
  PFNEGLQUERYDEVICESEXTPROC qd = (PFNEGLQUERYDEVICESEXTPROC)eglGetProcAddress("eglQueryDevicesEXT");
  PFNEGLQUERYDEVICESTRINGEXTPROC qs = (PFNEGLQUERYDEVICESTRINGEXTPROC)eglGetProcAddress("eglQueryDeviceStringEXT");
  EGLDeviceEXT dv[8]; EGLint n = 0; if (qd) qd(8, dv, &n); fprintf(stderr, "aygit %d\n", n);
  for (int i = 0; i < n; i++) { const char *e = qs(dv[i], EGL_EXTENSIONS); fprintf(stderr, " %d: %s\n", i, e ? e : "?"); if (e && strstr(e, "EGL_MESA_device_software")) continue; d = gp(EGL_PLATFORM_DEVICE_EXT, dv[i], NULL); break; }
  if (d == EGL_NO_DISPLAY) d = gp(EGL_PLATFORM_SURFACELESS_MESA, EGL_DEFAULT_DISPLAY, NULL);
  EGLint a, b; if (!eglInitialize(d, &a, &b)) { printf("egl acilmadi %x\n", eglGetError()); return 1; }
  eglBindAPI(EGL_OPENGL_ES_API); EGLint ca[] = { EGL_RENDERABLE_TYPE, EGL_OPENGL_ES3_BIT, EGL_SURFACE_TYPE, 0, EGL_NONE }; EGLConfig cf; EGLint nc = 0; eglChooseConfig(d, ca, &cf, 1, &nc);
  EGLint xa[] = { EGL_CONTEXT_CLIENT_VERSION, 3, EGL_CONTEXT_FLAGS_KHR, EGL_CONTEXT_OPENGL_DEBUG_BIT_KHR, EGL_NONE }; EGLContext x = eglCreateContext(d, nc ? cf : NULL, EGL_NO_CONTEXT, xa); if (!x) { printf("baglam yok %x\n", eglGetError()); return 1; } eglMakeCurrent(d, EGL_NO_SURFACE, EGL_NO_SURFACE, x);
  printf("%s | %s\n", glGetString(GL_RENDERER), glGetString(GL_VERSION));
  PFNGLDEBUGMESSAGECALLBACKKHRPROC cb = (PFNGLDEBUGMESSAGECALLBACKKHRPROC)eglGetProcAddress("glDebugMessageCallbackKHR"); PFNGLDEBUGMESSAGECONTROLKHRPROC dc = (PFNGLDEBUGMESSAGECONTROLKHRPROC)eglGetProcAddress("glDebugMessageControlKHR");
  if (cb) { glEnable(0x92E0); glEnable(0x8242); dc(GL_DONT_CARE, GL_DONT_CARE, GL_DONT_CARE, 0, NULL, GL_TRUE); cb(msg, NULL); }
  char *l[500]; int k = 0; DIR *D = opendir(v[1]); struct dirent *e; while ((e = readdir(D))) { size_t q = strlen(e->d_name); if (q > 3 && !strcmp(e->d_name + q - 3, ".fs")) { l[k] = strdup(e->d_name); l[k][q - 3] = 0; k++; } } qsort(l, k, sizeof *l, cmp);
  for (int i = 0; i < k; i++) {
    if (c > 2 && !strstr(l[i], v[2])) continue; char p[1000]; now = l[i]; snprintf(p, sizeof p, "%s/%s.vs", v[1], l[i]); char *vs = rd(p); snprintf(p, sizeof p, "%s/%s.fs", v[1], l[i]); char *fs = rd(p);
    GLuint g = glCreateProgram(); glAttachShader(g, sh(GL_VERTEX_SHADER, vs, now)); glAttachShader(g, sh(GL_FRAGMENT_SHADER, fs, now)); glLinkProgram(g); GLint ok; glGetProgramiv(g, GL_LINK_STATUS, &ok); if (!ok) { char m[4000]; glGetProgramInfoLog(g, sizeof m, NULL, m); printf("  [%s] BAGLANMADI: %s\n", now, m); } else printf("  [%s] tamam\n", now); fflush(stdout);
  }
  return 0;
}
