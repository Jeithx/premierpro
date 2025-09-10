using UnityEngine;

public class ImageController : MonoBehaviour
{
    private ImageContent ic;
    private Timer timer;
    private TimelineGrid timeline;

    [SerializeField] private float epsilon = 0.05f;
    private bool isCurrentlyVisible = false;

    public static ImageController Create(GameObject host, Timer time, ImageContent imageContent, TimelineGrid tlg)
    {
        var ctrl = host.AddComponent<ImageController>();
        ctrl.Init(time, imageContent, tlg);
        return ctrl;
    }

    public void Init(Timer time, ImageContent imc, TimelineGrid tlg)
    {
        timer = time;
        ic = imc;
        timeline = tlg;
    }

    public ImageContent getic() => ic;

    private void Update()
    {
        if (timer == null || timeline == null || !timeline.getFlag())
        {
            return;
        }

        float globalTime = timer.getCurrentTime();
        float length = timeline.GetLengthOverride(ic, ic.getLength());
        float start = ic.getStart();
        float end = start + length;

        bool shouldBeVisible = (globalTime >= start - epsilon && globalTime <= end + epsilon);

        if (shouldBeVisible)
        {
            if (!isCurrentlyVisible)
            {
                isCurrentlyVisible = true;
                timeline.ShowContent(ic, ic.GetTexture());
            }
        }
        else
        {
            if (isCurrentlyVisible)
            {
                isCurrentlyVisible = false;
                timeline.HideContent(ic);
            }
        }
    }

    public void ScrubTo(float globalTime, bool shouldPlay)
    {
        if (ic == null || timeline == null) return;

        float length = timeline.GetLengthOverride(ic, ic.getLength());
        float start = ic.getStart();
        float end = start + length;

        bool shouldBeVisible = (globalTime >= start - epsilon && globalTime <= end + epsilon);

        if (shouldBeVisible)
        {
            timeline.ShowContent(ic, ic.GetTexture());
            isCurrentlyVisible = true;
        }
        else
        {
            timeline.HideContent(ic);
            isCurrentlyVisible = false;
        }
    }

    public void ResetState()
    {
        isCurrentlyVisible = false;
    }
}