// Puts the finished picture of the game on the screen through an ordinary Unity camera. Works with the built-in pipeline and with scriptable ones.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Korada.Three.Host
{
    using Camera = UnityEngine.Camera; using Material = UnityEngine.Material; using Texture = UnityEngine.Texture; // not the ones of the small 3D library

    /// <summary>
    /// Sits on a camera that draws nothing itself. Makes the GpuUnity, keeps the picture as large as the view and shows it at the end of every frame.
    /// The host calls Gpu.BeginFrame(), lets the game draw, Gpu.EndFrame() in Update or LateUpdate; the rest happens here.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Camera)), AddComponentMenu("")]
    public sealed class KoradaScreen : MonoBehaviour
    {
        /// <summary>The graphics card side of the game. Exists from Awake to OnDestroy.</summary>
        public GpuUnity Gpu { get; private set; }
        /// <summary>Size of the view in pixels.</summary>
        public int Width { get; private set; } = 1;
        public int Height { get; private set; } = 1;
        /// <summary>Called when the view has a new size (new width, new height). GpuUnity has it already then, unless the game chooses the size of its picture itself (GpuUnity.Size): until it does so again the old size is stretched.</summary>
        public event Action<int, int> Resized;
        /// <summary>Turns the picture upside down, should a machine ever show it the wrong way round.</summary>
        public bool turned;
        /// <summary>False: the camera shows its own background instead, for example while the game loads.</summary>
        public bool visible = true;
        /// <summary>
        /// A picture laid over the whole view (menus, hints): RGBA in sRGB with colours already multiplied by alpha, mixed the way a browser does it. Null: nothing.
        /// The texture has to be made as "linear" so that Unity leaves its numbers alone. overlayFromTop: its first row is the top row.
        /// </summary>
        public Texture overlay; public bool overlayFromTop;

        Camera cam; Material show; AnisotropicFiltering oldAniso; int oldLimit, silent; internal int shown = -1; KoradaScreenGui spare; bool hooked; static readonly int Linear = Shader.PropertyToID("k_Dogrusal"), Turned = Shader.PropertyToID("k_Ters"), Over = Shader.PropertyToID("k_Ust"), HasOver = Shader.PropertyToID("k_UstVar"), OverTop = Shader.PropertyToID("k_UstTers");

        void Awake()
        {
            cam = GetComponent<Camera>(); cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.allowHDR = false; cam.allowMSAA = false; cam.depthTextureMode = DepthTextureMode.None; cam.renderingPath = RenderingPath.Forward;
            Measure(); Gpu = new GpuUnity(Width, Height); var s = Resources.Load<Shader>("golge/ekran") ?? Shader.Find("Hidden/Korada/ekran"); if (s != null && s.isSupported) show = new Material(s) { hideFlags = HideFlags.HideAndDontSave }; else Debug.LogError("[KORADA] Gölgelendirici eksik: Assets/Korada/Resources/golge/ekran.shader. Resim ekrana verilemez.");
        }
        void OnEnable()
        {
            // the game sets anisotropy for every texture itself; quality settings that change it for all of them would change the picture
            oldAniso = QualitySettings.anisotropicFiltering; oldLimit = QualitySettings.globalTextureMipmapLimit; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable; QualitySettings.globalTextureMipmapLimit = 0;
            RenderPipelineManager.endContextRendering += AfterAll; hooked = true;
        }
        void OnDisable() { if (hooked) { RenderPipelineManager.endContextRendering -= AfterAll; hooked = false; QualitySettings.anisotropicFiltering = oldAniso; QualitySettings.globalTextureMipmapLimit = oldLimit; } }
        void OnDestroy() { OnDisable(); Resized = null; if (spare != null) spare.Close(); spare = null; Gpu?.Dispose(); Gpu = null; if (show != null) DestroyImmediate(show); show = null; }

        void Measure() { Width = Mathf.Max(1, cam.pixelWidth); Height = Mathf.Max(1, cam.pixelHeight); }
        /// <summary>Looks whether the view has another size now. Call it before the game computes its next frame; Update does it too.</summary>
        public bool Fit() { int w = Width, h = Height; Measure(); if (w == Width && h == Height) return false; if (Gpu != null && !Gpu.Sized) Gpu.Resize(Width, Height); Resized?.Invoke(Width, Height); return true; }
        void Update()
        {
            Fit(); if (!visible || show == null || cam.targetTexture != null || shown >= Time.frameCount - 2) { silent = 0; return; }
            if (++silent > 20 && spare == null) { spare = gameObject.AddComponent<KoradaScreenGui>(); spare.hideFlags = HideFlags.HideAndDontSave; spare.host = this; } // neither way below has been taken: the spare one looks after it
        }

        /// <summary>Copies the picture into a target, or onto the screen if there is none.</summary>
        public void Show(RenderTexture to)
        {
            var p = Gpu?.Picture; if (p == null || show == null || !visible) return; show.SetFloat(Linear, QualitySettings.activeColorSpace == ColorSpace.Linear ? 1 : 0); show.SetFloat(Turned, turned ? 1 : 0); show.SetFloat(HasOver, overlay != null ? 1 : 0); show.SetFloat(OverTop, overlayFromTop ? 1 : 0); if (overlay != null) show.SetTexture(Over, overlay); Graphics.Blit(p, to, show, 0);
        }
        // the built-in pipeline calls this one after the camera has drawn (nothing)
        void OnRenderImage(RenderTexture from, RenderTexture to) { shown = Time.frameCount; if (Gpu?.Picture == null || show == null || !visible) Graphics.Blit(from, to); else Show(to); }
        // the scriptable ones never call it, they end here
        void AfterAll(ScriptableRenderContext c, List<Camera> l) { if (cam != null && cam.isActiveAndEnabled && l.Contains(cam)) { shown = Time.frameCount; Show(cam.targetTexture); } }
    }

    /// <summary>Shows the picture through Unity's old menu system, in case a render pipeline calls neither of the usual places. Draws nothing in a frame in which one of them was called.</summary>
    [DisallowMultipleComponent, AddComponentMenu("")]
    sealed class KoradaScreenGui : MonoBehaviour
    {
        internal KoradaScreen host; RenderTexture copy; bool said;
        void Awake() { useGUILayout = false; }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || host == null || !host.visible || host.shown == Time.frameCount || host.Gpu?.Picture == null) return; int w = host.Width, h = host.Height; if (copy != null && (copy.width != w || copy.height != h)) Drop();
            if (copy == null) { copy = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "KORADA ekran", hideFlags = HideFlags.HideAndDontSave }; copy.Create(); } if (!said) { said = true; Debug.LogWarning("[KORADA] Bu çizim hattı kamerayı alışılmış yoldan çağırmıyor; resim yedek yolla gösteriliyor."); }
            var old = RenderTexture.active; host.Show(copy); RenderTexture.active = old; GUI.depth = 1000; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), copy, ScaleMode.StretchToFill, false);
        }
        void Drop() { if (copy != null) { copy.Release(); DestroyImmediate(copy); } copy = null; }
        internal void Close() { Drop(); host = null; if (Application.isPlaying) Destroy(this); else DestroyImmediate(this); }
        void OnDestroy() => Drop();
    }
}
