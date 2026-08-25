using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor-only helper that sets up a demo scene for the circular card layout:
/// a Canvas with LayoutRoot, a reusable Card prefab, and a CardCircleManager.
/// Run via menu: Tools > Setup Card Layout Demo
/// </summary>
public static class CardLayoutSceneSetup
{
    private const string PrefabDirectory = "Assets/Prefabs";
    private const string CardPrefabPath = "Assets/Prefabs/Card.prefab";

    [MenuItem("Tools/Setup Card Layout Demo")]
    public static void SetupCardLayoutDemo()
    {
        // 1. Canvas (Screen Space - Overlay) with a CanvasScaler, reuse existing if present.
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
        }

        // 2. Empty child RectTransform "LayoutRoot" at the canvas center.
        Transform existingRoot = canvas.transform.Find("LayoutRoot");
        RectTransform layoutRoot;
        if (existingRoot == null)
        {
            GameObject layoutObj = new GameObject("LayoutRoot", typeof(RectTransform));
            layoutObj.transform.SetParent(canvas.transform, false);
            layoutRoot = layoutObj.GetComponent<RectTransform>();
            layoutRoot.anchorMin = Vector2.zero;
            layoutRoot.anchorMax = Vector2.one;
            layoutRoot.pivot = new Vector2(0.5f, 0.5f);
            layoutRoot.anchoredPosition = Vector2.zero;
        }
        else
        {
            layoutRoot = existingRoot.GetComponent<RectTransform>();
        }

        // 3. Build + save the Card prefab.
        GameObject cardPrefab = BuildAndSaveCardPrefab();

        // 4. CardCircleManager with assigned prefab + layout root.
        CircularCardLayout manager = Object.FindAnyObjectByType<CircularCardLayout>();
        if (manager == null)
        {
            GameObject managerObj = new GameObject("CardCircleManager");
            manager = managerObj.AddComponent<CircularCardLayout>();
        }

        SerializedObject managerSO = new SerializedObject(manager);
        managerSO.FindProperty("cardPrefab").objectReferenceValue = cardPrefab;
        managerSO.FindProperty("layoutRoot").objectReferenceValue = layoutRoot;
        managerSO.ApplyModifiedPropertiesWithoutUndo();

        // Mark the scene dirty so these objects persist when the scene is saved.
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("[CardLayoutSceneSetup] Card layout demo setup complete: Canvas, LayoutRoot, Card.prefab and CardCircleManager are ready.");
    }

    /// <summary>Builds the Card prefab hierarchy in memory and saves it with PrefabUtility.</summary>
    private static GameObject BuildAndSaveCardPrefab()
    {
        // Root: 140x190 with CardView.
        GameObject cardObject = new GameObject("Card", typeof(RectTransform));
        RectTransform cardRT = cardObject.GetComponent<RectTransform>();
        cardRT.sizeDelta = new Vector2(140f, 190f);
        CardView cardView = cardObject.AddComponent<CardView>();

        // Child "CardImage": Image filling the root, using the built-in default UI sprite.
        GameObject imageObj = new GameObject("CardImage", typeof(RectTransform));
        imageObj.transform.SetParent(cardObject.transform, false);
        RectTransform imageRT = imageObj.GetComponent<RectTransform>();
        imageRT.anchorMin = Vector2.zero;
        imageRT.anchorMax = Vector2.one;
        imageRT.offsetMin = Vector2.zero;
        imageRT.offsetMax = Vector2.zero;
        Image image = imageObj.AddComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        // Child "IndexLabel": TMP text anchored above the image, centered.
        GameObject labelObj = new GameObject("IndexLabel", typeof(RectTransform));
        labelObj.transform.SetParent(cardObject.transform, false);
        RectTransform labelRT = labelObj.GetComponent<RectTransform>();
        labelRT.anchorMin = new Vector2(0.5f, 0.5f);
        labelRT.anchorMax = new Vector2(0.5f, 0.5f);
        labelRT.pivot = new Vector2(0.5f, 0.5f);
        labelRT.anchoredPosition = new Vector2(0f, 110f);
        TextMeshProUGUI label = labelObj.AddComponent<TextMeshProUGUI>();
        label.text = "# 0";
        label.fontSize = 28;
        label.alignment = TextAlignmentOptions.Center;
        if (TMP_Settings.defaultFontAsset != null)
        {
            label.font = TMP_Settings.defaultFontAsset;
        }

        // Wire CardView's fields to the children before saving so references stay intact.
        SerializedObject cardViewSO = new SerializedObject(cardView);
        cardViewSO.FindProperty("cardImage").objectReferenceValue = image;
        cardViewSO.FindProperty("indexLabel").objectReferenceValue = label;
        cardViewSO.ApplyModifiedPropertiesWithoutUndo();

        // Save the prefab (creating the folder if needed).
        if (!AssetDatabase.IsValidFolder(PrefabDirectory))
        {
            Directory.CreateDirectory(PrefabDirectory);
            AssetDatabase.Refresh();
        }

        GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(cardObject, CardPrefabPath);

        // Remove the temporary in-memory object from the scene.
        Object.DestroyImmediate(cardObject);

        return prefabAsset;
    }
}