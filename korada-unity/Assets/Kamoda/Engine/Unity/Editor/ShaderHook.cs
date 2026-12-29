// Lets the running game ask the Unity editor to compile shaders beforehand, several at a time, instead of stopping in the middle of a frame.
#if UNITY_EDITOR // also outside of an "Editor" folder's own assembly, should the project ever get assembly definitions
using UnityEditor;
using UnityEditor.Rendering;

namespace Korada.Three.Host
{
    [InitializeOnLoad]
    static class ShaderHook
    {
        static ShaderHook()
        {
            GpuUnity.EditorCompile = (material, pass, wait) => { bool old = ShaderUtil.allowAsyncCompilation; ShaderUtil.allowAsyncCompilation = !wait; ShaderUtil.CompilePass(material, pass, wait); ShaderUtil.allowAsyncCompilation = old; };
            GpuUnity.EditorReady = (material, pass) => ShaderUtil.IsPassCompiled(material, pass);
            GpuUnity.EditorBusy = () => ShaderUtil.anythingCompiling;
            GpuUnity.EditorError = shader =>
            {
                if (shader == null || !ShaderUtil.ShaderHasError(shader)) return null; foreach (var m in ShaderUtil.GetShaderMessages(shader)) if (m.severity == ShaderCompilerMessageSeverity.Error) return m.message + " (" + m.platform + ", satır " + m.line + ")"; return null;
            };
            GpuUnity.EditorAsync = (cmd, allow) => ShaderUtil.SetAsyncCompilation(cmd, allow); AssemblyReloadEvents.beforeAssemblyReload += GpuUnity.DisposeAll;
        }
    }
}
#endif
