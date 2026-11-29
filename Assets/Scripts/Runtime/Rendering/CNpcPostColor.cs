using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class CNpcPostColor : MonoBehaviour
{
    private static readonly int _NPC_COLOR = Shader.PropertyToID("_NpcPostColor");
    private CommandBuffer _capture;
    private CommandBuffer _release;
    private Camera _camera;

    private void OnEnable()
    {
        _camera = GetComponent<Camera>();
        RenderTextureFormat format = _camera.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
        _capture = new CommandBuffer { name = "NPC Color" };
        _capture.GetTemporaryRT(_NPC_COLOR, -1, -1, 0, FilterMode.Point, format);
        _capture.Blit(BuiltinRenderTextureType.CameraTarget, _NPC_COLOR);
        _capture.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        _release = new CommandBuffer { name = "Release NPC Color" };
        _release.ReleaseTemporaryRT(_NPC_COLOR);
        _camera.AddCommandBuffer(CameraEvent.AfterForwardAlpha, _capture);
        _camera.AddCommandBuffer(CameraEvent.AfterEverything, _release);
    }

    private void OnDisable()
    {
        _camera.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, _capture);
        _camera.RemoveCommandBuffer(CameraEvent.AfterEverything, _release);
        _capture.Release();
        _release.Release();
    }
}
