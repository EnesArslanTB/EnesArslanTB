// Draws nothing: to run the game's code quickly.
using System; using System.Collections.Generic; using Korada.Three;
public sealed class NullGpu : IGpu {
  public string Name => "null"; public int MaxAnisotropy => 8; public int draws; public bool Building(GpuProgram p) => false; public void Prepare(GpuProgram p) { } public void SetTarget(RenderTarget t, int layer) { } public void Viewport(int x, int y, int w, int h) { } public void Scissor(bool on, int x, int y, int w, int h) { } public void Clear(bool c, float r, float g, float b, float a, bool d) { } public void Draw(DrawCall d) { draws++; } public void CopyDepth(RenderTarget a, RenderTarget b) { } public void Mipmaps(Texture t) { }
  readonly Queue<Action> q = new Queue<Action>(); public void Read(RenderTarget t, int x, int y, int w, int h, Action<byte[]> done) { q.Enqueue(() => done(new byte[w * h * 4])); } public void Free(BufferGeometry g) { } public void Free(Texture t) { } public void Free(RenderTarget t) { } public void BeginFrame() { int n = q.Count; while (n-- > 0) q.Dequeue()(); } public void EndFrame() { }
}
