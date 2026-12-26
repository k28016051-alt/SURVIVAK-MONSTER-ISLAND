using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class WaterSurfaceController : MonoBehaviour
{
    [SerializeField] private Vector2 textureScrollDirection = new Vector2(0.02f, 0.01f);
    [SerializeField] private float waveSpeed = 1f;
    [SerializeField] private float waveAmplitude = 0.08f;
    [SerializeField] private float waveFrequency = 1f;

    private Renderer waterRenderer;
    private MaterialPropertyBlock block;
    private Vector2 offset;

    private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
    private static readonly int MainTex = Shader.PropertyToID("_MainTex");
    private static readonly int WaveAmplitude = Shader.PropertyToID("_WaveAmplitude");
    private static readonly int WaveFrequency = Shader.PropertyToID("_WaveFrequency");
    private static readonly int WaveSpeed = Shader.PropertyToID("_WaveSpeed");

    private void Awake()
    {
        waterRenderer = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
    }

    private void Update()
    {
        offset += textureScrollDirection * (Time.deltaTime * waveSpeed);
        waterRenderer.GetPropertyBlock(block);
        block.SetVector(BaseMap, offset);
        block.SetVector(MainTex, offset);
        block.SetFloat(WaveAmplitude, waveAmplitude);
        block.SetFloat(WaveFrequency, waveFrequency);
        block.SetFloat(WaveSpeed, waveSpeed);
        waterRenderer.SetPropertyBlock(block);
    }
}