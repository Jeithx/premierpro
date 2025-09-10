using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class AudioController : MonoBehaviour
{
    private AudioContent ac;
    private Timer timer;
    private TimelineGrid grid;

    private AudioSource _source;
    private bool _ready;
    private bool isCurrentlyPlaying = false;

    public static AudioController Create(GameObject host, Timer time, AudioContent content, TimelineGrid tlg, string filePath)
    {
        var ctrl = host.AddComponent<AudioController>();
        ctrl.Init(time, content, tlg, filePath);
        return ctrl;
    }

    public void Init(Timer time, AudioContent content, TimelineGrid tlg, string filePath)
    {
        timer = time;
        ac = content;
        grid = tlg;

        _source = gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = false;

        StartCoroutine(LoadClipCoroutine(filePath));
    }

    public AudioContent getac() => ac;

    private IEnumerator LoadClipCoroutine(string filePath)
    {
        string url = "file:///" + filePath.Replace("\\", "/");
        using var req = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.UNKNOWN);
        yield return req.SendWebRequest();

        if (req.result != UnityWebRequest.Result.Success)
        {
            yield break;
        }

        var clip = DownloadHandlerAudioClip.GetContent(req);
        if (!clip)
        {
            yield break;
        }

        _source.clip = clip;
        _ready = true;

        ac?.SetAudioClip(clip);
        grid.ApplyAudioPreview(ac);
        GenerateWaveform(clip);
    }

    private void Update()
    {
        if (!_ready || _source == null || ac == null || timer == null || grid == null || !grid.getFlag())
        {
            return;
        }

        float globalTime = timer.getCurrentTime();
        float start = ac.getStart();
        float end = ac.getEnd();
        float localTime = globalTime - start;

        bool shouldBePlaying = (globalTime >= start && globalTime < end);

        if (shouldBePlaying)
        {
            if (!isCurrentlyPlaying)
            {
                isCurrentlyPlaying = true;
                _source.time = localTime;
                _source.Play();
            }
        }
        else
        {
            if (isCurrentlyPlaying)
            {
                isCurrentlyPlaying = false;
                _source.Pause();
            }
        }
    }

    public void ScrubTo(float timelineTime, bool shouldPlay)
    {
        if (!_ready || _source == null || ac == null || _source.clip == null) return;

        bool inRange = (timelineTime >= ac.getStart() && timelineTime <= ac.getEnd());

        if (inRange)
        {
            float local = Mathf.Clamp(timelineTime - ac.getStart(), 0f, ac.getLength());
            _source.time = local;

            if (shouldPlay)
            {
                if (!_source.isPlaying) _source.Play();
                isCurrentlyPlaying = true;
            }
            else
            {
                if (_source.isPlaying) _source.Pause();
                isCurrentlyPlaying = false;
            }
        }
        else
        {
            if (_source.isPlaying) _source.Pause();
            isCurrentlyPlaying = false;
        }
    }

    private void GenerateWaveform(AudioClip clip)
    {
        if (ac == null || clip == null) return;

        var tempGO = new GameObject("TempWaveformGen");
        var waveformGen = tempGO.AddComponent<WaveformRenderer>();

        waveformGen.clip = clip;
        waveformGen.width = 2048;  
        waveformGen.height = 48;   
        waveformGen.samplesPerPixel = 256;
        waveformGen.autoRenderOnEnable = false;
        waveformGen.Render();

        if (waveformGen.GetTexture() != null)
        {
            ac.WaveformTexture = waveformGen.GetTexture();
            UpdateWaveformDisplay();
        }


        Destroy(tempGO);
    }

    private void UpdateWaveformDisplay()
    {
        if (ac?.WaveformImage != null && ac.WaveformTexture != null)
        {
            ac.WaveformImage.texture = ac.WaveformTexture;

            float barWidth = ac.BarRT.rect.width;
            float contentLength = ac.getLength();
            float visibleRatio = 1f;

            ac.WaveformImage.uvRect = new Rect(0, 0, visibleRatio, 1);
        }
    }

    public void ForceStop()
    {
        if (_source) _source.Pause();
        isCurrentlyPlaying = false;
    }

    public void ResetState()
    {
        isCurrentlyPlaying = false;
    }
}