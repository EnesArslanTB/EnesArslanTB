// Runs when Play is pressed, in any scene: opens the game in a window of its own and waits until it is closed.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Korada
{
    public sealed class KoradaGame : MonoBehaviour
    {
        const int FirstPort = 48731;
        static KoradaGame one;

        KoradaServer server; Process window; Texture2D cover; string problem; bool linked, ending; float lost = -1, opened; int vsync, rate; GUIStyle text, button;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (one != null) return;
            GameObject g = new GameObject("Kamoda"); DontDestroyOnLoad(g); one = g.AddComponent<KoradaGame>();
        }

        void Start()
        {
            vsync = QualitySettings.vSyncCount; rate = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 15; // the graphics card is left to the game
            Application.runInBackground = true; cover = Resources.Load<Texture2D>("KamodaKapak");
            if (Camera.allCamerasCount == 0) { Camera c = gameObject.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.cullingMask = 0; }
            string folder = Path.Combine(Application.streamingAssetsPath, "kamoda");
            if (!File.Exists(Path.Combine(folder, "index.html"))) { Fail("Oyunun dosyaları eksik. Assets/StreamingAssets/kamoda klasörünü zip dosyasından yeniden çıkar."); return; }
            server = new KoradaServer(folder); if (!server.Open(FirstPort, 20, 3000)) { server = null; Fail("Oyun için boş bir kapı bulunamadı. Bilgisayarı yeniden başlatıp bir daha dene."); return; }
            OpenWindow(PlayerBrowser);
        }

        void Fail(string t) { problem = t; Debug.LogError("Kamoda: " + t); }

        // ---- the window
        static bool PlayerBrowser // chosen in the welcome window: the usual browser instead of a window of its own
        {
#if UNITY_EDITOR
            get { return UnityEditor.SessionState.GetBool("korada.browser", false); }
#else
            get { return false; }
#endif
        }

        void OpenWindow(bool usual)
        {
            string url = "http://127.0.0.1:" + server.Port + "/?pencere=1"; linked = false; lost = -1; window = null; opened = Time.realtimeSinceStartup;
            if (!usual)
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), old = Path.Combine(home, "Korada"), data = Path.Combine(Directory.Exists(old) ? old : Path.Combine(home, "Kamoda"), "pencere"); // the account and the settings live here, under the older name where that was used already
                string args = "--app=\"" + url + "\" --user-data-dir=\"" + data + "\" --start-fullscreen --no-first-run --no-default-browser-check --disable-extensions --disable-sync --disable-background-mode --hide-crash-restore-bubble --force_high_performance_gpu --autoplay-policy=no-user-gesture-required";
                foreach (string exe in Browsers())
                {
                    if (!File.Exists(exe)) continue;
                    try { Directory.CreateDirectory(data); window = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = Path.DirectorySeparatorChar == '\\' }); return; }
                    catch (Exception e) { Debug.LogWarning("Kamoda: " + exe + " açılamadı, sıradaki deneniyor. " + e.Message); }
                }
            }
            Application.OpenURL(url);
        }

        static IEnumerable<string> Browsers()
        {
            string[] places = { Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetEnvironmentVariable("ProgramFiles(x86)"), Environment.GetEnvironmentVariable("ProgramW6432"), Environment.GetEnvironmentVariable("LocalAppData") };
            string[] names = { @"Google\Chrome\Application\chrome.exe", @"Microsoft\Edge\Application\msedge.exe", @"Yandex\YandexBrowser\Application\browser.exe" };
            foreach (string n in names) foreach (string p in places) if (!string.IsNullOrEmpty(p)) yield return p + "\\" + n;
            yield return "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"; yield return "/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge";
            yield return "/usr/bin/google-chrome"; yield return "/usr/bin/chromium"; yield return "/usr/bin/microsoft-edge";
        }

        void Update()
        {
            if (server == null || ending) return;
            if (server.QuitAsked) { End(); return; }
            bool gone = Gone();
            if (server.Linked) { linked = true; lost = -1; if (gone) window = null; } // the new program handed the page to a window that was still open
            else if (linked)
            {
                if (gone) { End(); return; }
                if (lost < 0) lost = Time.realtimeSinceStartup; else if (Time.realtimeSinceStartup - lost > 25f) End(); // a page that starts again needs a while
            }
        }

        bool Gone()
        {
            try { return window != null && window.HasExited; }
            catch (Exception) { window = null; return false; }
        }

        // ---- the end
        void End()
        {
            ending = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OnApplicationQuit() { Close(); }
        void OnDestroy() { Close(); if (one == this) one = null; }

        void Close()
        {
            if (server == null) return; KoradaServer s = server; server = null; s.SayGoodbye(1500); s.Dispose();
            QualitySettings.vSyncCount = vsync; Application.targetFrameRate = rate;
            Process p = window; window = null; if (p == null) return;
            new Thread(() => { try { if (!p.WaitForExit(4000)) p.Kill(); } catch (Exception) { } }) { IsBackground = true }.Start(); // only if it did not close by itself
        }

        // ---- what Unity's own picture shows meanwhile
        void OnGUI()
        {
            float w = Screen.width, h = Screen.height, k = Mathf.Max(0.6f, h / 720f); if (cover != null) GUI.DrawTexture(new Rect(0, 0, w, h), cover, ScaleMode.ScaleAndCrop);
            if (text == null) { text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true }; text.normal.textColor = Color.white; button = new GUIStyle(GUI.skin.button); }
            text.fontSize = Mathf.RoundToInt(20 * k); button.fontSize = Mathf.RoundToInt(18 * k); float bw = 300 * k, bh = 46 * k, y = h - 190 * k;
            Color old = GUI.color; GUI.color = new Color(0, 0, 0, 0.62f); GUI.DrawTexture(new Rect(0, y - 14 * k, w, h - y + 14 * k), Texture2D.whiteTexture); GUI.color = old;
            bool late = server != null && !server.Linked && Time.realtimeSinceStartup - (lost < 0 ? opened : lost) > 15f && (!linked || lost >= 0);
            GUI.Label(new Rect(20 * k, y, w - 40 * k, 74 * k), problem ?? (late ? "Oyunun penceresini göremiyorsan soldaki düğmeye bas." : linked ? "Oyun kendi penceresinde açık. Çıkmak için oyunda Esc, sonra Oyundan çık." : "Oyun penceresi açılıyor. İlk açılış birkaç saniye sürer."), text);
            if (late && GUI.Button(new Rect(w / 2 - bw - 8 * k, y + 88 * k, bw, bh), "Tarayıcıda aç", button)) OpenWindow(true);
            if (GUI.Button(new Rect(late ? w / 2 + 8 * k : (w - bw) / 2, y + 88 * k, bw, bh), "Bitir", button)) End();
        }
    }
}
