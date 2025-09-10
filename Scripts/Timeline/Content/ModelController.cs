using UnityEngine;

public class ModelController : MonoBehaviour
{
    private ModelContent mc;
    private Timer timer;
    private TimelineGrid timeline;

    [SerializeField] private float epsilon = 0.05f;
    private bool isCurrentlyVisible = false;

    public static ModelController Create(GameObject host, Timer time, bool _, ModelContent modelContent, TimelineGrid tlg)
    {
        var ctrl = host.AddComponent<ModelController>();
        ctrl.Init(time, modelContent, tlg);
        return ctrl;
    }

    public void Init(Timer time, ModelContent modelContent, TimelineGrid tlg)
    {
        timer = time;
        mc = modelContent;
        timeline = tlg;
    }

    public ModelContent getmc() => mc;

    private void Update()
    {
        if (timer == null || timeline == null || !timeline.getFlag()) return;

        float globalTime = timer.getCurrentTime();
        float start = mc.getStart();
        float end = mc.getEnd();

        bool shouldBeVisible = (globalTime >= start - epsilon && globalTime <= end + epsilon);

        if (shouldBeVisible)
        {
            if (!isCurrentlyVisible)
            {
                isCurrentlyVisible = true;
                mc.Show();
            }
            float localTime = globalTime - start;
            mc.SetAnimationTime(localTime, true);
        }
        else
        {
            if (isCurrentlyVisible)
            {
                isCurrentlyVisible = false;
                mc.Hide();
                mc.ResetAnimation();
            }
        }
    }

    public void ScrubTo(float globalTime, bool shouldPlay)
    {
        if (mc == null) return;

        float start = mc.getStart();
        float end = mc.getEnd();

        bool inRange = (globalTime >= start - epsilon && globalTime <= end + epsilon);

        if (inRange)
        {
            mc.Show();
            isCurrentlyVisible = true;
            float localTime = Mathf.Clamp(globalTime - start, 0f, mc.getLength());
            mc.SetAnimationTime(localTime, shouldPlay);
        }
        else
        {
            mc.Hide();
            mc.ResetAnimation();
            isCurrentlyVisible = false;
        }
    }

    public void ForceStop()
    {
        if (mc != null)
        {
            mc.Hide();
            mc.ResetAnimation();
        }
        isCurrentlyVisible = false;
    }

    public void ResetState()
    {
        isCurrentlyVisible = false;
        if (mc != null)
            mc.ResetAnimation();
    }
}