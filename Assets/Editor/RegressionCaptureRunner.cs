using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RegressionCaptureRunner
{
    private const string DefaultOutputDirectory = "RegressionArtifacts";
    private const float GeometryTolerancePixels = 4f;

    private static readonly DeviceProfile[] DeviceProfiles =
    {
        new("Android_1080x1920", 1080, 1920, new Rect(0f, 0f, 1080f, 1920f)),
        new("iPhone_1170x2532", 1170, 2532, new Rect(0f, 102f, 1170f, 2289f)),
        new("AndroidTall_1440x3200", 1440, 3200, new Rect(0f, 120f, 1440f, 2960f)),
        new("AndroidWaterfall_1080x2280", 1080, 2280, new Rect(55f, 0f, 970f, 2280f))
    };

    private static readonly List<LayoutCaptureResult> Results = new();
    private static bool _themeEvidenceStarted;

    // Called by PlayMode integration checks while the actual Main/Result/HowTo is live.
    public static void CaptureCurrentTheme(string stateName)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Theme evidence requires Play mode.");
        string output = Environment.GetEnvironmentVariable("SIWAKENJA_THEME_CAPTURE_OUTPUT");
        if (string.IsNullOrWhiteSpace(output)) output = "Deliverables/SortingThemes/Captures";
        Directory.CreateDirectory(output);
        string report = Path.Combine(output, "layout-validation.md");
        if (!_themeEvidenceStarted)
        {
            File.WriteAllText(report, "# Theme captures from real PlayMode flows\n\n", Encoding.UTF8);
            _themeEvidenceStarted = true;
        }
        Scene scene = SceneManager.GetActiveScene();
        CarController[] cars = UnityEngine.Object.FindObjectsByType<CarController>(FindObjectsSortMode.None).OrderBy(c => (int)c.CarType).ToArray();
        Vector3[] originalPositions = cars.Select(c => c.transform.position).ToArray();
        try
        {
            foreach (DeviceProfile profile in DeviceProfiles)
            {
                SafeAreaFitter.SetEditorSimulation(profile.ScreenSize, profile.SafeArea);
                List<string> failures = new();
                PowaScreenshotCapture.CaptureSceneForRegression(scene, Path.Combine(output, $"{stateName}_{profile.Name}.png"), profile.Width, profile.Height, camera =>
                {
                    RefreshSafeAreaFitters(scene);
                    ForceLayouts(scene);
                    foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    {
                        if (canvas.isRootCanvas && canvas.gameObject.scene == scene)
                        {
                            // A modal's scrim blocks the screen beneath it. Validate its visible
                            // controls using the same modal-root scope as the existing matrix.
                            Transform root = stateName.EndsWith("_SelectGuide")
                                ? canvas.transform.Find("SafeAreaRoot/HowToOverlay") : canvas.transform;
                            failures.AddRange(ValidateLayout(scene, root, profile));
                        }
                    }
                    CarSpawner spawner = UnityEngine.Object.FindFirstObjectByType<CarSpawner>();
                    if (stateName.EndsWith("_Main") && cars.Length > 1 && spawner != null && spawner.TryGetPlayZoneWorldRect(out Rect rect))
                        for (int i = 0; i < cars.Length; i++)
                            cars[i].transform.position = new Vector3(Mathf.Lerp(rect.xMin, rect.xMax, (i + 1f) / (cars.Length + 1f)), rect.center.y, originalPositions[i].z);
                    // The capture changes camera size synchronously, before the normal LateUpdate.
                    // Reproject the live tutorial cutouts onto the resized targets before rendering.
                    foreach (TutorialController tutorial in UnityEngine.Object.FindObjectsByType<TutorialController>(FindObjectsSortMode.None))
                        InvokePrivate(tutorial, "ClampGuidedCarToPlayZone");
                    foreach (TutorialFocusGuideView guide in UnityEngine.Object.FindObjectsByType<TutorialFocusGuideView>(FindObjectsSortMode.None))
                        InvokePrivate(guide, "LateUpdate");
                });
                File.AppendAllText(report, $"- {stateName} / {profile.Name}: {(failures.Count == 0 ? "PASS" : "FAIL")}\n" + string.Join("", failures.Distinct().Select(f => "  - " + f + "\n")), Encoding.UTF8);
                if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n", failures.Distinct()));
            }
        }
        finally
        {
            SafeAreaFitter.ClearEditorSimulation();
            for (int i = 0; i < cars.Length; i++) if (cars[i] != null) cars[i].transform.position = originalPositions[i];
            RefreshSafeAreaFitters(scene);
            ForceLayouts(scene);
        }
    }

    [MenuItem("Tools/Siwakenja/Regression/Capture Layout Matrix")]
    public static void RunFromMenu()
    {
        Run(GetCommandLineValue("-regressionOutput", DefaultOutputDirectory));
    }

    public static void RunFromBatchMode()
    {
        Run(GetCommandLineValue("-regressionOutput", DefaultOutputDirectory));
    }

    private static void Run(string outputDirectory)
    {
        string absoluteOutputDirectory = Path.GetFullPath(outputDirectory);
        Directory.CreateDirectory(absoluteOutputDirectory);
        Results.Clear();

        try
        {
            foreach (DeviceProfile profile in DeviceProfiles)
            {
                CaptureTitle(profile, absoluteOutputDirectory, false);
                CaptureTitle(profile, absoluteOutputDirectory, true);
                CaptureStageSelect(profile, absoluteOutputDirectory, 1);
                CaptureStageSelect(profile, absoluteOutputDirectory, 3);
                CaptureStageSelect(profile, absoluteOutputDirectory, 4);
                CaptureStageSelect(profile, absoluteOutputDirectory, 5);
                CaptureStageSelect(profile, absoluteOutputDirectory, 6);
                CaptureMain(profile, absoluteOutputDirectory);
                CaptureMainStageFiveHud(profile, absoluteOutputDirectory);
                CaptureMainDailyHud(profile, absoluteOutputDirectory);
                CaptureMainEndlessHud(profile, absoluteOutputDirectory);
                CapturePause(profile, absoluteOutputDirectory);
                CaptureHowTo(profile, absoluteOutputDirectory);
                CaptureResult(profile, absoluteOutputDirectory, isClear: true);
                CaptureResult(profile, absoluteOutputDirectory, isClear: false);
                CaptureDailyResult(profile, absoluteOutputDirectory);
                CaptureEndlessResult(profile, absoluteOutputDirectory);
            }
        }
        finally
        {
            SafeAreaFitter.ClearEditorSimulation();
        }

        string reportPath = Path.Combine(absoluteOutputDirectory, "layout-validation.md");
        File.WriteAllText(reportPath, BuildReport(), Encoding.UTF8);

        int failureCount = Results.Sum(result => result.Failures.Count);
        Debug.Log($"[RegressionCaptureRunner] Captured {Results.Count} states. Layout failures: {failureCount}. Report: {reportPath}");
        if (failureCount > 0)
        {
            throw new InvalidOperationException($"Regression layout validation found {failureCount} failure(s). See {reportPath}.");
        }
    }

    private static void CaptureTitle(DeviceProfile profile, string outputDirectory, bool extendedUnlocked)
    {
        CaptureState(
            profile,
            outputDirectory,
            extendedUnlocked ? "Title_ModesUnlocked" : "Title_ModesLocked",
            "Assets/Scenes/Title.unity",
            () => PrepareTitlePreview(extendedUnlocked),
            "Canvas");
    }

    private static void PrepareTitlePreview(bool extendedUnlocked)
    {
        const string key = "StageClear_5";
        bool existed = PlayerPrefs.HasKey(key);
        int previous = PlayerPrefs.GetInt(key, 0);
        try
        {
            PlayerPrefs.SetInt(key, extendedUnlocked ? 1 : 0);
            TitleController controller = UnityEngine.Object.FindFirstObjectByType<TitleController>(FindObjectsInactive.Include);
            InvokePrivate(controller, "BuildModeButtons");
        }
        finally
        {
            if (existed) PlayerPrefs.SetInt(key, previous); else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    private static void CaptureStageSelect(DeviceProfile profile, string outputDirectory, int chapter)
    {
        CaptureState(
            profile,
            outputDirectory,
            $"StageSelect_Chapter{chapter}",
            "Assets/Scenes/StageSelect.unity",
            () => PowaScreenshotCapture.PrepareStageSelectChapterForRegression(chapter),
            "Canvas");
    }

    private static void CaptureMain(DeviceProfile profile, string outputDirectory)
    {
        CaptureState(
            profile,
            outputDirectory,
            "Main",
            "Assets/Scenes/Main.unity",
            () =>
            {
                PowaScreenshotCapture.PrepareMainScoreLanePreview();
                MainSafeAreaLayout.EnsureInstalled(SceneManager.GetActiveScene());
            },
            "Canvas");
    }

    private static void CapturePause(DeviceProfile profile, string outputDirectory)
    {
        CaptureState(
            profile,
            outputDirectory,
            "Pause",
            "Assets/Scenes/Main.unity",
            PreparePausePreview,
            "PausePanel");
    }

    private static void CaptureMainStageFiveHud(DeviceProfile profile, string outputDirectory)
    {
        CaptureState(
            profile,
            outputDirectory,
            "Main_Stage15Hud",
            "Assets/Scenes/Main.unity",
            PrepareMainStageFiveHudPreview,
            "Canvas");
    }

    private static void CaptureMainDailyHud(DeviceProfile profile, string outputDirectory)
    {
        CaptureState(
            profile,
            outputDirectory,
            "Main_DailyHud",
            "Assets/Scenes/Main.unity",
            PrepareMainDailyHudPreview,
            "Canvas");
    }

    private static void CaptureMainEndlessHud(DeviceProfile profile, string outputDirectory)
    {
        CaptureState(
            profile,
            outputDirectory,
            "Main_EndlessHud",
            "Assets/Scenes/Main.unity",
            PrepareMainEndlessHudPreview,
            "Canvas");
    }

    private static void CaptureHowTo(DeviceProfile profile, string outputDirectory)
    {
        CaptureState(
            profile,
            outputDirectory,
            "HowTo",
            "Assets/Scenes/Title.unity",
            () =>
            {
                TitleController controller = UnityEngine.Object.FindFirstObjectByType<TitleController>(FindObjectsInactive.Include);
                controller?.OnHowToOpen();
            },
            "HowToOverlay");
    }

    private static void CaptureResult(DeviceProfile profile, string outputDirectory, bool isClear)
    {
        string stateName = isClear ? "Result_Clear" : "Result_GameOver";
        CaptureState(
            profile,
            outputDirectory,
            stateName,
            "Assets/Scenes/Result.unity",
            isClear
                ? PowaScreenshotCapture.PrepareClearResultPreview
                : PowaScreenshotCapture.PrepareGameOverResultPreview,
            "SafeAreaRoot");
    }

    private static void CaptureDailyResult(DeviceProfile profile, string outputDirectory)
    {
        CaptureState(
            profile,
            outputDirectory,
            "Result_Daily",
            "Assets/Scenes/Result.unity",
            PowaScreenshotCapture.PrepareDailyResultPreview,
            "SafeAreaRoot");
    }

    private static void CaptureEndlessResult(DeviceProfile profile, string outputDirectory)
    {
        CaptureState(
            profile,
            outputDirectory,
            "Result_Endless",
            "Assets/Scenes/Result.unity",
            PowaScreenshotCapture.PrepareEndlessResultPreview,
            "SafeAreaRoot");
    }

    private static void CaptureState(
        DeviceProfile profile,
        string outputDirectory,
        string stateName,
        string scenePath,
        Action prepare,
        string validationRootName)
    {
        SafeAreaFitter.SetEditorSimulation(profile.ScreenSize, profile.SafeArea);
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        prepare?.Invoke();
        if (scene.name == "Main")
            UnityEngine.Object.FindFirstObjectByType<LaneButtonVisualController>(FindObjectsInactive.Include)?.ApplyVisuals();
        RefreshSafeAreaFitters(scene);

        string screenshotPath = Path.Combine(outputDirectory, $"{stateName}_{profile.Name}.png");
        List<string> failures = new();

        PowaScreenshotCapture.CaptureSceneForRegression(
            scene,
            screenshotPath,
            profile.Width,
            profile.Height,
            camera =>
            {
                RefreshSafeAreaFitters(scene);
                ForceLayouts(scene);
                Transform validationRoot = FindTransform(scene, validationRootName);
                failures.AddRange(ValidateLayout(scene, validationRoot, profile));
            });

        Results.Add(new LayoutCaptureResult(stateName, profile, screenshotPath, failures));
    }

    private static void PreparePausePreview()
    {
        SessionState.SelectStage(5);
        MainPauseMenuController controller = UnityEngine.Object.FindFirstObjectByType<MainPauseMenuController>(FindObjectsInactive.Include);
        if (controller == null)
        {
            GameObject controllerObject = new("MainPauseMenuController_RegressionPreview");
            controller = controllerObject.AddComponent<MainPauseMenuController>();
        }

        if (FindTransform(SceneManager.GetActiveScene(), "PauseMenuCanvas") == null)
        {
            InvokePrivate(controller, "BuildInterface");
        }

        GameObject gameplayCanvas = GameObject.Find("Canvas");
        if (gameplayCanvas != null)
        {
            for (int i = 0; i < gameplayCanvas.transform.childCount; i += 1)
            {
                Transform child = gameplayCanvas.transform.GetChild(i);
                child.gameObject.SetActive(string.Equals(child.name, "Background", StringComparison.Ordinal));
            }
        }

        InvokePrivate(controller, "RefreshStageText");
        InvokePrivate(controller, "ShowPauseMenuPanel");
        Transform pauseButton = FindTransform(SceneManager.GetActiveScene(), "PauseButton");
        if (pauseButton != null)
        {
            pauseButton.gameObject.SetActive(false);
        }
    }

    private static void PrepareMainStageFiveHudPreview()
    {
        SessionState.SelectStage(15);
        // Initialize before adding icons: runtime ResetAll uses deferred destruction.
        UnityEngine.Object.FindFirstObjectByType<ScoreLaneUI>(FindObjectsInactive.Include)?.gameObject.SetActive(true);
        MainSafeAreaLayout.EnsureInstalled(SceneManager.GetActiveScene());

        StageProgressHudController progressHud = UnityEngine.Object.FindFirstObjectByType<StageProgressHudController>(FindObjectsInactive.Include);
        if (progressHud == null)
        {
            GameObject progressObject = new("StageProgressHudController_RegressionPreview");
            progressHud = progressObject.AddComponent<StageProgressHudController>();
        }

        if (FindTransform(SceneManager.GetActiveScene(), "StageProgressHudCanvas") == null)
        {
            InvokePrivate(progressHud, "Awake");
        }

        StageDatabase database = Resources.Load<StageDatabase>("StageDatabase");
        StageDefinition stageFifteen = database != null ? database.GetStageDefinition(15) : StageDefinition.CreateFallback(15);
        ScoreManager scoreManager = UnityEngine.Object.FindFirstObjectByType<ScoreManager>(FindObjectsInactive.Include);
        scoreManager?.Initialize(stageFifteen, GameMode.Stage);
        for (int i = 0; i < 38; i += 1)
        {
            scoreManager?.ApplySuccess((CarType)(i % 3));
        }

        progressHud.SetTutorialMode(false);
        InvokePrivate(progressHud, "Refresh");

        GimmickHudController gimmickHud = UnityEngine.Object.FindFirstObjectByType<GimmickHudController>(FindObjectsInactive.Include);
        if (gimmickHud == null)
        {
            GameObject gimmickObject = new("GimmickHudController_RegressionPreview");
            gimmickHud = gimmickObject.AddComponent<GimmickHudController>();
        }

        LaneInputController laneInput = UnityEngine.Object.FindFirstObjectByType<LaneInputController>(FindObjectsInactive.Include);
        gimmickHud.Initialize(stageFifteen, laneInput);

        Transform messageRoot = FindTransform(SceneManager.GetActiveScene(), "GimmickMessage");
        if (messageRoot != null)
        {
            TMP_Text messageText = messageRoot.GetComponentInChildren<TMP_Text>(true);
            if (messageText != null)
            {
                messageText.text = $"{stageFifteen.Theme.ExpressName}！  「!」は得点×2";
            }

            messageRoot.gameObject.SetActive(true);
        }

        Canvas.ForceUpdateCanvases();
    }

    private static void PrepareMainDailyHudPreview()
    {
        SessionState.SelectDaily(15);
        UnityEngine.Object.FindFirstObjectByType<ScoreLaneUI>(FindObjectsInactive.Include)?.gameObject.SetActive(true);
        MainSafeAreaLayout.EnsureInstalled(SceneManager.GetActiveScene());
        StageDefinition daily = DailyChallengeService.Create("20260824", 3, 15);
        ScoreManager scoreManager = UnityEngine.Object.FindFirstObjectByType<ScoreManager>(FindObjectsInactive.Include);
        scoreManager?.Initialize(daily, GameMode.Daily);
        for (int i = 0; i < 12; i += 1)
        {
            scoreManager?.ApplySuccess((CarType)(i % 3));
        }

        scoreManager?.TickObjective(24f, true);
        StageProgressHudController progressHud = UnityEngine.Object.FindFirstObjectByType<StageProgressHudController>(FindObjectsInactive.Include);
        if (progressHud == null)
        {
            progressHud = new GameObject("StageProgressHudController_RegressionPreview").AddComponent<StageProgressHudController>();
        }

        if (FindTransform(SceneManager.GetActiveScene(), "StageProgressHudCanvas") == null)
        {
            InvokePrivate(progressHud, "Awake");
        }

        progressHud.SetTutorialMode(false);
        InvokePrivate(progressHud, "Refresh");
        Canvas.ForceUpdateCanvases();
    }

    private static void PrepareMainEndlessHudPreview()
    {
        SessionState.SelectEndless(15);
        UnityEngine.Object.FindFirstObjectByType<ScoreLaneUI>(FindObjectsInactive.Include)?.gameObject.SetActive(true);
        MainSafeAreaLayout.EnsureInstalled(SceneManager.GetActiveScene());
        StageDatabase database = Resources.Load<StageDatabase>("StageDatabase");
        StageDefinition endless = database != null ? database.GetEndlessStageDefinition(15) : StageDefinition.CreateFallback(15);
        ScoreManager scoreManager = UnityEngine.Object.FindFirstObjectByType<ScoreManager>(FindObjectsInactive.Include);
        scoreManager?.Initialize(endless, GameMode.Endless);
        for (int i = 0; i < 12; i += 1)
        {
            scoreManager?.ApplySuccess((CarType)(i % 3));
        }

        StageProgressHudController progressHud = UnityEngine.Object.FindFirstObjectByType<StageProgressHudController>(FindObjectsInactive.Include);
        if (progressHud == null)
        {
            progressHud = new GameObject("StageProgressHudController_RegressionPreview").AddComponent<StageProgressHudController>();
        }

        if (FindTransform(SceneManager.GetActiveScene(), "StageProgressHudCanvas") == null)
        {
            InvokePrivate(progressHud, "Awake");
        }

        progressHud.SetTutorialMode(false);
        InvokePrivate(progressHud, "Refresh");
        Canvas.ForceUpdateCanvases();
    }

    private static IEnumerable<string> ValidateLayout(
        Scene scene,
        Transform validationRoot,
        DeviceProfile profile)
    {
        List<string> failures = new();
        if (validationRoot == null)
        {
            failures.Add("validation root was not found");
            return failures;
        }

        ValidateSafeAreaFitters(scene, profile, failures);
        ValidateButtons(validationRoot, profile, failures);
        ValidateText(validationRoot, failures);
        return failures;
    }

    private static void ValidateSafeAreaFitters(
        Scene scene,
        DeviceProfile profile,
        ICollection<string> failures)
    {
        SafeAreaFitter[] fitters = UnityEngine.Object.FindObjectsByType<SafeAreaFitter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (SafeAreaFitter fitter in fitters)
        {
            if (fitter == null || fitter.gameObject.scene != scene || !fitter.gameObject.activeInHierarchy)
            {
                continue;
            }

            Rect actual = ToScreenRect(fitter.transform as RectTransform, profile);
            if (!ApproximatelyContains(profile.SafeArea, actual, GeometryTolerancePixels))
            {
                failures.Add($"safe area root '{GetPath(fitter.transform)}' is outside {FormatRect(profile.SafeArea)}: {FormatRect(actual)}");
            }
        }
    }

    private static void ValidateButtons(
        Transform validationRoot,
        DeviceProfile profile,
        ICollection<string> failures)
    {
        Button[] buttons = validationRoot.GetComponentsInChildren<Button>(false)
            .Where(button => button != null && button.isActiveAndEnabled)
            .ToArray();
        Dictionary<Button, Rect> rects = new();

        foreach (Button button in buttons)
        {
            Rect rect = ToScreenRect(button.transform as RectTransform, profile);
            rects[button] = rect;
            if (!ApproximatelyContains(profile.SafeArea, rect, GeometryTolerancePixels))
            {
                failures.Add($"button '{GetPath(button.transform)}' is outside the safe area: {FormatRect(rect)}");
            }
        }

        for (int i = 0; i < buttons.Length; i += 1)
        {
            for (int j = i + 1; j < buttons.Length; j += 1)
            {
                Button first = buttons[i];
                Button second = buttons[j];
                if (first.transform.IsChildOf(second.transform) || second.transform.IsChildOf(first.transform))
                {
                    continue;
                }

                Rect intersection = Intersect(rects[first], rects[second]);
                if (intersection.width > GeometryTolerancePixels && intersection.height > GeometryTolerancePixels)
                {
                    failures.Add($"buttons overlap: '{GetPath(first.transform)}' and '{GetPath(second.transform)}' ({FormatRect(intersection)})");
                }
            }
        }
    }

    private static void ValidateText(Transform validationRoot, ICollection<string> failures)
    {
        TMP_Text[] texts = validationRoot.GetComponentsInChildren<TMP_Text>(false);
        foreach (TMP_Text text in texts)
        {
            if (text == null || !text.isActiveAndEnabled || string.IsNullOrWhiteSpace(text.text))
            {
                continue;
            }

            text.ForceMeshUpdate(ignoreActiveState: false, forceTextReparsing: true);
            if (text.textInfo.characterCount == 0)
            {
                failures.Add($"text produced no characters: '{GetPath(text.transform)}' value='{Compact(text.text)}'");
                continue;
            }

            bool clipsOverflow = text.overflowMode == TextOverflowModes.Truncate
                || text.overflowMode == TextOverflowModes.Ellipsis
                || text.overflowMode == TextOverflowModes.Masking;
            if (clipsOverflow && text.firstOverflowCharacterIndex >= 0)
            {
                failures.Add($"text is truncated at character {text.firstOverflowCharacterIndex}: '{GetPath(text.transform)}' value='{Compact(text.text)}'");
            }
        }
    }

    private static void RefreshSafeAreaFitters(Scene scene)
    {
        SafeAreaFitter[] fitters = UnityEngine.Object.FindObjectsByType<SafeAreaFitter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (SafeAreaFitter fitter in fitters)
        {
            if (fitter != null && fitter.gameObject.scene == scene)
            {
                fitter.Refresh();
            }
        }

        MainSafeAreaLayout mainLayout = MainSafeAreaLayout.EnsureInstalled(scene);
        mainLayout?.ApplyNow();
        mainLayout?.GetComponentInChildren<LaneButtonLayoutController>()?.ApplyResponsiveLayout();

        StageSelectController stageSelect = UnityEngine.Object.FindFirstObjectByType<StageSelectController>(FindObjectsInactive.Include);
        InvokePrivate(stageSelect, "AlignChapterTabs");
        ResultController result = UnityEngine.Object.FindFirstObjectByType<ResultController>(FindObjectsInactive.Include);
        result?.RefreshActionDockLayout();
        Canvas.ForceUpdateCanvases();
    }

    private static void ForceLayouts(Scene scene)
    {
        Canvas.ForceUpdateCanvases();
        Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            if (canvas != null && canvas.gameObject.scene == scene && canvas.transform is RectTransform rectTransform)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
            }
        }

        Canvas.ForceUpdateCanvases();
    }

    private static Rect ToScreenRect(RectTransform rectTransform, DeviceProfile profile)
    {
        if (rectTransform == null)
        {
            return Rect.zero;
        }

        Canvas canvas = rectTransform.GetComponentInParent<Canvas>();
        RectTransform canvasRect = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        if (canvasRect == null || Mathf.Approximately(canvasRect.rect.width, 0f) || Mathf.Approximately(canvasRect.rect.height, 0f))
        {
            return Rect.zero;
        }

        Vector3[] worldCorners = new Vector3[4];
        rectTransform.GetWorldCorners(worldCorners);
        Vector3 firstCorner = canvasRect.InverseTransformPoint(worldCorners[0]);
        float xMin = firstCorner.x;
        float yMin = firstCorner.y;
        float xMax = firstCorner.x;
        float yMax = firstCorner.y;
        for (int i = 1; i < worldCorners.Length; i += 1)
        {
            Vector3 localCorner = canvasRect.InverseTransformPoint(worldCorners[i]);
            xMin = Mathf.Min(xMin, localCorner.x);
            yMin = Mathf.Min(yMin, localCorner.y);
            xMax = Mathf.Max(xMax, localCorner.x);
            yMax = Mathf.Max(yMax, localCorner.y);
        }

        Rect canvasBounds = canvasRect.rect;
        return Rect.MinMaxRect(
            (xMin - canvasBounds.xMin) / canvasBounds.width * profile.Width,
            (yMin - canvasBounds.yMin) / canvasBounds.height * profile.Height,
            (xMax - canvasBounds.xMin) / canvasBounds.width * profile.Width,
            (yMax - canvasBounds.yMin) / canvasBounds.height * profile.Height);
    }

    private static bool ApproximatelyContains(Rect outer, Rect inner, float tolerance)
    {
        return inner.xMin >= outer.xMin - tolerance
            && inner.yMin >= outer.yMin - tolerance
            && inner.xMax <= outer.xMax + tolerance
            && inner.yMax <= outer.yMax + tolerance;
    }

    private static Rect Intersect(Rect first, Rect second)
    {
        float xMin = Mathf.Max(first.xMin, second.xMin);
        float yMin = Mathf.Max(first.yMin, second.yMin);
        float xMax = Mathf.Min(first.xMax, second.xMax);
        float yMax = Mathf.Min(first.yMax, second.yMax);
        return xMax > xMin && yMax > yMin
            ? Rect.MinMaxRect(xMin, yMin, xMax, yMax)
            : Rect.zero;
    }

    private static Transform FindTransform(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform candidate in transforms)
            {
                if (string.Equals(candidate.name, objectName, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private static void InvokePrivate(object target, string methodName)
    {
        MethodInfo method = target?.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        method?.Invoke(target, null);
    }

    private static string BuildReport()
    {
        StringBuilder report = new();
        report.AppendLine("# Siwakenja regression layout validation");
        report.AppendLine();
        report.AppendLine("Validated active buttons against the simulated safe area, checked active TMP text truncation, and checked active button pairs for overlap.");
        report.AppendLine();

        foreach (LayoutCaptureResult result in Results)
        {
            report.AppendLine($"## {result.StateName} / {result.Profile.Name}");
            report.AppendLine();
            report.AppendLine($"- viewport: {result.Profile.Width} x {result.Profile.Height}");
            report.AppendLine($"- safe area: {FormatRect(result.Profile.SafeArea)}");
            report.AppendLine($"- screenshot: `{result.ScreenshotPath}`");
            report.AppendLine($"- result: {(result.Failures.Count == 0 ? "PASS" : "FAIL")}");
            foreach (string failure in result.Failures)
            {
                report.AppendLine($"  - {failure}");
            }

            report.AppendLine();
        }

        int failureCount = Results.Sum(result => result.Failures.Count);
        report.AppendLine($"Final result: {(failureCount == 0 ? "PASS" : "FAIL")} ({Results.Count} captures, {failureCount} failures)");
        return report.ToString();
    }

    private static string GetPath(Transform transform)
    {
        if (transform == null)
        {
            return "<missing>";
        }

        Stack<string> names = new();
        Transform current = transform;
        while (current != null)
        {
            names.Push(current.name);
            current = current.parent;
        }

        return string.Join("/", names);
    }

    private static string FormatRect(Rect rect)
    {
        return $"({rect.xMin:0},{rect.yMin:0})-({rect.xMax:0},{rect.yMax:0})";
    }

    private static string Compact(string value)
    {
        string compact = value.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return compact.Length <= 60 ? compact : compact.Substring(0, 57) + "...";
    }

    private static string GetCommandLineValue(string key, string fallback)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i += 1)
        {
            if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }

        return fallback;
    }

    private readonly struct DeviceProfile
    {
        public DeviceProfile(string name, int width, int height, Rect safeArea)
        {
            Name = name;
            Width = width;
            Height = height;
            SafeArea = safeArea;
        }

        public string Name { get; }
        public int Width { get; }
        public int Height { get; }
        public Vector2Int ScreenSize => new(Width, Height);
        public Rect SafeArea { get; }
    }

    private sealed class LayoutCaptureResult
    {
        public LayoutCaptureResult(string stateName, DeviceProfile profile, string screenshotPath, List<string> failures)
        {
            StateName = stateName;
            Profile = profile;
            ScreenshotPath = screenshotPath;
            Failures = failures;
        }

        public string StateName { get; }
        public DeviceProfile Profile { get; }
        public string ScreenshotPath { get; }
        public List<string> Failures { get; }
    }
}
