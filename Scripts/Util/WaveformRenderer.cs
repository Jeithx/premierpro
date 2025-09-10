using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class WaveformRenderer : MonoBehaviour
{
    public AudioClip clip;
    public Color waveform = new Color(1f, 0.65f, 0f, 1f);
    public Color background = new Color(0.1f, 0.1f, 0.1f, 1f);

    [Range(64, 8192)] public int width = 2048;
    [Range(32, 1024)] public int height = 128;

    [Tooltip("Daha büyük değer = daha az detay, daha hızlı (frame başına). Örn: 256–2048")]
    public int samplesPerPixel = 512;

    [Tooltip("Zarfı tepe değere göre normalize et")]
    public bool normalizeToPeak = true;

    [Tooltip("Ölçek (gain) – normalize kapalıyken kullanışlıdır")]
    public float gain = 1f;

    public bool autoRenderOnEnable = true;

    RawImage img;

    private Texture2D tex;
    public Texture2D GetTexture() => tex;

    float[] mins, maxs;
    int peakCount;

    void Awake() => img = GetComponent<RawImage>();
    void OnEnable() { if (autoRenderOnEnable) Render(); }
#if UNITY_EDITOR
    void OnValidate() { if (autoRenderOnEnable && clip != null) Render(); }
#endif

    public void Render()
    {
        if (clip == null) return;

        BuildPeaks(clip, samplesPerPixel, normalizeToPeak, gain);

        int w = Mathf.Clamp(width, 8, 16384);
        int h = Mathf.Clamp(height, 8, 2048);

        if (tex == null || tex.width != w || tex.height != h)
        {
            tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
        }

        Color[] pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = background;

        // Tepe verisini tex genişliğine düzgün haritala (lineer)
        for (int x = 0; x < w; x++)
        {
            float t = (x / (float)w) * (peakCount - 1);
            int i0 = Mathf.FloorToInt(t);
            int i1 = Mathf.Min(i0 + 1, peakCount - 1);
            float u = t - i0;

            float pMin = Mathf.Lerp(mins[i0], mins[i1], u);
            float pMax = Mathf.Lerp(maxs[i0], maxs[i1], u);

            DrawColumn(pixels, w, h, x, pMin, pMax, waveform);
        }

        tex.SetPixels(pixels);
        tex.Apply(false);
        img.texture = tex;
        img.uvRect = new Rect(0, 0, 1, 1); // zoom/pan burada
    }

    void BuildPeaks(AudioClip c, int sppFrames, bool normalize, float gainMul)
    {
        int channels = c.channels;
        int frames = c.samples;                  // frame = kanalların toplamı değil!
        sppFrames = Mathf.Max(1, sppFrames);

        peakCount = Mathf.Max(1, Mathf.CeilToInt(frames / (float)sppFrames));
        mins = new float[peakCount];
        maxs = new float[peakCount];
        for (int i = 0; i < peakCount; i++) { mins[i] = 1f; maxs[i] = -1f; }

        const int blockFrames = 8192;            // blok boyu (frame cinsinden)
        float[] bigBuf = new float[blockFrames * channels];

        int offsetFrame = 0;
        while (offsetFrame < frames)
        {
            int readFrames = Mathf.Min(blockFrames, frames - offsetFrame);
            float[] buf = (readFrames == blockFrames) ? bigBuf : new float[readFrames * channels];

            // GetData'ta offset 'frame' cinsinden verilir
            c.GetData(buf, offsetFrame);

            // buf interleaved: L R L R ...
            for (int f = 0; f < readFrames; f++)
            {
                int baseIdx = f * channels;
                float v = 0f;
                for (int ch = 0; ch < channels; ch++)
                    v = Mathf.Max(v, Mathf.Abs(buf[baseIdx + ch]));

                v *= gainMul;

                int globalFrame = offsetFrame + f;
                int peakIdx = Mathf.Min((globalFrame / sppFrames), peakCount - 1);
                mins[peakIdx] = Mathf.Min(mins[peakIdx], -v);
                maxs[peakIdx] = Mathf.Max(maxs[peakIdx], v);
            }

            offsetFrame += readFrames;
        }

        if (normalize)
        {
            float peak = 1e-6f;
            for (int i = 0; i < peakCount; i++)
                peak = Mathf.Max(peak, Mathf.Max(Mathf.Abs(mins[i]), Mathf.Abs(maxs[i])));
            float inv = 1f / peak;
            for (int i = 0; i < peakCount; i++) { mins[i] *= inv; maxs[i] *= inv; }
        }

        // güvenlik için sınırla
        for (int i = 0; i < peakCount; i++)
        {
            mins[i] = Mathf.Clamp(mins[i], -1f, 0f);
            maxs[i] = Mathf.Clamp(maxs[i], 0f, 1f);
        }
    }

    static void DrawColumn(Color[] pixels, int w, int h, int x, float min, float max, Color col)
    {
        int mid = h / 2;
        int y0 = Mathf.RoundToInt(mid + min * mid);
        int y1 = Mathf.RoundToInt(mid + max * mid);
        if (y0 > y1) { int t = y0; y0 = y1; y1 = t; }
        y0 = Mathf.Clamp(y0, 0, h - 1);
        y1 = Mathf.Clamp(y1, 0, h - 1);

        // 1 piksel kalın dikey çizgi (istersen 2 px kalın)
        for (int y = y0; y <= y1; y++)
        {
            pixels[y * w + x] = col;
            if (x + 1 < w) pixels[y * w + x + 1] = col;
        }
    }

    /// <summary> Timeline zoom/pan: start01 = başlangıç (0–1), length01 = görünür uzunluk (0–1). </summary>
    public void SetView(float start01, float length01)
    {
        if (img == null) img = GetComponent<RawImage>();
        img.uvRect = new Rect(Mathf.Clamp01(start01), 0f, Mathf.Max(1e-4f, length01), 1f);
    }
}
