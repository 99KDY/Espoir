using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class CTitleVideoBackground : MonoBehaviour
{
    private const float _REFERENCE_HEIGHT = 1080f;
    private static readonly int _SIGMA = Shader.PropertyToID("_Sigma");

    [SerializeField] private RawImage _image;
    [SerializeField] private Shader _blurShader;
    [Tooltip("영상 높이 1080px 기준 블러 강도입니다. 0이면 흐림을 끕니다.")]
    [SerializeField, Min(0f)] private float _blur = 4.5f;
    [Tooltip("영상이 완전히 나타날 때까지 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float _fadeTime = 1.6f;

    private VideoPlayer _player;
    private Material _blurMaterial;
    private RenderTexture _source;
    private RenderTexture _horizontalBlur;
    private RenderTexture _output;
    private long _renderedFrame = -1;
    private float _shownTime = -1f;

    private void Awake()
    {
        _player = GetComponent<VideoPlayer>();
        _player.playOnAwake = false;
        _player.isLooping = true;
        _player.audioOutputMode = VideoAudioOutputMode.None;
        _player.renderMode = VideoRenderMode.RenderTexture;
        _player.waitForFirstFrame = true;
        _player.skipOnDrop = true;
        if (_blurShader != null) _blurMaterial = new Material(_blurShader) { hideFlags = HideFlags.DontSave };
        if (_image != null) _image.color = new Color(1f, 1f, 1f, 0f);
    }

    private void OnEnable()
    {
        _player.prepareCompleted += OnPrepared;
        _player.Prepare();
    }

    private void OnDisable()
    {
        _player.prepareCompleted -= OnPrepared;
        _player.Stop();
        _player.targetTexture = null;
        if (_image != null)
        {
            _image.texture = null;
            _image.color = new Color(1f, 1f, 1f, 0f);
        }
        Release(ref _source);
        Release(ref _horizontalBlur);
        Release(ref _output);
        _renderedFrame = -1;
        _shownTime = -1f;
    }

    private void OnDestroy()
    {
        if (_blurMaterial != null) Destroy(_blurMaterial);
    }

    private void OnPrepared(VideoPlayer player)
    {
        int width = Mathf.Max(16, (int)player.width);
        int height = Mathf.Max(16, (int)player.height);
        _source = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        _horizontalBlur = CreateLinearTexture(width, height);
        _output = CreateLinearTexture(width, height);
        player.targetTexture = _source;
        if (_image != null) _image.texture = _output;
        player.Play();
    }

    private void LateUpdate()
    {
        if (_source == null || _blurMaterial == null) return;

        long frame = _player.frame;
        if (frame >= 0 && frame != _renderedFrame)
        {
            _blurMaterial.SetFloat(_SIGMA, _blur * _source.height / _REFERENCE_HEIGHT);
            Graphics.Blit(_source, _horizontalBlur, _blurMaterial, 0);
            Graphics.Blit(_horizontalBlur, _output, _blurMaterial, 1);
            _renderedFrame = frame;
        }

        if (_image == null) return;
        if (_shownTime < 0f)
        {
            if (!_player.isPlaying || frame < 1) return;
            _shownTime = Time.unscaledTime;
        }

        float alpha = _fadeTime <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - _shownTime) / _fadeTime);
        alpha = 1f - (1f - alpha) * (1f - alpha);
        if (!Mathf.Approximately(_image.color.a, alpha)) _image.color = new Color(1f, 1f, 1f, alpha);
    }

    private static RenderTexture CreateLinearTexture(int width, int height)
    {
        RenderTexture texture = new RenderTexture(width, height, 0,
            RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        return texture;
    }

    private static void Release(ref RenderTexture texture)
    {
        if (texture == null) return;
        texture.Release();
        Destroy(texture);
        texture = null;
    }
}
