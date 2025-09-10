using UnityEngine;
using UnityEngine.Video;

public class VideoController : MonoBehaviour
{
    private VideoContent vc;
    private Timer timer;
    private TimelineGrid timeline;
    private VideoPlayer player;

    [SerializeField] private float epsilon = 0.05f;
    private bool isCurrentlyPlaying = false;

    public static VideoController Create(GameObject host, Timer time, VideoContent videoContent, TimelineGrid tlg)
    {
        var ctrl = host.AddComponent<VideoController>();
        ctrl.Init(time, videoContent, tlg);
        return ctrl;
    }

    public void Init(Timer time, VideoContent videoContent, TimelineGrid tlg)
    {
        timer = time;
        vc = videoContent;
        timeline = tlg;
        player = vc.GetVideoPlayer();
    }

    public VideoContent getvc() => vc;

    private void Update()
    {
        if (player == null || timer == null || timeline == null || !timeline.getFlag())
        {
            return;
        }

        float globalTime = timer.getCurrentTime();
        float start = vc.getStart();
        float end = vc.getEnd();
        float localTime = globalTime - start;

        bool shouldBePlaying = (globalTime >= start && globalTime < end);

        if (shouldBePlaying)
        {
            if (!isCurrentlyPlaying)
            {
                isCurrentlyPlaying = true;
                timeline.ShowContent(vc, vc.GetTexture());
                player.time = localTime;
                player.Play();
            }
        }
        else
        {
            if (isCurrentlyPlaying)
            {
                isCurrentlyPlaying = false;
                player.Pause();
                timeline.HideContent(vc);
            }
        }
    }

    public void ScrubTo(float globalTime, bool shouldPlay)
    {
        if (vc == null || player == null) return;

        float start = vc.getStart();
        float end = vc.getEnd();

        bool inRange = (globalTime >= start - epsilon && globalTime <= end + epsilon);

        if (inRange)
        {
            timeline.ShowContent(vc, vc.GetTexture());
            float localTime = Mathf.Clamp(globalTime - start, 0f, vc.getLength());
            player.time = localTime;

            if (shouldPlay)
            {
                player.Play();
                isCurrentlyPlaying = true;
            }
            else
            {
                player.Play();
                player.Pause();
                isCurrentlyPlaying = false;
            }
        }
        else
        {
            player.Pause();
            timeline.HideContent(vc);
            isCurrentlyPlaying = false;
        }
    }

    public void ForceStop()
    {
        if (player != null) player.Pause();
        if (timeline != null) timeline.HideContent(vc);
        isCurrentlyPlaying = false;
    }

    public void ResetState()
    {
        isCurrentlyPlaying = false;
    }
}