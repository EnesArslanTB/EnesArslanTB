using System; using Korada.Dom;
/// Two crossing strokes, as the close cross has them.
static class CrossTest {
  public static void Run(string[] a) {
    var p = Painter.PathOf(a.Length > 1 ? a[1] : "M6 6l12 12M18 6L6 18"); double k = a.Length > 2 ? double.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture) : 22 / 24.0, w = a.Length > 3 ? double.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture) : 1.8; int N = a.Length > 4 ? int.Parse(a[4]) : 24; var m = new Mat(k, 0, 0, k, 0, 0); var o = new PathData(); new Stroker().Run(p, o, w, Cap.Round, Join.Round, 4, k); var s = new Scan(); var d = new byte[N * N]; s.Begin(); s.Add(o, m, 0, 0); s.Sweep(N, N, d, 0, N, false);
    for (int y = 0; y < N; y++) { string l = ""; for (int x = 0; x < N; x++) l += $"{d[y * N + x],4}"; Console.WriteLine(l); } Console.WriteLine("points " + o.n);
  }
}
