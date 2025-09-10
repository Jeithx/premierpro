using System;
using System.Collections.Generic;
using System.Xml.Linq;
using System.IO;
using System.Linq;
using UnityEngine;
using System.Collections;
using System.Globalization;
using UnityEngine.UI;

public class TimelineXMLSerializer : MonoBehaviour
{
    [Header("References")]
    public TimelineGrid timelineGrid;
    public TimelineConfig config;

    [Header("Model Registry")]
    public List<ModelEntry> modelRegistry = new List<ModelEntry>();

    [System.Serializable]
    public class ModelEntry
    {
        public string name;
        public GameObject prefab;
    }

    [System.Serializable]
    public class WindowData
    {
        public float posX;
        public float posY;
        public float width;
        public float height;
        public float anchorMinX = 0.5f;
        public float anchorMinY = 0.5f;
        public float anchorMaxX = 0.5f;
        public float anchorMaxY = 0.5f;
        public float pivotX = 0.5f;
        public float pivotY = 0.5f;
    }


    public void ExportToXML(string filePath)
    {
        try
        {
            XDocument doc = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                CreateProjectElement()
            );

            doc.Save(filePath);
            Debug.Log($"Timeline exported to: {filePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Export failed: {e.Message}\n{e.StackTrace}");
        }
    }

    private XElement CreateProjectElement()
    {
        var project = new XElement("TimelineProject",
            new XAttribute("version", "3.1"),
            new XAttribute("timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
            new XAttribute("resolution", $"{Screen.width}x{Screen.height}")
        );

        if (config != null)
        {
            project.Add(new XElement("Settings",
                new XAttribute("gridCellPixels", config.gridCellHorizontalPixelCount),
                new XAttribute("laneHeight", config.laneHeight),
                new XAttribute("snapThreshold", config.snapPixelThreshold),
                new XAttribute("enablePreviews", config.enablePreviews)
            ));
        }

        var allClips = new List<ClipExportData>();

        var videoControllers = timelineGrid.GetVideoControllers();
        foreach (var controller in videoControllers)
        {
            var content = controller.getvc();
            if (content != null)
            {
                allClips.Add(new ClipExportData
                {
                    Content = content,
                    Type = "Video",
                    Controller = controller,
                    Track = GetContentTrack(content)
                });
            }
        }

        var imageControllers = timelineGrid.GetImageControllers();
        foreach (var controller in imageControllers)
        {
            var content = controller.getic();
            if (content != null)
            {
                allClips.Add(new ClipExportData
                {
                    Content = content,
                    Type = "Image",
                    Controller = controller,
                    Track = GetContentTrack(content)
                });
            }
        }

        var audioControllers = timelineGrid.GetAudioControllers();
        foreach (var controller in audioControllers)
        {
            var content = controller.getac();
            if (content != null)
            {
                allClips.Add(new ClipExportData
                {
                    Content = content,
                    Type = "Audio",
                    Controller = controller,
                    Track = GetContentTrack(content)
                });
            }
        }

        var modelControllers = timelineGrid.modelControllerList;
        foreach (var controller in modelControllers)
        {
            var content = controller.getmc();
            if (content != null)
            {
                allClips.Add(new ClipExportData
                {
                    Content = content,
                    Type = "Model",
                    Controller = controller,
                    Track = GetContentTrack(content)
                });
            }
        }

        var tracks = allClips.GroupBy(c => c.Track).OrderBy(g => g.Key);
        var tracksElement = new XElement("Tracks");
        foreach (var trackGroup in tracks)
        {
            var trackElement = new XElement("Track", new XAttribute("id", trackGroup.Key));
            var clipsElement = new XElement("Clips");
            foreach (var clipData in trackGroup.OrderBy(c => c.Content.getStart()))
            {
                clipsElement.Add(CreateClipElement(clipData));
            }
            trackElement.Add(clipsElement);
            tracksElement.Add(trackElement);
        }

        project.Add(tracksElement);

        return project;
    }

    private class ClipExportData
    {
        public Content Content;
        public string Type;
        public object Controller;
        public int Track;
    }

    private int GetContentTrack(Content content)
    {
        var barManager = timelineGrid.GetBarManager();
        var trackManager = timelineGrid.GetTrackManager();

        if (barManager != null && trackManager != null && barManager.GetContentToBar().TryGetValue(content, out var bar))
        {
            return trackManager.GetRowIndexOf(bar.parent as RectTransform);
        }
        return content.GetLayer();
    }

    private XElement CreateClipElement(ClipExportData clipData)
    {
        var content = clipData.Content;
        var clip = new XElement("Clip");

        clip.Add(new XAttribute("type", clipData.Type));
        clip.Add(new XAttribute("start", content.getStart().ToString("F3", CultureInfo.InvariantCulture)));
        clip.Add(new XAttribute("track", clipData.Track));

        switch (clipData.Type)
        {
            case "Video":
                clip.Add(new XAttribute("path", (content as VideoContent).getPath()));
                break;
            case "Image":
                var ic = content as ImageContent;
                clip.Add(new XAttribute("path", ic.getPath()));
                float imageDuration = timelineGrid.GetLengthOverride(ic, ic.getLength());
                clip.Add(new XAttribute("duration", imageDuration.ToString("F3", CultureInfo.InvariantCulture)));
                break;
            case "Audio":
                clip.Add(new XAttribute("path", (content as AudioContent).getPath()));
                break;
            case "Model":
                var mc = content as ModelContent;
                var prefabField = typeof(ModelContent).GetField("_modelPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                GameObject prefab = prefabField?.GetValue(mc) as GameObject;
                if (prefab != null)
                {
                    clip.Add(new XAttribute("prefabName", GetModelName(prefab)));
                }
                string animName = mc.GetInitialAnimationName();
                if (!string.IsNullOrEmpty(animName))
                {
                    clip.Add(new XAttribute("animation", animName));
                }
                break;
        }

        var windowData = GetWindowData(content);
        if (windowData != null)
        {
            var windowElement = new XElement("Window",
                new XAttribute("posX", windowData.posX.ToString("F2", CultureInfo.InvariantCulture)),
                new XAttribute("posY", windowData.posY.ToString("F2", CultureInfo.InvariantCulture)),
                new XAttribute("width", windowData.width.ToString("F2", CultureInfo.InvariantCulture)),
                new XAttribute("height", windowData.height.ToString("F2", CultureInfo.InvariantCulture)),
                new XAttribute("anchorMinX", windowData.anchorMinX.ToString("F3", CultureInfo.InvariantCulture)),
                new XAttribute("anchorMinY", windowData.anchorMinY.ToString("F3", CultureInfo.InvariantCulture)),
                new XAttribute("anchorMaxX", windowData.anchorMaxX.ToString("F3", CultureInfo.InvariantCulture)),
                new XAttribute("anchorMaxY", windowData.anchorMaxY.ToString("F3", CultureInfo.InvariantCulture)),
                new XAttribute("pivotX", windowData.pivotX.ToString("F3", CultureInfo.InvariantCulture)),
                new XAttribute("pivotY", windowData.pivotY.ToString("F3", CultureInfo.InvariantCulture))
            );
            clip.Add(windowElement);
        }
        return clip;
    }

    private WindowData GetWindowData(Content content)
    {
        var windowManager = timelineGrid.GetWindowManager();
        if (windowManager == null || !windowManager.WindowExistsFor(content))
        {
            return null;
        }

        RectTransform rootRT = windowManager.GetWindowRoot(content);
        if (rootRT != null)
        {
            return new WindowData
            {
                posX = rootRT.anchoredPosition.x,
                posY = rootRT.anchoredPosition.y,
                width = rootRT.rect.width,
                height = rootRT.rect.height,
                anchorMinX = rootRT.anchorMin.x,
                anchorMinY = rootRT.anchorMin.y,
                anchorMaxX = rootRT.anchorMax.x,
                anchorMaxY = rootRT.anchorMax.y,
                pivotX = rootRT.pivot.x,
                pivotY = rootRT.pivot.y
            };
        }
        return null;
    }


    public void ImportFromXML(string filePath)
    {
        if (!File.Exists(filePath))
        {
            Debug.LogError($"File not found: {filePath}");
            return;
        }

        try
        {
            XDocument doc = XDocument.Load(filePath);
            var root = doc.Root;

            if (root.Name != "TimelineProject")
            {
                Debug.LogError("Invalid XML format");
                return;
            }

            string savedResolution = root.Attribute("resolution")?.Value;
            if (!string.IsNullOrEmpty(savedResolution))
            {
                Debug.Log($"XML was created at resolution: {savedResolution}, current: {Screen.width}x{Screen.height}");
            }

            timelineGrid.ClearAll();
            StartCoroutine(ImportAfterClear(root));
        }
        catch (Exception e)
        {
            Debug.LogError($"Import failed: {e.Message}\n{e.StackTrace}");
        }
    }

    private IEnumerator ImportAfterClear(XElement root)
    {
        yield return new WaitForEndOfFrame();

        var settingsElement = root.Element("Settings");
        if (settingsElement != null && config != null)
        {
            config.gridCellHorizontalPixelCount = GetIntAttribute(settingsElement, "gridCellPixels", 20);
            config.laneHeight = GetFloatAttribute(settingsElement, "laneHeight", 60f);
            config.snapPixelThreshold = GetFloatAttribute(settingsElement, "snapThreshold", 10f);
            config.enablePreviews = GetBoolAttribute(settingsElement, "enablePreviews", true);
        }

        var tracks = root.Element("Tracks")?.Elements("Track");
        if (tracks != null)
        {
            yield return StartCoroutine(ImportClipsWithTracks(tracks));
        }

        Debug.Log($"Timeline imported successfully");
    }

    private IEnumerator ImportClipsWithTracks(IEnumerable<XElement> tracks)
    {
        int maxTrackId = 0;
        foreach (var track in tracks)
        {
            int trackId = GetIntAttribute(track, "id", 0);
            maxTrackId = Mathf.Max(maxTrackId, trackId);
        }

        while (timelineGrid.GetTrackCount() <= maxTrackId)
        {
            timelineGrid.CreateNewTrack();
            yield return new WaitForEndOfFrame();
        }

        var allClipData = new List<(XElement clip, int trackId, float startTime)>();
        foreach (var track in tracks)
        {
            int trackId = GetIntAttribute(track, "id", 0);
            var clips = track.Element("Clips")?.Elements("Clip");
            if (clips != null)
            {
                foreach (var clip in clips)
                {
                    float startTime = GetFloatAttribute(clip, "start", 0);
                    allClipData.Add((clip, trackId, startTime));
                }
            }
        }

        allClipData.Sort((a, b) =>
        {
            int trackCompare = a.trackId.CompareTo(b.trackId);
            if (trackCompare != 0) return trackCompare;
            return a.startTime.CompareTo(b.startTime);
        });


        foreach (var (clip, trackId, startTime) in allClipData)
        {
            yield return StartCoroutine(ImportClipToTrackFixed(clip, trackId, startTime));
            yield return new WaitForSeconds(0.05f); // Daha kısa bekleme
        }


        timelineGrid.FixContentLayers();
    }

    private IEnumerator ImportClipToTrackFixed(XElement clipElement, int trackId, float startTime)
    {
        string type = clipElement.Attribute("type")?.Value;

        Debug.Log($"=== IMPORTING {type} to TRACK {trackId} at time {startTime:F2} ===");

        Content addedContent = null;

        switch (type)
        {
            case "Video":
                string videoPath = clipElement.Attribute("path")?.Value;
                if (!string.IsNullOrEmpty(videoPath) && File.Exists(videoPath))
                {
                    Debug.Log($"Adding video: {videoPath} to track {trackId} at time {startTime:F2}");


                    addedContent = AddVideoClipWithStartTime(videoPath, trackId, startTime);

                    yield return new WaitForEndOfFrame();
                }
                else
                {
                    Debug.LogWarning($"Video file not found: {videoPath}");
                    yield break;
                }
                break;

            case "Image":
                string imagePath = clipElement.Attribute("path")?.Value;
                float imageDuration = GetFloatAttribute(clipElement, "duration", 5f);

                if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
                {
                    Debug.Log($"Adding image: {imagePath} to track {trackId} at time {startTime:F2} with duration {imageDuration:F2}");


                    addedContent = AddImageWithStartTimeAndDuration(imagePath, trackId, startTime, imageDuration);

                    yield return new WaitForEndOfFrame();
                }
                else
                {
                    Debug.LogWarning($"Image file not found: {imagePath}");
                    yield break;
                }
                break;

            case "Audio":
                string audioPath = clipElement.Attribute("path")?.Value;
                if (!string.IsNullOrEmpty(audioPath) && File.Exists(audioPath))
                {
                    Debug.Log($"Adding audio: {audioPath} to track {trackId} at time {startTime:F2}");


                    addedContent = AddAudioWithStartTime(audioPath, trackId, startTime);

                    yield return new WaitForEndOfFrame();
                }
                else
                {
                    Debug.LogWarning($"Audio file not found: {audioPath}");
                    yield break;
                }
                break;

            case "Model":
                string prefabName = clipElement.Attribute("prefabName")?.Value;
                string animationName = clipElement.Attribute("animation")?.Value;

                if (!string.IsNullOrEmpty(prefabName))
                {
                    GameObject prefab = GetModelPrefab(prefabName);
                    if (prefab != null)
                    {
                        float modelDuration = GetAnimationDuration(prefab, animationName);
                        Debug.Log($"Adding model: {prefabName} to track {trackId} at time {startTime:F2} with duration {modelDuration:F2}");


                        addedContent = AddModelWithStartTime(prefab, trackId, startTime, modelDuration, animationName);

                        yield return new WaitForEndOfFrame();
                    }
                    else
                    {
                        Debug.LogWarning($"Model prefab not found: {prefabName}");
                        yield break;
                    }
                }
                break;
        }


        if (addedContent != null)
        {
            var windowElement = clipElement.Element("Window");
            if (windowElement != null)
            {
               
                StartCoroutine(ApplyWindowDataWhenReady(addedContent, windowElement));
            }


            addedContent.SetLayer(trackId);

            Debug.Log($"Content successfully added to track {trackId} at time {startTime:F2}");
        }
        else
        {
            Debug.LogWarning($"Could not find added content for {type}");
        }
    }



    private VideoContent AddVideoClipWithStartTime(string path, int trackId, float startTime)
    {
        var trackManager = timelineGrid.GetTrackManager();
        var config = timelineGrid.GetConfig();
        var trackRows = trackManager.GetTrackRows();


        trackManager.EnsureRowsAtLeast(trackId + 1, config, timelineGrid.headerPrefab, timelineGrid.headersParent);


        var clip = new VideoContent(
            timelineGrid.VideoPrefab,
            timelineGrid.barPrefab,
            path,
            config.gridCellHorizontalPixelCount,
            trackRows[trackId],
            startTime,
            timelineGrid
        );


        var host = new GameObject($"VideoController_Import");
        host.transform.SetParent(timelineGrid.transform, false);
        var controller = VideoController.Create(host, timelineGrid.GetTimer(), clip, timelineGrid);


        timelineGrid.GetVideoControllers().Add(controller);


        StartCoroutine(RegisterVideoBarWhenReady(clip));


        timelineGrid.EnsureWidthForTime(startTime + 0.1f);

        return clip;
    }

    private ImageContent AddImageWithStartTimeAndDuration(string path, int trackId, float startTime, float duration)
    {
        var trackManager = timelineGrid.GetTrackManager();
        var config = timelineGrid.GetConfig();
        var trackRows = trackManager.GetTrackRows();


        trackManager.EnsureRowsAtLeast(trackId + 1, config, timelineGrid.headerPrefab, timelineGrid.headersParent);


        var clip = new ImageContent(
            timelineGrid.barPrefab,
            path,
            config.gridCellHorizontalPixelCount,
            trackRows[trackId],
            startTime
        );


        clip.SetLength(duration);
        timelineGrid.GetContentManager().SetImageLength(clip, duration);


        var host = new GameObject($"ImageController_Import");
        host.transform.SetParent(timelineGrid.transform, false);
        var controller = ImageController.Create(host, timelineGrid.GetTimer(), clip, timelineGrid);


        timelineGrid.GetImageControllers().Add(controller);


        if (clip.BarRT)
        {
            timelineGrid.GetBarManager().RegisterBar(clip.BarRT, clip, isImage: true);
        }


        timelineGrid.EnsureWidthForTime(startTime + duration);

        return clip;
    }

    private AudioContent AddAudioWithStartTime(string path, int trackId, float startTime)
    {
        var trackManager = timelineGrid.GetTrackManager();
        var config = timelineGrid.GetConfig();
        var trackRows = trackManager.GetTrackRows();


        trackManager.EnsureRowsAtLeast(trackId + 1, config, timelineGrid.headerPrefab, timelineGrid.headersParent);


        var clip = new AudioContent(
            timelineGrid.barPrefab,
            path,
            config.gridCellHorizontalPixelCount,
            trackRows[trackId],
            startTime,
            timelineGrid
        );


        var host = new GameObject($"AudioController_Import");
        host.transform.SetParent(timelineGrid.transform, false);
        var controller = AudioController.Create(host, timelineGrid.GetTimer(), clip, timelineGrid, path);


        timelineGrid.GetAudioControllers().Add(controller);


        if (clip.BarRT)
        {
            timelineGrid.GetBarManager().RegisterBar(clip.BarRT, clip, isImage: false);
        }


        timelineGrid.EnsureWidthForTime(startTime + 0.1f);

        return clip;
    }

    private ModelContent AddModelWithStartTime(GameObject prefab, int trackId, float startTime, float duration, string animationName)
    {
        var trackManager = timelineGrid.GetTrackManager();
        var config = timelineGrid.GetConfig();
        var trackRows = trackManager.GetTrackRows();


        trackManager.EnsureRowsAtLeast(trackId + 1, config, timelineGrid.headerPrefab, timelineGrid.headersParent);


        var modelContent = new ModelContent(
            prefab,
            timelineGrid.barPrefab,
            config.gridCellHorizontalPixelCount,
            timelineGrid.contextMenuPrefab,
            trackRows[trackId],
            startTime,
            duration
        );


        if (!string.IsNullOrEmpty(animationName))
        {
            modelContent.SetInitialAnimation(animationName);
        }


        var host = new GameObject($"ModelController_Import");
        host.transform.SetParent(timelineGrid.transform, false);
        var controller = ModelController.Create(host, timelineGrid.GetTimer(), true, modelContent, timelineGrid);


        timelineGrid.modelControllerList.Add(controller);


        if (modelContent.BarRT)
        {
            timelineGrid.GetBarManager().RegisterBar(modelContent.BarRT, modelContent, isImage: false);
        }


        timelineGrid.EnsureWidthForTime(startTime + duration);

        return modelContent;
    }

    private IEnumerator RegisterVideoBarWhenReady(VideoContent clip)
    {
        while (clip == null || clip.BarRT == null)
        {
            yield return null;
        }

        yield return new WaitForEndOfFrame();

        if (timelineGrid.scrollViewContent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(timelineGrid.scrollViewContent);
        }

        yield return null;

        timelineGrid.GetBarManager().RegisterBar(clip.BarRT, clip, isImage: false);
        timelineGrid.UpdateTimeRuler();
    }

    // ApplyWindowData metoduna bu debug kodunu ekle
    private void ApplyWindowData(Content content, XElement windowElement)
    {
        // ================== TEST KODU BAŞLANGICI ==================
        var windowManager = timelineGrid.GetWindowManager();

        if (windowManager == null)
        {
            Debug.LogError("HATA! WindowManager bulunamadı!");
            return;
        }

        if (!windowManager.WindowExistsFor(content))
        {
            Debug.LogError($"HATA! ApplyWindowData çağrıldığında '{content.GetType().Name}' için bir pencere HENÜZ YOK! Sorun bu.");
            return; // Pencere yoksa devam etmenin anlamı yok.
        }

        RectTransform rootRT = windowManager.GetWindowRoot(content);
        if (rootRT == null)
        {
            Debug.LogError($"HATA! Pencere var olarak gözüküyor ama RectTransform'u (rootRT) null! Pencere tam olarak oluşturulmamış. Sorun bu.");
            return;
        }

        Debug.Log($"ApplyWindowData: '{content.GetType().Name}' için pencere bulundu. Ayarları yazmadan ÖNCEKİ mevcut pozisyonu: {rootRT.anchoredPosition}");
        // =================== TEST KODU SONU =====================
        // Debug.Log($"=== WINDOW DEBUG for {content.GetType().Name} ===");
        //foreach (var attr in windowElement.Attributes())
        //{
        //    Debug.Log($"  {attr.Name} = '{attr.Value}'");
        //}
        //Debug.Log("=== WINDOW DEBUG END ===");

        float posX = GetFloatAttribute(windowElement, "posX", 0);
        float posY = GetFloatAttribute(windowElement, "posY", 0);
        float width = GetFloatAttribute(windowElement, "width", 100);
        float height = GetFloatAttribute(windowElement, "height", 100);

        // Değerleri kontrol et
        Debug.Log($"Final values - posX: {posX}, posY: {posY}, width: {width}, height: {height}");

        posX = Mathf.Clamp(posX, -2000f, 2000f);
        posY = Mathf.Clamp(posY, -2000f, 2000f);
        width = Mathf.Clamp(width, 100f, 2000f);
        height = Mathf.Clamp(height, 100f, 2000f);

        Debug.Log($"Setting window properties: pos({posX:F1}, {posY:F1}), size({width:F1}, {height:F1})");

        timelineGrid.SetWindowProperties(content, posX, posY, width, height);

        float anchorMinX = Mathf.Clamp01(GetFloatAttribute(windowElement, "anchorMinX", 0.5f));
        float anchorMinY = Mathf.Clamp01(GetFloatAttribute(windowElement, "anchorMinY", 0.5f));
        float anchorMaxX = Mathf.Clamp01(GetFloatAttribute(windowElement, "anchorMaxX", 0.5f));
        float anchorMaxY = Mathf.Clamp01(GetFloatAttribute(windowElement, "anchorMaxY", 0.5f));
        float pivotX = Mathf.Clamp01(GetFloatAttribute(windowElement, "pivotX", 0.5f));
        float pivotY = Mathf.Clamp01(GetFloatAttribute(windowElement, "pivotY", 0.5f));

        Debug.Log($"Setting anchors: min({anchorMinX}, {anchorMinY}), max({anchorMaxX}, {anchorMaxY}), pivot({pivotX}, {pivotY})");

        timelineGrid.SetWindowAnchors(content,
            new Vector2(anchorMinX, anchorMinY),
            new Vector2(anchorMaxX, anchorMaxY),
            new Vector2(pivotX, pivotY));
    }

    private IEnumerator ApplyWindowDataWhenReady(Content content, XElement windowElement)
    {
        var windowManager = timelineGrid.GetWindowManager();

        while (!windowManager.WindowExistsFor(content) || windowManager.GetWindowRoot(content) == null)
        {
            yield return null; 
        }

        ApplyWindowData(content, windowElement);
    }

    // ==================== HELPER METHODS ====================

    private GameObject GetModelPrefab(string name)
    {
        return modelRegistry.FirstOrDefault(m => m.name == name)?.prefab;
    }

    private string GetModelName(GameObject prefab)
    {
        return modelRegistry.FirstOrDefault(m => m.prefab == prefab)?.name ?? prefab?.name ?? "Unknown";
    }

    private float GetAnimationDuration(GameObject modelPrefab, string animationName)
    {
        if (modelPrefab == null || string.IsNullOrEmpty(animationName)) return 10f;

        Animator animator = modelPrefab.GetComponent<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == animationName)
                {
                    return clip.length;
                }
            }
        }
        return 10f;
    }

    private float GetFloatAttribute(XElement element, string name, float defaultValue)
    {
        var attr = element.Attribute(name);
        if (attr == null) return defaultValue;

        string value = attr.Value.Trim();

        // Önce mevcut sistem locale'inde dene
        if (float.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out float result1))
        {
            Debug.Log($"Parsing {name}='{value}' = {result1:F3} (CurrentCulture: success)");
            return result1;
        }

        // Sonra InvariantCulture ile dene
        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float result2))
        {
            Debug.Log($"Parsing {name}='{value}' = {result2:F3} (InvariantCulture: success)");
            return result2;
        }

        // Son çare: virgülü noktaya çevir
        string convertedValue = value.Replace(',', '.');
        if (float.TryParse(convertedValue, NumberStyles.Float, CultureInfo.InvariantCulture, out float result3))
        {
            Debug.Log($"Parsing {name}='{value}' -> '{convertedValue}' = {result3:F3} (converted: success)");
            return result3;
        }

        Debug.LogWarning($"Could not parse {name}='{value}', using default {defaultValue}");
        return defaultValue;
    }

    private int GetIntAttribute(XElement element, string name, int defaultValue)
    {
        var attr = element.Attribute(name);
        if (attr == null) return defaultValue;

        return int.TryParse(attr.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : defaultValue;
    }

    private bool GetBoolAttribute(XElement element, string name, bool defaultValue)
    {
        var attr = element.Attribute(name);
        return attr != null && bool.TryParse(attr.Value, out bool result) ? result : defaultValue;
    }
}