using System.Collections.Generic;
using System.IO;
using System.Linq;
using Slafurry.Systems.Bootstrap;
using Slafurry.UI.Menu;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Generates the menu scenes and their SceneReference assets.
///
/// Menu: Slafurry > Rebuild Menu Scenes
/// CI  : -executeMethod MenuSceneBuilder.BuildAll
///
/// Safe to re-run: SceneReference assets are reused (only their scene name is
/// rewritten), the Boot scene is only renamed once, and Build Settings keeps
/// any other scene already registered.
/// </summary>
public static class MenuSceneBuilder
{
    private const string ScenesFolder = "Assets/_Game/04_Scenes";
    private const string SceneRefFolder = "Assets/_Game/01_Objects/Data/Scenes";

    private const string LegacyBootPath = ScenesFolder + "/Boot.unity";
    private const string BootPath = ScenesFolder + "/00_Boot.unity";
    private const string MainMenuPath = ScenesFolder + "/01_MainMenuScene.unity";

    private const string BootSceneName = "00_Boot";
    private const string MainMenuSceneName = "01_MainMenuScene";

    private const string AboutBody =
        "A Unity 6 URP starter for Slafurry Studios.\n\n" +
        "Systems: Loading, Scene, Audio, Save, Pause, Localization, Input, VFX.\n\n" +
        "Scene flow\n" +
        "00_Boot boots the systems, then loads 01_MainMenuScene.\n" +
        "Gameplay scenes use the XX_YYYYScene prefix.\n\n" +
        "Scene names are stored in SceneReference assets under\n" +
        "01_Objects/Data/Scenes, so renaming a scene never touches code.";

    [MenuItem("Slafurry/Rebuild Menu Scenes")]
    public static void BuildAll()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsureFolder(SceneRefFolder);

        GetOrCreateSceneReference("SceneRef_00_Boot", BootSceneName);
        GetOrCreateSceneReference("SceneRef_01_MainMenuScene", MainMenuSceneName);

        RenameBootScene();
        BuildMainMenuScene();

        // Load the reference only now: NewScene(Single) unloads unreferenced
        // assets, and assigning an unloaded (fake-null) object stores null.
        ConfigureBootScene(SceneRefPath("SceneRef_01_MainMenuScene"));
        RegisterBuildScenes();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[MenuSceneBuilder] Done. '{BootSceneName}' boots into '{MainMenuSceneName}'. " +
                  "Play still needs a gameplay SceneReference assigned on MainMenuUI.");
    }

    // ------------------------------------------------------------------ assets

    private static string SceneRefPath(string assetName) => $"{SceneRefFolder}/{assetName}.asset";

    private static SceneReference GetOrCreateSceneReference(string assetName, string sceneName)
    {
        string path = SceneRefPath(assetName);
        var reference = AssetDatabase.LoadAssetAtPath<SceneReference>(path);

        if (reference == null)
        {
            reference = ScriptableObject.CreateInstance<SceneReference>();
            AssetDatabase.CreateAsset(reference, path);
        }

        var serialized = new SerializedObject(reference);
        serialized.FindProperty("sceneName").stringValue = sceneName;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(reference);

        return reference;
    }

    private static void RenameBootScene()
    {
        bool hasLegacy = AssetDatabase.LoadAssetAtPath<SceneAsset>(LegacyBootPath) != null;
        bool hasRenamed = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootPath) != null;

        if (!hasLegacy || hasRenamed)
            return;

        string error = AssetDatabase.MoveAsset(LegacyBootPath, BootPath);

        if (!string.IsNullOrEmpty(error))
            Debug.LogError($"[MenuSceneBuilder] Could not rename '{LegacyBootPath}' to '{BootPath}': {error}");
    }

    /// <summary>Sole owner of the Boot scene: black camera + the scene it boots into.</summary>
    private static void ConfigureBootScene(string menuRefPath)
    {
        var scene = EditorSceneManager.OpenScene(BootPath, OpenSceneMode.Single);

        EnsureBlackCamera();
        AssignBootstrapTarget(scene, menuRefPath);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, BootPath);
    }

    private static void AssignBootstrapTarget(UnityEngine.SceneManagement.Scene scene, string menuRefPath)
    {
        var menuRef = AssetDatabase.LoadAssetAtPath<SceneReference>(menuRefPath);
        var bootstrap = Object.FindFirstObjectByType<BootstrapLoader>(FindObjectsInactive.Include);

        if (menuRef == null)
        {
            Debug.LogError($"[MenuSceneBuilder] SceneReference asset missing at {menuRefPath}.");
            return;
        }

        if (bootstrap == null)
        {
            Debug.LogError($"[MenuSceneBuilder] No BootstrapLoader found in {BootPath} - the boot scene will not reach the menu.");
            return;
        }

        var serialized = new SerializedObject(bootstrap);
        var targetProperty = serialized.FindProperty("targetScene");

        if (targetProperty == null)
        {
            Debug.LogError("[MenuSceneBuilder] BootstrapLoader has no 'targetScene' serialized field.");
            return;
        }

        targetProperty.objectReferenceValue = menuRef;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(bootstrap);

        Debug.Log($"[MenuSceneBuilder] BootstrapLoader at {scene.path} boots into '{menuRef.SceneName}'.");
    }

    /// <summary>
    /// Boot renders nothing on its own. Without a camera we still see the URP
    /// skybox through the Game view, so make sure there is a camera clearing
    /// to solid black.
    /// </summary>
    private static void EnsureBlackCamera()
    {
        var camera = Object.FindFirstObjectByType<Camera>(FindObjectsInactive.Include);

        if (camera == null)
        {
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";

            camera = cameraObject.GetComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0f, -10f);
        }

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;

        if (camera.GetComponent<AudioListener>() == null && Object.FindFirstObjectByType<AudioListener>() == null)
            camera.gameObject.AddComponent<AudioListener>();

        EditorUtility.SetDirty(camera);
    }

    private static void RegisterBuildScenes()
    {
        string[] wanted = { BootPath, MainMenuPath };

        var scenes = wanted
            .Select(path => new EditorBuildSettingsScene(path, true))
            .ToList();

        foreach (var existing in EditorBuildSettings.scenes)
        {
            if (wanted.Contains(existing.path) || existing.path == LegacyBootPath)
                continue;

            scenes.Add(existing);
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ------------------------------------------------------------------ scene

    private static void BuildMainMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildCamera();
        BuildEventSystem();
        var canvas = BuildCanvas();

        // ---------- Main menu ----------
        var mainPanel = CreatePanel("MainMenu", canvas.transform);
        Stretch(mainPanel.GetComponent<RectTransform>());

        var title = CreateText("Title", mainPanel.transform, "SOURDOUGH STARTER", 84, TextAnchor.MiddleCenter);
        Place(title.rectTransform, new Vector2(0f, 220f), new Vector2(1200f, 120f));

        var column = CreateUI("Buttons", mainPanel.transform);
        Place(column.GetComponent<RectTransform>(), new Vector2(0f, -60f), new Vector2(420f, 360f));
        var columnLayout = column.AddComponent<VerticalLayoutGroup>();
        columnLayout.childAlignment = TextAnchor.MiddleCenter;
        columnLayout.spacing = 18f;
        columnLayout.childControlWidth = true;
        columnLayout.childControlHeight = false;
        columnLayout.childForceExpandWidth = true;
        columnLayout.childForceExpandHeight = false;

        var playButton = CreateButton(column.transform, "Play");
        var aboutButton = CreateButton(column.transform, "About");
        var settingsButton = CreateButton(column.transform, "Settings");
        var exitButton = CreateButton(column.transform, "Exit");

        // ---------- About ----------
        var aboutPanel = CreatePanel("Panel_About", canvas.transform);
        Stretch(aboutPanel.GetComponent<RectTransform>());

        var aboutTitle = CreateText("Title", aboutPanel.transform, "About", 64, TextAnchor.MiddleCenter);
        Place(aboutTitle.rectTransform, new Vector2(0f, 340f), new Vector2(1200f, 90f));

        var aboutBody = CreateText("Body", aboutPanel.transform, AboutBody, 26, TextAnchor.UpperLeft);
        Place(aboutBody.rectTransform, new Vector2(0f, 20f), new Vector2(1000f, 520f));

        var aboutVersion = CreateText("Version", aboutPanel.transform, "v0.0.0", 22, TextAnchor.MiddleCenter);
        Place(aboutVersion.rectTransform, new Vector2(0f, -300f), new Vector2(1000f, 40f));

        var aboutBack = CreateButton(aboutPanel.transform, "Back");
        Place(aboutBack.GetComponent<RectTransform>(), new Vector2(0f, -420f), new Vector2(320f, 68f));

        var aboutScreen = aboutPanel.AddComponent<MenuScreen>();
        var aboutUI = aboutPanel.AddComponent<AboutUI>();
        SetReference(aboutUI, "versionLabel", aboutVersion);

        // ---------- Settings ----------
        var settingsPanel = CreatePanel("Panel_Settings", canvas.transform);
        Stretch(settingsPanel.GetComponent<RectTransform>());

        var settingsTitle = CreateText("Title", settingsPanel.transform, "Settings", 64, TextAnchor.MiddleCenter);
        Place(settingsTitle.rectTransform, new Vector2(0f, 340f), new Vector2(1200f, 90f));

        var settingsColumn = CreateUI("Content", settingsPanel.transform);
        Place(settingsColumn.GetComponent<RectTransform>(), new Vector2(0f, 30f), new Vector2(620f, 420f));
        var settingsLayout = settingsColumn.AddComponent<VerticalLayoutGroup>();
        settingsLayout.spacing = 14f;
        settingsLayout.childControlWidth = true;
        settingsLayout.childControlHeight = false;
        settingsLayout.childForceExpandWidth = true;
        settingsLayout.childForceExpandHeight = false;

        var masterSlider = CreateSliderRow(settingsColumn.transform, "Master Volume");
        var musicSlider = CreateSliderRow(settingsColumn.transform, "Music Volume");
        var sfxSlider = CreateSliderRow(settingsColumn.transform, "SFX Volume");

        var settingsHint = CreateText("Hint", settingsPanel.transform,
            "Volumes are applied and saved immediately.", 20, TextAnchor.MiddleCenter);
        Place(settingsHint.rectTransform, new Vector2(0f, -230f), new Vector2(1000f, 40f));

        var settingsBack = CreateButton(settingsPanel.transform, "Back");
        Place(settingsBack.GetComponent<RectTransform>(), new Vector2(0f, -420f), new Vector2(320f, 68f));

        var settingsScreen = settingsPanel.AddComponent<MenuScreen>();
        var settingsUI = settingsPanel.AddComponent<SettingsUI>();
        SetReference(settingsUI, "masterSlider", masterSlider);
        SetReference(settingsUI, "musicSlider", musicSlider);
        SetReference(settingsUI, "sfxSlider", sfxSlider);

        // ---------- Exit popup ----------
        var popup = CreatePanel("Popup_Exit", canvas.transform);
        Stretch(popup.GetComponent<RectTransform>());

        var popupTitle = CreateText("Title", popup.transform, "Quit the game?", 44, TextAnchor.MiddleCenter);
        Place(popupTitle.rectTransform, new Vector2(0f, 110f), new Vector2(700f, 70f));

        var popupBody = CreateText("Body", popup.transform, "Anything not saved will be lost.", 24, TextAnchor.MiddleCenter);
        Place(popupBody.rectTransform, new Vector2(0f, 40f), new Vector2(700f, 50f));

        var popupButtons = CreateUI("Buttons", popup.transform);
        Place(popupButtons.GetComponent<RectTransform>(), new Vector2(0f, -90f), new Vector2(560f, 68f));
        var popupLayout = popupButtons.AddComponent<HorizontalLayoutGroup>();
        popupLayout.childAlignment = TextAnchor.MiddleCenter;
        popupLayout.spacing = 24f;
        popupLayout.childControlWidth = false;
        popupLayout.childControlHeight = false;
        popupLayout.childForceExpandWidth = false;
        popupLayout.childForceExpandHeight = false;

        var yesButton = CreateButton(popupButtons.transform, "Yes, quit", 240f);
        var noButton = CreateButton(popupButtons.transform, "Cancel", 240f);

        var popupScreen = popup.AddComponent<MenuScreen>();
        var popupUI = popup.AddComponent<ExitPopupUI>();
        SetReference(popupUI, "screen", popupScreen);

        // ---------- Controller ----------
        var controller = mainPanel.AddComponent<MainMenuUI>();
        SetReference(controller, "aboutScreen", aboutScreen);
        SetReference(controller, "settingsScreen", settingsScreen);
        SetReference(controller, "exitPopup", popupScreen);

        Bind(playButton, controller.Play);
        Bind(aboutButton, controller.OpenAbout);
        Bind(settingsButton, controller.OpenSettings);
        Bind(exitButton, controller.OpenExit);
        Bind(aboutBack, controller.CloseAbout);
        Bind(settingsBack, controller.CloseSettings);
        Bind(yesButton, popupUI.Confirm);
        Bind(noButton, popupUI.Cancel);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MainMenuPath);
    }

    private static void BuildCamera()
    {
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";

        var camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.orthographic = true;
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
    }

    private static void BuildEventSystem()
    {
        // activeInputHandler is "Input System Package (New)", so the legacy
        // StandaloneInputModule would throw at runtime. The Input System module
        // assigns its default UI actions on its own OnEnable.
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private static Canvas BuildCanvas()
    {
        var canvasObject = new GameObject("Canvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return canvas;
    }

    // ------------------------------------------------------------------ widgets

    private static GameObject CreateUI(string name, Transform parent)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    /// <summary>Panel with a plain default (white) Image - no custom colours.</summary>
    private static GameObject CreatePanel(string name, Transform parent)
    {
        var gameObject = CreateUI(name, parent);
        gameObject.AddComponent<Image>();
        return gameObject;
    }

    private static Text CreateText(string name, Transform parent, string content, int size, TextAnchor anchor)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        gameObject.transform.SetParent(parent, false);

        var text = gameObject.GetComponent<Text>();
        text.font = UiFont;
        text.text = content;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = Color.black;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        return text;
    }

    private static Font _uiFont;

    private static Font UiFont
    {
        get
        {
            if (_uiFont == null)
                _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            return _uiFont;
        }
    }

    private static Button CreateButton(Transform parent, string label, float width = 340f)
    {
        var gameObject = new GameObject($"Button_{label}",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));

        gameObject.transform.SetParent(parent, false);

        var rect = gameObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, 68f);

        var layout = gameObject.AddComponent<LayoutElement>();
        layout.minHeight = 68f;
        layout.preferredHeight = 68f;

        var text = CreateText("Label", gameObject.transform, label, 30, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);

        var button = gameObject.GetComponent<Button>();
        button.targetGraphic = gameObject.GetComponent<Image>();

        return button;
    }

    private static Slider CreateSliderRow(Transform parent, string label)
    {
        var row = CreateUI($"Row_{label}", parent);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 96f);

        var rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.minHeight = 96f;
        rowLayout.preferredHeight = 96f;

        var caption = CreateText("Label", row.transform, label, 24, TextAnchor.MiddleLeft);
        var captionRect = caption.rectTransform;
        captionRect.anchorMin = new Vector2(0f, 1f);
        captionRect.anchorMax = new Vector2(1f, 1f);
        captionRect.pivot = new Vector2(0.5f, 1f);
        captionRect.anchoredPosition = Vector2.zero;
        captionRect.sizeDelta = new Vector2(0f, 32f);

        var slider = CreateSlider(row.transform);
        var sliderRect = slider.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0f, 0f);
        sliderRect.anchorMax = new Vector2(1f, 0f);
        sliderRect.pivot = new Vector2(0.5f, 0f);
        sliderRect.anchoredPosition = new Vector2(0f, 8f);
        sliderRect.sizeDelta = new Vector2(0f, 32f);

        return slider;
    }

    private static Slider CreateSlider(Transform parent)
    {
        var gameObject = CreateUI("Slider", parent);
        gameObject.AddComponent<Image>();

        var fillArea = CreateUI("Fill Area", gameObject.transform);
        Stretch(fillArea.GetComponent<RectTransform>());
        fillArea.GetComponent<RectTransform>().offsetMin = new Vector2(6f, 6f);
        fillArea.GetComponent<RectTransform>().offsetMax = new Vector2(-6f, -6f);

        var fill = CreateUI("Fill", fillArea.transform);
        fill.AddComponent<Image>();
        var fillRect = fill.GetComponent<RectTransform>();
        Stretch(fillRect);

        var handleArea = CreateUI("Handle Slide Area", gameObject.transform);
        Stretch(handleArea.GetComponent<RectTransform>());

        var handle = CreateUI("Handle", handleArea.transform);
        var handleImage = handle.AddComponent<Image>();
        var handleRect = handle.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(24f, 24f);

        var slider = gameObject.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        return slider;
    }

    // ------------------------------------------------------------------ wiring

    private static void Bind(Button button, UnityAction action)
    {
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    private static void SetReference(Object target, string fieldName, Object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(fieldName);

        if (property == null)
        {
            Debug.LogError($"[MenuSceneBuilder] {target.name} has no field '{fieldName}'.");
            return;
        }

        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ layout

    private static void Stretch(RectTransform rect, float padding = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string leaf = Path.GetFileName(path);

        if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf))
            return;

        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }
}
