// What greets you when the project is opened: a scene to press Play in, and a window with a large button that does the same.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Korada
{
    [InitializeOnLoad]
    static class KoradaSetup
    {
        public const string ScenePath = "Assets/Kamoda/Kamoda.unity"; const string Seen = "korada.opened";

        static KoradaSetup() { EditorApplication.delayCall += Look; }

        static void Look()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Seen, false)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Look; return; }
            SessionState.SetBool(Seen, true); Prepare(); KoradaWelcome.Open();
        }

        // Makes the scene the first time, later only opens it. A scene you are working in is left alone.
        public static void Prepare()
        {
            Scene now = SceneManager.GetActiveScene(); if (now.path == ScenePath || now.isDirty) return;
            if (File.Exists(ScenePath)) { if (string.IsNullOrEmpty(now.path)) EditorSceneManager.OpenScene(ScenePath); return; }
            Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera c = new GameObject("Kamera").AddComponent<Camera>(); c.tag = "MainCamera"; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black; c.cullingMask = 0;
            EditorSceneManager.SaveScene(s, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Kamoda"; PlayerSettings.productName = "Kamoda"; PlayerSettings.runInBackground = true; PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 960; PlayerSettings.defaultScreenHeight = 540;
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Kamoda/Oyna")]
        static void PlayFromMenu() { Play(false); }

        public static void Play(bool usualBrowser)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool("korada.browser", usualBrowser); Prepare(); EditorApplication.isPlaying = true;
        }
    }

    public sealed class KoradaWelcome : EditorWindow
    {
        Texture2D cover; GUIStyle text, big;

        [MenuItem("Kamoda/Başlangıç penceresi")]
        public static void Open()
        {
            KoradaWelcome w = GetWindow<KoradaWelcome>(true, "Kamoda", true); w.minSize = w.maxSize = new Vector2(640, 528);
        }

        void OnGUI()
        {
            if (cover == null) cover = Resources.Load<Texture2D>("KamodaKapak");
            if (cover != null) GUI.DrawTexture(new Rect(0, 0, 640, 360), cover, ScaleMode.ScaleAndCrop);
            if (text == null) { text = new GUIStyle(EditorStyles.wordWrappedLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 13 }; big = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold }; }
            bool on = EditorApplication.isPlayingOrWillChangePlaymode;
            if (GUI.Button(new Rect(170, 374, 300, 56), on ? "Durdur" : "Oyna", big)) { if (on) EditorApplication.isPlaying = false; else KoradaSetup.Play(false); }
            GUI.Label(new Rect(20, 436, 600, 40), "Oyun kendi penceresinde, tam ekran açılır. İsmini ve şifreni yazıp giriş yap, sonra Oyna düğmesine bas.", text);
            using (new EditorGUI.DisabledScope(on)) if (GUI.Button(new Rect(170, 486, 300, 28), "Her zaman kullandığım tarayıcıda aç")) KoradaSetup.Play(true);
        }
    }
}
