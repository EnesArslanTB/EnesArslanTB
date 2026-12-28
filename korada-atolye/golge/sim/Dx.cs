// Thin layer over Direct3D 11 (DXVK on the software Vulkan driver), used by the stand-in for UnityEngine in Unity.cs.
using System; using System.Collections.Generic; using System.Linq; using System.Runtime.InteropServices; using System.Text;
using Silk.NET.Core.Native; using Silk.NET.Direct3D11; using Silk.NET.DXGI;

public sealed class Reflected
{   // what the RDEF part of a compiled shader says
    public sealed class Var { public string name; public int at, size; public bool used; } public sealed class CB { public string name; public int size, slot; public Var[] vars; }
    public sealed class Slot { public string name; public int kind, at, count, dim; } // kind 0 cbuffer 2 texture 3 sampler 7 raw buffer
    public List<CB> cbs = new List<CB>(); public List<Slot> slots = new List<Slot>();
    public Reflected(byte[] d)
    {
        int I(int o) => BitConverter.ToInt32(d, o); int n = I(28); for (int i = 0; i < n; i++)
        {
            int c = I(32 + i * 4); if (Encoding.ASCII.GetString(d, c, 4) != "RDEF") continue; int b = c + 8; string S(int o) { int s = b + o, e = s; while (d[e] != 0) e++; return Encoding.ASCII.GetString(d, s, e - s); }
            int cbn = I(b), cbo = I(b + 4), rn = I(b + 8), ro = I(b + 12), vsize = Encoding.ASCII.GetString(d, b + 28, 4) == "RD11" ? 40 : 24;
            for (int k = 0; k < rn; k++) { int o = b + ro + k * 32; slots.Add(new Slot { name = S(I(o)), kind = I(o + 4), dim = I(o + 12), at = I(o + 20), count = I(o + 24) }); }
            for (int k = 0; k < cbn; k++) { int o = b + cbo + k * 24; var cb = new CB { name = S(I(o)), size = I(o + 12) }; int vn = I(o + 4), vo = I(o + 8); cb.vars = Enumerable.Range(0, vn).Select(v => { int q = b + vo + v * vsize; return new Var { name = S(I(q)), at = I(q + 4), size = I(q + 8), used = (I(q + 12) & 2) != 0 }; }).ToArray(); cb.slot = slots.First(x => x.kind == 0 && x.name == cb.name).at; cbs.Add(cb); }
        }
    }
}

public static unsafe class Dx
{
    public static ID3D11Device* dev; public static ID3D11DeviceContext* ctx; public static long made, freed;
    public static void Check(int hr, string what) { if (hr < 0) throw new Exception(what + " failed: 0x" + hr.ToString("x8")); }
    static Dx()
    {
        string L = "/tmp/claude-0/s/501060920150/scratchpad/gpu/d3d/lib/"; NativeLibrary.Load(L + "libglfw.so.3"); NativeLibrary.Load(L + "libdxvk_dxgi.so"); var so = NativeLibrary.Load(L + "libdxvk_d3d11.so");
        var f = (delegate* unmanaged<IntPtr, int, IntPtr, uint, int*, uint, uint, ID3D11Device**, int*, ID3D11DeviceContext**, int>)NativeLibrary.GetExport(so, "D3D11CreateDevice"); ID3D11Device* d = null; ID3D11DeviceContext* c = null; int lvl = 0, want = 0xb000; Check(f(IntPtr.Zero, 1, IntPtr.Zero, 0, &want, 1, 7, &d, &lvl, &c), "D3D11CreateDevice"); dev = d; ctx = c;
    }
    public static void Free(ref IntPtr p) { if (p != IntPtr.Zero) { ((IUnknown*)p)->Release(); freed++; p = IntPtr.Zero; } }
    static IntPtr Made(void* p) { made++; return (IntPtr)p; }

    public static IntPtr Tex2D(int w, int h, int mips, int layers, int fmt, int bind, bool genMips, bool staging = false) { var d = new Texture2DDesc { Width = (uint)w, Height = (uint)h, MipLevels = (uint)mips, ArraySize = (uint)layers, Format = (Format)fmt, SampleDesc = new SampleDesc(1, 0), Usage = staging ? Usage.Staging : Usage.Default, BindFlags = staging ? 0 : (uint)bind, CPUAccessFlags = staging ? 0x20000u : 0, MiscFlags = genMips ? 1u : 0 }; ID3D11Texture2D* t = null; Check(dev->CreateTexture2D(&d, null, &t), $"CreateTexture2D {w}x{h} format {(Format)fmt}"); return Made(t); }
    public static IntPtr Tex3D(int w, int h, int z, int mips, int fmt, int bind, bool genMips, bool staging = false) { var d = new Texture3DDesc { Width = (uint)w, Height = (uint)h, Depth = (uint)z, MipLevels = (uint)mips, Format = (Format)fmt, Usage = staging ? Usage.Staging : Usage.Default, BindFlags = staging ? 0 : (uint)bind, CPUAccessFlags = staging ? 0x20000u : 0, MiscFlags = genMips ? 1u : 0 }; ID3D11Texture3D* t = null; Check(dev->CreateTexture3D(&d, null, &t), "CreateTexture3D"); return Made(t); }
    public static void Update(IntPtr res, int sub, byte[] data, int row, int slice) { fixed (byte* p = data) ctx->UpdateSubresource((ID3D11Resource*)res, (uint)sub, null, p, (uint)row, (uint)slice); }
    public static void UpdateBuffer(IntPtr res, byte* data, int at, int n) { var b = new Box { Left = (uint)at, Right = (uint)(at + n), Top = 0, Bottom = 1, Front = 0, Back = 1 }; ctx->UpdateSubresource((ID3D11Resource*)res, 0, &b, data, 0, 0); }
    public static IntPtr NewBuffer(int bytes, int bind, bool raw) => Buffer(bytes, bind, raw, null);
    public static IntPtr Buffer(int bytes, int bind, bool raw, void* data) { var d = new BufferDesc { ByteWidth = (uint)bytes, Usage = Usage.Default, BindFlags = (uint)bind, MiscFlags = raw ? 32u : 0 }; var s = new SubresourceData { PSysMem = data }; ID3D11Buffer* b = null; Check(dev->CreateBuffer(&d, data != null ? &s : null, &b), "CreateBuffer " + bytes); return Made(b); }
    public static IntPtr Srv(IntPtr res, int fmt, int dim, int mips, int layers) // dim 4 2D, 5 2DArray, 8 3D, 11 raw buffer (layers = words)
    {
        var d = new ShaderResourceViewDesc { Format = (Format)fmt, ViewDimension = (D3DSrvDimension)dim }; if (dim == 4) d.Anonymous.Texture2D = new Tex2DSrv(0, (uint)mips); else if (dim == 5) d.Anonymous.Texture2DArray = new Tex2DArraySrv(0, (uint)mips, 0, (uint)layers); else if (dim == 8) d.Anonymous.Texture3D = new Tex3DSrv(0, (uint)mips); else d.Anonymous.BufferEx = new BufferexSrv(0, (uint)layers, 1);
        ID3D11ShaderResourceView* v = null; Check(dev->CreateShaderResourceView((ID3D11Resource*)res, &d, &v), "CreateShaderResourceView"); return Made(v);
    }
    public static IntPtr Rtv(IntPtr res, int fmt, bool volume, int mip, int slice) { var d = new RenderTargetViewDesc { Format = (Format)fmt, ViewDimension = volume ? RtvDimension.Texture3D : RtvDimension.Texture2D }; if (volume) d.Anonymous.Texture3D = new Tex3DRtv((uint)mip, (uint)slice, 1); else d.Anonymous.Texture2D = new Tex2DRtv((uint)mip); ID3D11RenderTargetView* v = null; Check(dev->CreateRenderTargetView((ID3D11Resource*)res, &d, &v), "CreateRenderTargetView"); return Made(v); }
    public static IntPtr Dsv(IntPtr res, int fmt) { var d = new DepthStencilViewDesc { Format = (Format)fmt, ViewDimension = DsvDimension.Texture2D }; ID3D11DepthStencilView* v = null; Check(dev->CreateDepthStencilView((ID3D11Resource*)res, &d, &v), "CreateDepthStencilView"); return Made(v); }
    public static IntPtr Vs(byte[] b) { ID3D11VertexShader* s = null; fixed (byte* p = b) Check(dev->CreateVertexShader(p, (nuint)b.Length, null, &s), "CreateVertexShader"); return Made(s); }
    public static IntPtr Ps(byte[] b) { ID3D11PixelShader* s = null; fixed (byte* p = b) Check(dev->CreatePixelShader(p, (nuint)b.Length, null, &s), "CreatePixelShader"); return Made(s); }
    public static IntPtr QuadLayout(byte[] vs) { ID3D11InputLayout* l = null; var a = Marshal.StringToHGlobalAnsi("POSITION"); var b = Marshal.StringToHGlobalAnsi("TEXCOORD"); var e = stackalloc InputElementDesc[2]; e[0] = new InputElementDesc { SemanticName = (byte*)a, Format = (Format)2, AlignedByteOffset = 0 }; e[1] = new InputElementDesc { SemanticName = (byte*)b, Format = (Format)16, AlignedByteOffset = 16 }; fixed (byte* p = vs) Check(dev->CreateInputLayout(e, 2, p, (nuint)vs.Length, &l), "CreateInputLayout"); return Made(l); }

    static readonly Dictionary<string, IntPtr> states = new Dictionary<string, IntPtr>(); static IntPtr State(string k, Func<IntPtr> f) { if (!states.TryGetValue(k, out var p)) states[k] = p = f(); return p; }
    public static void Raster(int cull, bool ccw) // cull 0 off 1 front 2 back as Unity counts
    { var s = State("r" + cull + ccw, () => { var d = new RasterizerDesc { FillMode = FillMode.Solid, CullMode = (CullMode)(cull + 1), FrontCounterClockwise = ccw, DepthClipEnable = true, ScissorEnable = true }; ID3D11RasterizerState* p = null; Check(dev->CreateRasterizerState(&d, &p), "CreateRasterizerState"); return (IntPtr)p; }); ctx->RSSetState((ID3D11RasterizerState*)s); }
    public static void Depth(bool on, bool write, int func) { var s = State("d" + on + write + func, () => { var d = new DepthStencilDesc { DepthEnable = on, DepthWriteMask = write ? DepthWriteMask.All : DepthWriteMask.Zero, DepthFunc = (ComparisonFunc)func }; ID3D11DepthStencilState* p = null; Check(dev->CreateDepthStencilState(&d, &p), "CreateDepthStencilState"); return (IntPtr)p; }); ctx->OMSetDepthStencilState((ID3D11DepthStencilState*)s, 0); }
    static readonly int[] factors = { 1, 2, 9, 3, 10, 5, 4, 7, 8, 11, 6 };
    public static void Blending(int s, int t, int sa, int ta, int mask0, int mask) { bool on = s != 1 || t != 0 || sa != 1 || ta != 0; var p = State("b" + s + "," + t + "," + sa + "," + ta + "," + mask0 + "," + mask, () => { var d = new BlendDesc { IndependentBlendEnable = true }; for (int i = 0; i < 8; i++) d.RenderTarget[i] = new RenderTargetBlendDesc { BlendEnable = on, SrcBlend = (Blend)factors[s], DestBlend = (Blend)factors[t], BlendOp = BlendOp.Add, SrcBlendAlpha = (Blend)factors[sa], DestBlendAlpha = (Blend)factors[ta], BlendOpAlpha = BlendOp.Add, RenderTargetWriteMask = Mask(i == 0 ? mask0 : mask) }; ID3D11BlendState* q = null; Check(dev->CreateBlendState(&d, &q), "CreateBlendState"); return (IntPtr)q; }); ctx->OMSetBlendState((ID3D11BlendState*)p, null, 0xffffffff); }
    static byte Mask(int unity) => (byte)((unity & 8) >> 3 | (unity & 4) >> 1 | (unity & 2) << 1 | (unity & 1) << 3); // Unity: alpha 1 blue 2 green 4 red 8
    public static IntPtr Sampler(int filter, int u, int v, int w, int aniso, int cmp, float bias, bool mips) => State("s" + filter + "," + u + v + w + "," + aniso + "," + cmp + "," + bias + mips, () => { var d = new SamplerDesc { Filter = (Filter)filter, AddressU = (TextureAddressMode)u, AddressV = (TextureAddressMode)v, AddressW = (TextureAddressMode)w, MaxAnisotropy = (uint)aniso, ComparisonFunc = (ComparisonFunc)cmp, MipLODBias = bias, MinLOD = 0, MaxLOD = mips ? float.MaxValue : 0 }; ID3D11SamplerState* p = null; Check(dev->CreateSamplerState(&d, &p), "CreateSamplerState"); return (IntPtr)p; });

    public static void Targets(IntPtr[] rtv, IntPtr dsv) { var a = stackalloc ID3D11RenderTargetView*[8]; for (int i = 0; i < rtv.Length; i++) a[i] = (ID3D11RenderTargetView*)rtv[i]; ctx->OMSetRenderTargets((uint)rtv.Length, a, (ID3D11DepthStencilView*)dsv); }
    public static void ClearColor(IntPtr rtv, float r, float g, float b, float a) { var c = stackalloc float[4] { r, g, b, a }; ctx->ClearRenderTargetView((ID3D11RenderTargetView*)rtv, c); }
    public static void ClearDepth(IntPtr dsv, float z) => ctx->ClearDepthStencilView((ID3D11DepthStencilView*)dsv, 3, z, 0);
    public static void View(float x, float y, float w, float h) { var v = new Viewport(x, y, w, h, 0, 1); ctx->RSSetViewports(1, &v); }
    public static void Cut(int x, int y, int w, int h) { var r = new Silk.NET.Maths.Box2D<int>(x, y, x + w, y + h); ctx->RSSetScissorRects(1, &r); }
    public static void Shaders(IntPtr vs, IntPtr ps) { ctx->VSSetShader((ID3D11VertexShader*)vs, null, 0); ctx->PSSetShader((ID3D11PixelShader*)ps, null, 0); }
    public static void Srv(bool ps, int slot, IntPtr v) { var p = (ID3D11ShaderResourceView*)v; if (ps) ctx->PSSetShaderResources((uint)slot, 1, &p); else ctx->VSSetShaderResources((uint)slot, 1, &p); }
    public static void Smp(bool ps, int slot, IntPtr v) { var p = (ID3D11SamplerState*)v; if (ps) ctx->PSSetSamplers((uint)slot, 1, &p); else ctx->VSSetSamplers((uint)slot, 1, &p); }
    public static void Cb(bool ps, int slot, IntPtr v) { var p = (ID3D11Buffer*)v; if (ps) ctx->PSSetConstantBuffers((uint)slot, 1, &p); else ctx->VSSetConstantBuffers((uint)slot, 1, &p); }
    public static void CbData(IntPtr v, float[] d) { fixed (float* p = d) ctx->UpdateSubresource((ID3D11Resource*)v, 0, null, p, 0, 0); }
    public static void Draw(IntPtr ib, bool wide, int count, int inst) { ctx->IASetPrimitiveTopology(D3DPrimitiveTopology.D3DPrimitiveTopologyTrianglelist); ctx->IASetInputLayout(null); if (ib != IntPtr.Zero) { ctx->IASetIndexBuffer((ID3D11Buffer*)ib, wide ? Format.FormatR32Uint : Format.FormatR16Uint, 0); ctx->DrawIndexedInstanced((uint)count, (uint)inst, 0, 0, 0); } else ctx->DrawInstanced((uint)count, (uint)inst, 0, 0); }
    public static void DrawQuad(IntPtr layout, IntPtr vb) { ctx->IASetPrimitiveTopology(D3DPrimitiveTopology.D3DPrimitiveTopologyTrianglelist); ctx->IASetInputLayout((ID3D11InputLayout*)layout); var b = (ID3D11Buffer*)vb; uint stride = 24, off = 0; ctx->IASetVertexBuffers(0, 1, &b, &stride, &off); ctx->Draw(6, 0); }
    public static void Unbind() { ID3D11ShaderResourceView* p = null; for (uint i = 0; i < 32; i++) { ctx->PSSetShaderResources(i, 1, &p); ctx->VSSetShaderResources(i, 1, &p); } }
    public static void Mips(IntPtr srv) => ctx->GenerateMips((ID3D11ShaderResourceView*)srv);
    /// <summary>Copies a part of a texture back; rows as they lie in the texture.</summary>
    public static byte[] Read(IntPtr res, bool volume, int sub, int fmt, int bpp, int x, int y, int z, int w, int h)
    {
        var s = volume ? Tex3D(w, h, 1, 1, fmt, 0, false, true) : Tex2D(w, h, 1, 1, fmt, 0, false, true); var b = new Box { Left = (uint)x, Top = (uint)y, Front = (uint)z, Right = (uint)(x + w), Bottom = (uint)(y + h), Back = (uint)z + 1 }; ctx->CopySubresourceRegion((ID3D11Resource*)s, 0, 0, 0, 0, (ID3D11Resource*)res, (uint)sub, &b);
        MappedSubresource m; Check(ctx->Map((ID3D11Resource*)s, 0, Map.Read, 0, &m), "Map"); var o = new byte[w * h * bpp]; for (int r = 0; r < h; r++) Marshal.Copy((IntPtr)((byte*)m.PData + r * m.RowPitch), o, r * w * bpp, w * bpp); ctx->Unmap((ID3D11Resource*)s, 0); Free(ref s); return o;
    }
    /// <summary>A depth texture cannot be copied in part.</summary>
    public static byte[] ReadWhole(IntPtr res, int fmt, int w, int h) { var s = Tex2D(w, h, 1, 1, fmt, 0, false, true); ctx->CopyResource((ID3D11Resource*)s, (ID3D11Resource*)res); MappedSubresource m; Check(ctx->Map((ID3D11Resource*)s, 0, Map.Read, 0, &m), "Map"); var o = new byte[w * h * 4]; for (int r = 0; r < h; r++) Marshal.Copy((IntPtr)((byte*)m.PData + r * m.RowPitch), o, r * w * 4, w * 4); ctx->Unmap((ID3D11Resource*)s, 0); Free(ref s); return o; }
}
