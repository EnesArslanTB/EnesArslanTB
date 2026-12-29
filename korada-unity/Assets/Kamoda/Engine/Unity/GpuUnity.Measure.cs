// Unity changes several things behind one's back when it draws into a target: which faces count as front, which way depth is compared, what it clears depth to.
// What exactly depends on the graphics API and on the version. So nothing is assumed here: a few tiny drawings at start show it, and the drawing code goes by the result.
using System;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UE = UnityEngine;

namespace Korada.Three.Host
{
    public sealed partial class GpuUnity
    {
        // the values below are what is to be expected with Direct3D 11 and 12; they stay if the measuring itself fails
        bool turnView, turnCut, turnRead, turnDepth = true, rawClear = true, byHand, srgbByHand; int cullBack = (int)CullMode.Front, cullFront = (int)CullMode.Back; float front = -1, far = 0; UE.Vector4 compare = new UE.Vector4(1, -1, 1, 0);
        /// <summary>What was found out about this machine, for the log.</summary>
        public string Report { get; private set; } = "";

        void Measure()
        {
            turnDepth = UE.SystemInfo.usesReversedZBuffer; far = turnDepth ? 0 : 1; if (!turnDepth) compare = new UE.Vector4(0, 1, 0, 0); var m = Own("olcum"); if (m == null || wipe == null) return;
            const int N = 8, T = 12; var shot = new UE.RenderTexture[T]; for (int i = 0; i < T; i++) shot[i] = NewTarget(N, N, 1, GraphicsFormat.R8G8B8A8_UNorm, 1, "KORADA olcum"); var z = NewDepth(N, N, "KORADA olcum derinlik"); int idZ = UE.Shader.PropertyToID("k_Z"), idArray = UE.Shader.PropertyToID("k_Dizi"); UE.Texture2DArray grey = null; UE.Material off = null, back = null, ahead = null, less = null; Touch();
            void To(int i, bool depth = false) { if (depth) cmd.SetRenderTarget(new RenderTargetIdentifier(shot[i]), new RenderTargetIdentifier(z)); else cmd.SetRenderTarget(new RenderTargetIdentifier(shot[i])); cmd.ClearRenderTarget(false, true, UE.Color.clear); cmd.SetViewport(new UE.Rect(0, 0, N, N)); }
            UE.Material Look(int cull, int test) { var x = Keep(new UE.Material(m) { hideFlags = UE.HideFlags.HideAndDontSave }); x.SetFloat("k_Yuz", cull); x.SetFloat("k_DBak", test); return x; }
            void Shot(UE.Material x, int pass, float depth, int count = 3, UE.Texture source = null) { var b = new UE.MaterialPropertyBlock(); b.SetFloat(idZ, depth); if (source != null) b.SetTexture(source.dimension == TextureDimension.Tex2DArray ? idArray : idSource, source); cmd.DrawProcedural(UE.Matrix4x4.identity, x, pass, UE.MeshTopology.Triangles, count, 1, b); }
            try
            {
                off = Look((int)CullMode.Off, (int)CompareFunction.Always); back = Look((int)CullMode.Back, (int)CompareFunction.Always); ahead = Look((int)CullMode.Front, (int)CompareFunction.Always); less = Look((int)CullMode.Off, (int)CompareFunction.LessEqual);
                To(0); Shot(off, 0, 0.5f); // where is the first row when it is read back
                To(1); cmd.SetViewport(new UE.Rect(2, 1, 3, 2)); Shot(off, 0, 0.5f); // a viewport that is not in the middle
                To(2); cmd.EnableScissorRect(new UE.Rect(2, 1, 3, 2)); Shot(off, 0, 0.5f); cmd.DisableScissorRect(); // the same for the scissor
                To(3); Shot(off, 1, 0.5f, 6); To(4); Shot(back, 1, 0.5f, 6); To(5); Shot(ahead, 1, 0.5f, 6); // faces
                To(6, true); cmd.ClearRenderTarget(true, false, UE.Color.clear, 0); To(6); Shot(off, 3, 0.5f, 3, z); // depth cleared to 0 and to 1
                To(7, true); cmd.ClearRenderTarget(true, false, UE.Color.clear, 1); To(7); Shot(off, 3, 0.5f, 3, z);
                To(8, true); Shot(off, 2, 0.5f); Shot(less, 2, 0.25f); // is the smaller number let through by "less or equal"
                To(9, true); Shot(off, 2, 0.5f); To(9); Shot(off, 4, 0.5f, 3, z); // what does the comparison sampler say to 0.25, 0.75 and 0.5 against 0.5
                To(10); cmd.ClearRenderTarget(false, true, new UE.Color(0.5f, 0.25f, 0.75f, 0.5f)); // is a clear colour changed
                if (UE.SystemInfo.IsFormatSupported(GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormatUsage.Sample)) { grey = Keep(new UE.Texture2DArray(1, 1, 1, GraphicsFormat.R8G8B8A8_SRGB, TextureCreationFlags.None) { hideFlags = UE.HideFlags.HideAndDontSave }); grey.SetPixelData(new byte[] { 128, 128, 128, 255 }, 0, 0); grey.Apply(false, false); To(11); Shot(off, 5, 0.5f, 3, grey); }
                Flush(); var b = new byte[T][]; for (int i = 0; i < T; i++) b[i] = Pixels(shot[i], N); Judge(b, N, grey != null);
            }
            catch (Exception e) { Warn("Ekran kartı ölçülemedi, bilinen değerlerle devam ediliyor: " + e.Message); }
            foreach (var s in shot) Kill(s); Kill(z); if (grey != null) Kill(grey); foreach (var x in new[] { m, off, back, ahead, less }) if (x != null) Kill(x); Flush(); Log("Ekran kartı: " + Name + ". " + Report);
        }
        static byte[] Pixels(UE.RenderTexture rt, int n)
        {
            if (UE.SystemInfo.supportsAsyncGPUReadback) { var r = AsyncGPUReadback.Request(rt, 0, GraphicsFormat.R8G8B8A8_UNorm, null); r.WaitForCompletion(); if (!r.hasError) return r.GetData<byte>().ToArray(); }
            var old = UE.RenderTexture.active; UE.RenderTexture.active = rt; var t = new UE.Texture2D(n, n, UE.TextureFormat.RGBA32, false, true); t.ReadPixels(new UE.Rect(0, 0, n, n), 0, 0, false); UE.RenderTexture.active = old; var b = t.GetRawTextureData(); Destroy(t); return b;
        }
        void Judge(byte[][] b, int n, bool srgb)
        {
            int At(int s, int x, int row, int c = 0) => b[s][((turnRead ? n - 1 - row : row) * n + x) * 4 + c]; bool Near(int a, int w) => Math.Abs(a - w) <= 3; string odd = "";
            // 0: the card's own first row holds 1
            if (At(0, 0, 0) == n && At(0, 0, n - 1) == 1) turnRead = true; if (At(0, 0, 0) != 1 || At(0, 3, 5) != 6 || At(0, 3, 5, 1) != 4) { Warn("Deneme çizimi okunamadı; bilinen değerlerle devam ediliyor. Resim ters ya da boş görünürse bu satırı bildirin: " + BitConverter.ToString(b[0], 0, 16)); Report = "ölçülemedi"; return; }
            bool Block(int s, bool turned) { for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int first = turned ? n - 1 - 2 : 1; bool want = x >= 2 && x < 5 && y >= first && y < first + 2; if ((At(s, x, y) > 0) != want) return false; } return true; }
            if (Block(1, false)) turnView = false; else if (Block(1, true)) turnView = true; else odd += " çizim alanı;"; if (Block(2, false)) turnCut = false; else if (Block(2, true)) turnCut = true; else odd += " kesme alanı;";
            // 3..5: left a front face of OpenGL, right a back face
            int l = At(3, 0, 0), r = At(3, 4, 0); if (l == 255 && Near(r, 128)) front = 1; else if (Near(l, 128) && r == 255) front = -1; else odd += " ön yüz;"; bool bl = At(4, 0, 0) > 0, br = At(4, 4, 0) > 0, fl = At(5, 0, 0) > 0, fr = At(5, 4, 0) > 0; if (bl && !br && !fl && fr) { cullBack = (int)CullMode.Back; cullFront = (int)CullMode.Front; } else if (!bl && br && fl && !fr) { cullBack = (int)CullMode.Front; cullFront = (int)CullMode.Back; } else odd += " arka yüz;";
            int d0 = At(6, 3, 3), d1 = At(7, 3, 3); far = d0 == 255 ? 0 : d1 == 255 ? 1 : -1; int t = At(8, 3, 3); if (Near(t, 64)) turnDepth = false; else if (Near(t, 128)) turnDepth = true; else odd += " derinlik sınaması;";
            int lo = At(9, 3, 3), hi = At(9, 3, 3, 1), eq = At(9, 3, 3, 2); if (lo == 255 && hi == 0) compare = eq == 255 ? new UE.Vector4(0, 1, 0, 0) : new UE.Vector4(0, 1, 1, 0); else if (lo == 0 && hi == 255) compare = eq == 255 ? new UE.Vector4(1, -1, 1, 0) : new UE.Vector4(1, -1, 0, 0); else byHand = true;
            rawClear = Near(At(10, 3, 3), 128) && Near(At(10, 3, 3, 1), 64) && Near(At(10, 3, 3, 2), 191); if (srgb) { int g = At(11, 3, 3); srgbByHand = !Near(g, 55); if (srgbByHand && !Near(g, 128)) odd += " sRGB doku;"; }
            Report = "alan " + (turnView ? "ters" : "düz") + ", kesme " + (turnCut ? "ters" : "düz") + ", okuma " + (turnRead ? "ters" : "düz") + ", ön yüz " + front.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + ", arka yüz ayıklama " + (CullMode)cullBack + ", derinlik " + (turnDepth ? "ters" : "düz") + "/" + far.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + ", gölge " + (byHand ? "elle" : compare.x > 0 ? "ters" : "düz") + ", temizleme " + (rawClear ? "aynen" : "çevrilmiş") + ", sRGB " + (srgbByHand ? "elle" : "kart") + (odd.Length > 0 ? "; beklenmeyen:" + odd : "");
            if (odd.Length > 0) Warn("Ekran kartı beklenmeyen biçimde davrandı:" + odd + " Resimde bozukluk olursa bu satırı bildirin.");
        }
    }
}
