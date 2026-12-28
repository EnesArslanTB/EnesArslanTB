// OpenGL ES 3 and EGL without a window, for tests on Linux. No unsafe code; include together with GpuGles.cs.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Korada.Three.Host
{
    public static class Egl
    {
        const string L = "libEGL.so.1";
        [DllImport(L)] static extern IntPtr eglGetProcAddress([MarshalAs(UnmanagedType.LPStr)] string n);
        [DllImport(L)] static extern IntPtr eglGetDisplay(IntPtr n);
        [DllImport(L)] static extern uint eglInitialize(IntPtr d, out int major, out int minor);
        [DllImport(L)] static extern uint eglBindAPI(uint api);
        [DllImport(L)] static extern uint eglChooseConfig(IntPtr d, int[] at, IntPtr[] cfg, int n, out int got);
        [DllImport(L)] static extern IntPtr eglCreateContext(IntPtr d, IntPtr cfg, IntPtr share, int[] at);
        [DllImport(L)] static extern uint eglDestroyContext(IntPtr d, IntPtr c);
        [DllImport(L)] static extern uint eglMakeCurrent(IntPtr d, IntPtr draw, IntPtr read, IntPtr c);
        [DllImport(L)] static extern int eglGetError();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr GetPlatformDisplay(uint platform, IntPtr native, IntPtr attribs);
        static IntPtr display;

        public static IntPtr Create()
        {
            if (display == IntPtr.Zero)
            {
                var f = eglGetProcAddress("eglGetPlatformDisplayEXT"); if (f != IntPtr.Zero) display = Marshal.GetDelegateForFunctionPointer<GetPlatformDisplay>(f)(0x31DD, IntPtr.Zero, IntPtr.Zero); // surfaceless
                if (display == IntPtr.Zero) display = eglGetDisplay(IntPtr.Zero); if (display == IntPtr.Zero || eglInitialize(display, out _, out _) == 0) throw new Exception("EGL: no display (0x" + eglGetError().ToString("x") + ")");
            }
            eglBindAPI(0x30A0); var cfg = new IntPtr[1]; if (eglChooseConfig(display, new[] { 0x3033, 0, 0x3040, 0x40, 0x3038 }, cfg, 1, out int n) == 0 || n == 0) { eglChooseConfig(display, new[] { 0x3033, 1, 0x3040, 0x40, 0x3038 }, cfg, 1, out n); if (n == 0) throw new Exception("EGL: no configuration for OpenGL ES 3"); }
            foreach (int minor in new[] { 2, 1, 0 }) { var c = eglCreateContext(display, cfg[0], IntPtr.Zero, new[] { 0x3098, 3, 0x30FB, minor, 0x3038 }); if (c != IntPtr.Zero) { Current(c); return c; } }
            throw new Exception("EGL: no OpenGL ES 3 context (0x" + eglGetError().ToString("x") + ")");
        }
        public static void Current(IntPtr c) { if (eglMakeCurrent(display, IntPtr.Zero, IntPtr.Zero, c) == 0) throw new Exception("EGL: eglMakeCurrent failed (0x" + eglGetError().ToString("x") + ")"); }
        public static void Destroy(IntPtr c) { eglMakeCurrent(display, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); eglDestroyContext(display, c); }
    }

    public static class Gl
    {
        const string L = "libGLESv2.so.2";
        [DllImport(L)] public static extern uint glGetError();
        [DllImport(L)] static extern IntPtr glGetString(uint n);
        [DllImport(L)] public static extern void glGetIntegerv(uint n, int[] v);
        [DllImport(L)] public static extern void glGetFloatv(uint n, float[] v);
        [DllImport(L)] public static extern void glEnable(uint c);
        [DllImport(L)] public static extern void glDisable(uint c);
        [DllImport(L)] public static extern void glViewport(int x, int y, int w, int h);
        [DllImport(L)] public static extern void glScissor(int x, int y, int w, int h);
        [DllImport(L)] public static extern void glClearColor(float r, float g, float b, float a);
        [DllImport(L)] public static extern void glClearDepthf(float d);
        [DllImport(L)] public static extern void glClear(uint m);
        [DllImport(L)] public static extern void glColorMask(byte r, byte g, byte b, byte a);
        [DllImport(L)] public static extern void glDepthMask(byte m);
        [DllImport(L)] public static extern void glDepthFunc(uint f);
        [DllImport(L)] public static extern void glCullFace(uint f);
        [DllImport(L)] public static extern void glFrontFace(uint f);
        [DllImport(L)] public static extern void glBlendEquation(uint f);
        [DllImport(L)] public static extern void glBlendFuncSeparate(uint a, uint b, uint c, uint d);
        [DllImport(L)] public static extern void glPixelStorei(uint n, int v);
        [DllImport(L)] public static extern void glFinish();
        [DllImport(L)] public static extern void glFlush();

        [DllImport(L)] public static extern void glGenTextures(int n, out uint id);
        [DllImport(L)] public static extern void glDeleteTextures(int n, ref uint id);
        [DllImport(L)] public static extern void glActiveTexture(uint u);
        [DllImport(L)] public static extern void glBindTexture(uint t, uint id);
        [DllImport(L)] public static extern void glTexParameteri(uint t, uint p, int v);
        [DllImport(L)] public static extern void glTexParameterf(uint t, uint p, float v);
        [DllImport(L)] public static extern void glTexStorage2D(uint t, int levels, uint f, int w, int h);
        [DllImport(L)] public static extern void glTexStorage3D(uint t, int levels, uint f, int w, int h, int d);
        [DllImport(L)] public static extern void glTexSubImage2D(uint t, int l, int x, int y, int w, int h, uint f, uint ty, IntPtr p);
        [DllImport(L)] public static extern void glTexSubImage3D(uint t, int l, int x, int y, int z, int w, int h, int d, uint f, uint ty, IntPtr p);
        [DllImport(L)] public static extern void glCompressedTexSubImage3D(uint t, int l, int x, int y, int z, int w, int h, int d, uint f, int size, IntPtr p);
        [DllImport(L)] public static extern void glGenerateMipmap(uint t);

        [DllImport(L)] public static extern void glGenBuffers(int n, out uint id);
        [DllImport(L)] public static extern void glDeleteBuffers(int n, ref uint id);
        [DllImport(L)] public static extern void glBindBuffer(uint t, uint id);
        [DllImport(L)] public static extern void glBindBufferBase(uint t, uint i, uint id);
        [DllImport(L)] public static extern void glBufferData(uint t, IntPtr size, IntPtr p, uint usage);
        [DllImport(L)] public static extern void glBufferSubData(uint t, IntPtr off, IntPtr size, IntPtr p);
        [DllImport(L)] public static extern void glGenVertexArrays(int n, out uint id);
        [DllImport(L)] public static extern void glDeleteVertexArrays(int n, ref uint id);
        [DllImport(L)] public static extern void glBindVertexArray(uint id);
        [DllImport(L)] public static extern void glEnableVertexAttribArray(uint i);
        [DllImport(L)] public static extern void glDisableVertexAttribArray(uint i);
        [DllImport(L)] public static extern void glVertexAttribPointer(uint i, int n, uint ty, byte norm, int stride, IntPtr off);
        [DllImport(L)] public static extern void glVertexAttribIPointer(uint i, int n, uint ty, int stride, IntPtr off);
        [DllImport(L)] public static extern void glVertexAttribDivisor(uint i, uint d);
        [DllImport(L)] public static extern void glVertexAttrib4f(uint i, float x, float y, float z, float w);
        [DllImport(L)] public static extern void glDrawArrays(uint m, int first, int n);
        [DllImport(L)] public static extern void glDrawArraysInstanced(uint m, int first, int n, int inst);
        [DllImport(L)] public static extern void glDrawElements(uint m, int n, uint ty, IntPtr off);
        [DllImport(L)] public static extern void glDrawElementsInstanced(uint m, int n, uint ty, IntPtr off, int inst);

        [DllImport(L)] public static extern void glGenFramebuffers(int n, out uint id);
        [DllImport(L)] public static extern void glDeleteFramebuffers(int n, ref uint id);
        [DllImport(L)] public static extern void glBindFramebuffer(uint t, uint id);
        [DllImport(L)] public static extern void glFramebufferTexture2D(uint t, uint a, uint tt, uint id, int l);
        [DllImport(L)] public static extern void glFramebufferTextureLayer(uint t, uint a, uint id, int l, int layer);
        [DllImport(L)] public static extern void glFramebufferRenderbuffer(uint t, uint a, uint rt, uint id);
        [DllImport(L)] public static extern uint glCheckFramebufferStatus(uint t);
        [DllImport(L)] public static extern void glDrawBuffers(int n, uint[] b);
        [DllImport(L)] public static extern void glReadBuffer(uint b);
        [DllImport(L)] public static extern void glReadPixels(int x, int y, int w, int h, uint f, uint ty, IntPtr p);
        [DllImport(L)] public static extern void glBlitFramebuffer(int a, int b, int c, int d, int e, int f, int g, int h, uint mask, uint filter);
        [DllImport(L)] public static extern void glGenRenderbuffers(int n, out uint id);
        [DllImport(L)] public static extern void glDeleteRenderbuffers(int n, ref uint id);
        [DllImport(L)] public static extern void glBindRenderbuffer(uint t, uint id);
        [DllImport(L)] public static extern void glRenderbufferStorage(uint t, uint f, int w, int h);

        [DllImport(L)] public static extern uint glCreateShader(uint t);
        [DllImport(L)] static extern void glShaderSource(uint s, int n, IntPtr[] src, int[] len);
        [DllImport(L)] public static extern void glCompileShader(uint s);
        [DllImport(L)] public static extern void glGetShaderiv(uint s, uint p, out int v);
        [DllImport(L)] static extern void glGetShaderInfoLog(uint s, int max, out int len, byte[] b);
        [DllImport(L)] public static extern void glDeleteShader(uint s);
        [DllImport(L)] public static extern uint glCreateProgram();
        [DllImport(L)] public static extern void glAttachShader(uint p, uint s);
        [DllImport(L)] public static extern void glLinkProgram(uint p);
        [DllImport(L)] public static extern void glGetProgramiv(uint p, uint n, out int v);
        [DllImport(L)] static extern void glGetProgramInfoLog(uint s, int max, out int len, byte[] b);
        [DllImport(L)] public static extern void glDeleteProgram(uint p);
        [DllImport(L)] public static extern void glUseProgram(uint p);
        [DllImport(L)] static extern void glGetActiveUniform(uint p, uint i, int max, out int len, out int size, out uint type, byte[] b);
        [DllImport(L)] static extern void glGetActiveAttrib(uint p, uint i, int max, out int len, out int size, out uint type, byte[] b);
        [DllImport(L)] public static extern int glGetUniformLocation(uint p, [MarshalAs(UnmanagedType.LPStr)] string n);
        [DllImport(L)] public static extern int glGetAttribLocation(uint p, [MarshalAs(UnmanagedType.LPStr)] string n);
        [DllImport(L)] public static extern void glUniform1iv(int l, int n, int[] v);
        [DllImport(L)] public static extern void glUniform1uiv(int l, int n, int[] v);
        [DllImport(L)] public static extern void glUniform1i(int l, int v);
        [DllImport(L)] public static extern void glUniform1fv(int l, int n, float[] v);
        [DllImport(L)] public static extern void glUniform2fv(int l, int n, float[] v);
        [DllImport(L)] public static extern void glUniform3fv(int l, int n, float[] v);
        [DllImport(L)] public static extern void glUniform4fv(int l, int n, float[] v);
        [DllImport(L)] public static extern void glUniform2iv(int l, int n, int[] v);
        [DllImport(L)] public static extern void glUniform3iv(int l, int n, int[] v);
        [DllImport(L)] public static extern void glUniform4iv(int l, int n, int[] v);
        [DllImport(L)] public static extern void glUniformMatrix2fv(int l, int n, byte t, float[] v);
        [DllImport(L)] public static extern void glUniformMatrix3fv(int l, int n, byte t, float[] v);
        [DllImport(L)] public static extern void glUniformMatrix4fv(int l, int n, byte t, float[] v);
        [DllImport(L)] public static extern uint glGetUniformBlockIndex(uint p, [MarshalAs(UnmanagedType.LPStr)] string n);
        [DllImport(L)] public static extern void glUniformBlockBinding(uint p, uint i, uint b);
        [DllImport(L)] public static extern uint glGetProgramResourceIndex(uint p, uint iface, [MarshalAs(UnmanagedType.LPStr)] string n);

        public static string Text(uint n) => Marshal.PtrToStringUTF8(glGetString(n)) ?? "";
        public static int Int(uint n) { var v = new int[4]; glGetIntegerv(n, v); return v[0]; }
        public static void Source(uint s, string text) { var b = Encoding.UTF8.GetBytes(text); var h = GCHandle.Alloc(b, GCHandleType.Pinned); try { glShaderSource(s, 1, new[] { h.AddrOfPinnedObject() }, new[] { b.Length }); } finally { h.Free(); } }
        public static string ShaderLog(uint s) { var b = new byte[65536]; glGetShaderInfoLog(s, b.Length, out int n, b); return Encoding.UTF8.GetString(b, 0, n); }
        public static string ProgramLog(uint s) { var b = new byte[65536]; glGetProgramInfoLog(s, b.Length, out int n, b); return Encoding.UTF8.GetString(b, 0, n); }
        public static string ActiveUniform(uint p, uint i, out int size, out uint type) { var b = new byte[512]; glGetActiveUniform(p, i, b.Length, out int n, out size, out type, b); return Encoding.UTF8.GetString(b, 0, n); }
        public static string ActiveAttrib(uint p, uint i, out int size, out uint type) { var b = new byte[512]; glGetActiveAttrib(p, i, b.Length, out int n, out size, out type, b); return Encoding.UTF8.GetString(b, 0, n); }
    }
}
