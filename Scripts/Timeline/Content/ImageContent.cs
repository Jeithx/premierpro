using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class ImageContent : Content
{
    private string _filePath;
    private Texture2D texture;
    public Texture2D GetTexture() => texture;

    public RectTransform BarRT { get; private set; }
    public string getPath() => _filePath;

    private readonly TimelineGrid _grid;

    public ImageContent(
        GameObject barPrefab,
        string path,
        int timeToPixel,
        RectTransform parentRow,
        float startingPoint)
    {
        if (!barPrefab) { Debug.LogError("ImageContent: barPrefab null."); return; }
        if (!parentRow) { Debug.LogError("ImageContent: parentRow null."); return; }

        panel = barPrefab;
        startTime = startingPoint;
        contentLength = 37f;
        _filePath = path;

        // TimelineGrid referansını al
        _grid = Object.FindObjectOfType<TimelineGrid>();

        byte[] data = File.ReadAllBytes(path);
        texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.LoadImage(data);

        var barRoot = Object.Instantiate(barPrefab);
        var rootRT = barRoot.GetComponent<RectTransform>() ?? barRoot.AddComponent<RectTransform>();
        rootRT.SetParent(parentRow, false);

        RectTransform rt =
            barRoot.transform.childCount > 0
                ? barRoot.transform.GetChild(0).GetComponent<RectTransform>()
                : rootRT;

        if (!rt) { Debug.LogError("ImageContent: bar prefab has no RectTransform."); return; }
        BarRT = rt;

        rt.SetParent(parentRow, false);
        rt.localScale = Vector3.one;
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);

        // Düzgün genişlik hesaplama
        float width = (_grid != null) ? _grid.TimeToX(contentLength) - _grid.TimeToX(0f) : (contentLength / 4f) * timeToPixel;
        float posX = (_grid != null) ? _grid.TimeToX(startTime) : (startTime / 4f) * timeToPixel;

        rt.anchoredPosition = new Vector2(posX, 0f);
        rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 50f);

        var img = rt.GetComponent<Image>() ?? rt.gameObject.AddComponent<Image>();
        img.color = Color.blue;
        img.raycastTarget = true;

        Debug.Log($"ImageContent created: length={contentLength}, width={width}, posX={posX}");
    }

    public void UpdateBarPosition()
    {
        if (BarRT == null || _grid == null) return;

        float width = _grid.TimeToX(contentLength) - _grid.TimeToX(0f);
        float posX = _grid.TimeToX(startTime);

        BarRT.anchoredPosition = new Vector2(posX, BarRT.anchoredPosition.y);
        BarRT.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);

        Debug.Log($"ImageContent bar updated: length={contentLength}, width={width}, posX={posX}");
    }

    public new void SetStart(float newStart)
    {
        startTime = Mathf.Max(0f, newStart);
        UpdateBarPosition();
    }

    public void SetLength(float newLength)
    {
        contentLength = Mathf.Max(0.1f, newLength);
        UpdateBarPosition();
    }
}