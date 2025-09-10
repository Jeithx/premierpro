using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using TMPro;

public class MediaBrowser : MonoBehaviour
{
    [Header("Ana Referanslar")]
    public TimelineGrid timelineGrid;
    public GameObject browserPanel;

    [Header("Panel Elemanları")]
    public GameObject categoryButtonsContainer; 
    public GameObject contentScrollView;        
    public GameObject backButton;               

    [Header("Liste Elemanları")]
    public RectTransform contentParent;
    public GameObject mediaItemPrefab;

    [Header("Klasör Yolları")]
    private string videosPath = "Assets/ProjectMedia/Videos";
    private string imagesPath = "Assets/ProjectMedia/Images";
    private string audiosPath = "Assets/ProjectMedia/Audios";

    [Header("İkonlar")]
    public Sprite videoIcon;
    public Sprite imageIcon;
    public Sprite audioIcon;

    public void ToggleBrowser()
    {
        browserPanel.SetActive(!browserPanel.activeSelf);
        if (browserPanel.activeSelf)
        {
            ShowCategoryView();
        }
    }

    public void ShowVideos()
    {
        ShowContentView();
        PopulateBrowser(videosPath, typeof(UnityEngine.Video.VideoClip));
    }

    public void ShowImages()
    {
        ShowContentView();
        PopulateBrowser(imagesPath, typeof(Texture2D));
    }

    public void ShowAudios()
    {
        ShowContentView();
        PopulateBrowser(audiosPath, typeof(AudioClip));
    }


    public void ShowCategoryView()
    {
        categoryButtonsContainer.SetActive(true);
        contentScrollView.SetActive(false);
        backButton.SetActive(false); 
    }

    private void ShowContentView()
    {
        categoryButtonsContainer.SetActive(false);
        contentScrollView.SetActive(true);
        backButton.SetActive(true);
    }

    private void PopulateBrowser(string folderPath, System.Type assetType)
    {
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        string[] guids = AssetDatabase.FindAssets($"t:{assetType.Name}", new[] { folderPath });

        Sprite iconToUse = null;
        if (assetType == typeof(UnityEngine.Video.VideoClip)) iconToUse = videoIcon;
        else if (assetType == typeof(Texture2D)) iconToUse = imageIcon;
        else if (assetType == typeof(AudioClip)) iconToUse = audioIcon;

        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            GameObject itemGO = Instantiate(mediaItemPrefab, contentParent);

            MediaItemUI itemUI = itemGO.GetComponent<MediaItemUI>();
            if (itemUI != null)
            {
                itemUI.Initialize(assetPath, assetType, this, iconToUse);
            }
        }
    }

    public void OnMediaItemSelected(string path, System.Type assetType)
    {
        if (assetType == typeof(UnityEngine.Video.VideoClip))
        {
            timelineGrid.addVideoClip(path);
        }
        else if (assetType == typeof(Texture2D))
        {
            timelineGrid.addImage(path);
        }
        else if (assetType == typeof(AudioClip))
        {
            timelineGrid.addAudio(path);
        }

        browserPanel.SetActive(false);
    }
}