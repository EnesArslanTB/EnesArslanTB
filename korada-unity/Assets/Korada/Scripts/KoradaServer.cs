// Hands the files of the game to its window. It listens on this computer only (127.0.0.1); nothing can be reached from outside.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Korada
{
    public sealed class KoradaServer : IDisposable
    {
        static readonly Dictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".html", "text/html; charset=utf-8" }, { ".js", "text/javascript; charset=utf-8" }, { ".css", "text/css; charset=utf-8" }, { ".json", "application/json" },
            { ".png", "image/png" }, { ".webp", "image/webp" }, { ".jpg", "image/jpeg" }, { ".wasm", "application/wasm" },
        };

        readonly string root; // the folder of the game, ends with a separator
        readonly List<TcpClient> clients = new List<TcpClient>();
        readonly object bell = new object(); // rung when the game should close
        TcpListener listener;
        volatile bool running, closing, quitAsked;
        int lines; // open lines to the page

        public int Port { get; private set; }
        public bool QuitAsked { get { return quitAsked; } }
        public bool Linked { get { return Interlocked.CompareExchange(ref lines, 0, 0) > 0; } }

        public KoradaServer(string folder)
        {
            root = Path.GetFullPath(folder).TrimEnd('/', '\\') + Path.DirectorySeparatorChar;
        }

        // The saved game belongs to the address, so the first port is tried for a while before another one is taken.
        public bool Open(int first, int count, int patienceMs)
        {
            DateTime until = DateTime.UtcNow.AddMilliseconds(patienceMs);
            while (true)
            {
                if (Try(first)) return true;
                if (DateTime.UtcNow >= until) break;
                Thread.Sleep(150);
            }
            for (int i = 1; i < count; i++) if (Try(first + i)) return true;
            return false;
        }

        bool Try(int port)
        {
            TcpListener l = new TcpListener(IPAddress.Loopback, port);
            try { l.Start(32); }
            catch (SocketException) { return false; }
            listener = l; Port = port; running = true;
            new Thread(Accept) { IsBackground = true, Name = "Korada kapı" }.Start();
            return true;
        }

        void Accept()
        {
            while (running)
            {
                TcpClient c;
                try { c = listener.AcceptTcpClient(); }
                catch (Exception) { break; }
                lock (clients) clients.Add(c);
                new Thread(() => Talk(c)) { IsBackground = true, Name = "Korada dosya" }.Start();
            }
        }

        void Talk(TcpClient c)
        {
            try
            {
                c.NoDelay = true; c.SendTimeout = 30000;
                NetworkStream s = c.GetStream(); Reader r = new Reader(s);
                while (running && Answer(c, s, r)) { }
            }
            catch (Exception) { } // the page left
            finally { lock (clients) clients.Remove(c); try { c.Close(); } catch (Exception) { } }
        }

        // One request. Returns false when the connection is over.
        bool Answer(TcpClient c, NetworkStream s, Reader r)
        {
            string line = r.Line(); if (line == null) return false; if (line.Length == 0) return true;
            string[] w = line.Split(' '); if (w.Length < 3) return false;
            bool keep = true, local = false; int body = 0;
            for (string h = r.Line(); ; h = r.Line())
            {
                if (h == null) return false; if (h.Length == 0) break;
                int i = h.IndexOf(':'); if (i < 1) continue; string k = h.Substring(0, i).Trim().ToLowerInvariant(), v = h.Substring(i + 1).Trim();
                if (k == "connection") keep = !v.Equals("close", StringComparison.OrdinalIgnoreCase);
                else if (k == "host") local = v == "127.0.0.1:" + Port || v == "localhost:" + Port;
                else if (k == "content-length") int.TryParse(v, out body);
            }
            if (body > 0 && !r.Skip(Math.Min(body, 1 << 20))) return false;
            if (!local) { Head(s, "403 Forbidden", "text/plain", 0, false); return false; } // another site must not read through this door
            string path = w[1]; int q = path.IndexOf('?'); if (q >= 0) path = path.Substring(0, q);
            if (path == "/__cik") { if (w[0] == "POST") quitAsked = true; Head(s, "204 No Content", null, -1, keep); return keep; }
            if (path == "/__bag") { Line(c, s); return false; }
            if (w[0] != "GET" && w[0] != "HEAD") { Head(s, "405 Method Not Allowed", "text/plain", 0, keep); return keep; }
            if (path == "/favicon.ico") { Head(s, "204 No Content", null, -1, keep); return keep; }
            string file = Find(path); if (file == null) { Head(s, "404 Not Found", "text/plain", 0, keep); return keep; }
            using (FileStream f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                string type; if (!Types.TryGetValue(Path.GetExtension(file), out type)) type = "application/octet-stream";
                Head(s, "200 OK", type, f.Length, keep); if (w[0] == "HEAD") return keep;
                byte[] b = new byte[65536]; int n; while ((n = f.Read(b, 0, b.Length)) > 0) s.Write(b, 0, n);
            }
            return keep;
        }

        string Find(string path)
        {
            try
            {
                string p = Uri.UnescapeDataString(path).TrimStart('/'); if (p.Length == 0) p = "index.html";
                string f = Path.GetFullPath(Path.Combine(root, p.Replace('/', Path.DirectorySeparatorChar)));
                return f.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(f) ? f : null;
            }
            catch (Exception) { return null; }
        }

        static void Head(NetworkStream s, string status, string type, long length, bool keep)
        {
            StringBuilder t = new StringBuilder("HTTP/1.1 ").Append(status).Append("\r\n");
            if (type != null) t.Append("Content-Type: ").Append(type).Append("\r\n");
            if (length >= 0) t.Append("Content-Length: ").Append(length).Append("\r\n");
            t.Append("Cache-Control: no-cache\r\nX-Content-Type-Options: nosniff\r\nConnection: ").Append(keep ? "keep-alive" : "close").Append("\r\n\r\n");
            byte[] b = Encoding.ASCII.GetBytes(t.ToString()); s.Write(b, 0, b.Length);
        }

        // The page holds this line as long as it is open. That tells when its window was closed, and lets Unity close it.
        void Line(TcpClient c, NetworkStream s)
        {
            Head(s, "200 OK", "text/event-stream", -1, false); byte[] hum = Encoding.ASCII.GetBytes(":\n\n"), bye = Encoding.ASCII.GetBytes("event: kapan\ndata: 1\n\n");
            Interlocked.Increment(ref lines);
            try
            {
                bool told = false;
                while (running)
                {
                    if (c.Client.Poll(0, SelectMode.SelectRead) && c.Client.Available == 0) return;
                    if (closing && !told) { told = true; s.Write(bye, 0, bye.Length); } else s.Write(hum, 0, hum.Length);
                    lock (bell) if (told || !closing) Monitor.Wait(bell, told ? 50 : 500);
                }
            }
            finally { Interlocked.Decrement(ref lines); }
        }

        // Asks the page to close and gives it a moment to save.
        public void SayGoodbye(int waitMs)
        {
            if (!running || !Linked) return;
            lock (bell) { closing = true; Monitor.PulseAll(bell); }
            DateTime until = DateTime.UtcNow.AddMilliseconds(waitMs); while (Linked && DateTime.UtcNow < until) Thread.Sleep(20);
        }

        public void Dispose()
        {
            if (!running) return; running = false;
            try { listener.Stop(); } catch (Exception) { }
            lock (bell) Monitor.PulseAll(bell);
            lock (clients) foreach (TcpClient c in clients) try { c.Close(); } catch (Exception) { }
        }

        sealed class Reader // lines of a request
        {
            readonly NetworkStream s; readonly byte[] b = new byte[8192]; int at, end;
            public Reader(NetworkStream stream) { s = stream; }
            int Next() { if (at == end) { at = 0; end = s.Read(b, 0, b.Length); if (end <= 0) { end = 0; return -1; } } return b[at++]; }
            public string Line()
            {
                StringBuilder t = new StringBuilder();
                while (true) { int x = Next(); if (x < 0 || t.Length > 16384) return null; if (x == '\n') return t.ToString(); if (x != '\r') t.Append((char)x); }
            }
            public bool Skip(int n) { while (n-- > 0) if (Next() < 0) return false; return true; }
        }
    }
}
