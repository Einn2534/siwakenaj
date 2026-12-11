using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed partial class GameplayFlowPlayModeTests
{
    [UnityTest]
    public IEnumerator RhythmCombo_EarlyStageSuccessBouncesAndPauseFreezesIt()
    {
        yield return PreparePowaMain();
        Component view = (Component)FindSceneComponent("RhythmComboHudView");
        TMP_Text number = (TMP_Text)GetField(view, "_number");
        CanvasGroup readout = (CanvasGroup)GetField(view, "_readoutGroup");
        Assert.That(readout.alpha, Is.Zero);
        Assert.That(((RectTransform)GetField(view, "_track")).gameObject.activeSelf, Is.False);
        Assert.That(view.GetComponentsInChildren<Graphic>(true).All(g => !g.raycastTarget), Is.True);
        Vector2 restingPosition = number.rectTransform.anchoredPosition;

        yield return HitComboCar();
        Assert.That(number.text, Is.EqualTo("1"), "Stages without FEVER must still show their combo.");
        Assert.That(readout.alpha, Is.EqualTo(1f));
        Assert.That(number.rectTransform.localScale.x, Is.GreaterThan(1f));
        Assert.That(number.rectTransform.anchoredPosition.y, Is.GreaterThan(restingPosition.y));
        object flow = FindSceneComponent("GameFlowController");
        Assert.That(Invoke(flow, "PauseGame"), Is.True);
        Vector3 pausedScale = number.rectTransform.localScale;
        Vector2 pausedPosition = number.rectTransform.anchoredPosition;
        yield return new WaitForSecondsRealtime(.25f);
        Assert.That(number.rectTransform.localScale, Is.EqualTo(pausedScale));
        Assert.That(number.rectTransform.anchoredPosition, Is.EqualTo(pausedPosition));
        Invoke(flow, "ResumeGame");
        yield return new WaitForSeconds(.25f);
        Assert.That(number.rectTransform.localScale, Is.EqualTo(Vector3.one));
        Assert.That(number.rectTransform.anchoredPosition, Is.EqualTo(restingPosition));
        CaptureTheme("Combo_EarlyStage");
        yield return null; // Do not count the synchronous capture stall as the next hit's animation frame.

        yield return HitComboCar();
        Assert.That(number.text, Is.EqualTo("2"));
        Assert.That(number.rectTransform.localScale.x, Is.GreaterThan(1f));
        yield return PreparePowaMain();
        view = (Component)FindSceneComponent("RhythmComboHudView");
        Assert.That(((CanvasGroup)GetField(view, "_readoutGroup")).alpha, Is.Zero, "Retry must not retain the previous combo.");
        Assert.That(FindSceneComponents("RhythmComboHudView").Count(), Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator RhythmCombo_FeverTurnsGoldBurstsStarsAndMissClearsFeedback()
    {
        InvokeStatic(RequiredType("SessionState"), "SelectStage", 14);
        yield return PreparePowaMain();
        Component view = (Component)FindSceneComponent("RhythmComboHudView");
        TMP_Text number = (TMP_Text)GetField(view, "_number");
        TMP_Text fever = (TMP_Text)GetField(view, "_feverLabel");
        Image fill = (Image)GetField(view, "_fill");
        Image[] stars = (Image[])GetField(view, "_stars");
        int[] starIds = stars.Select(star => star.GetInstanceID()).ToArray();
        for (int i = 0; i < 5; i++)
        {
            yield return HitComboCar();
            yield return new WaitForSeconds(.12f);
        }
        Assert.That(number.text, Is.EqualTo("5"));
        Assert.That(fill.rectTransform.anchorMax.x, Is.EqualTo(5f / 6f).Within(.001f));
        Assert.That(stars.All(star => !star.gameObject.activeSelf), Is.True);
        Color normalColor = number.colorGradient.bottomLeft;
        CaptureTheme("Combo_Normal");
        yield return null; // Rendering evidence can make the following frame unusually long.

        yield return HitComboCar();
        Assert.That(number.text, Is.EqualTo("6"));
        Assert.That(fever.text, Is.EqualTo("FEVER  x2"));
        Assert.That(number.colorGradient.bottomLeft, Is.Not.EqualTo(normalColor));
        Assert.That(number.colorGradient.bottomLeft.r, Is.GreaterThan(.95f));
        Assert.That(number.colorGradient.bottomLeft.b, Is.LessThan(.3f));
        Assert.That(fill.rectTransform.anchorMax.x, Is.EqualTo(1f));
        Assert.That(stars.Count(star => star.gameObject.activeSelf), Is.EqualTo(10));
        Assert.That(stars.All(star => star.sprite != null), Is.True);
        object flow = FindSceneComponent("GameFlowController");
        Invoke(flow, "PauseGame");
        Vector2 starPosition = stars[0].rectTransform.anchoredPosition;
        Color starColor = stars[0].color;
        yield return new WaitForSecondsRealtime(.15f);
        Assert.That(stars[0].rectTransform.anchoredPosition, Is.EqualTo(starPosition));
        Assert.That(stars[0].color, Is.EqualTo(starColor));
        CaptureTheme("Combo_FeverBurst");
        yield return null;
        Invoke(flow, "ResumeGame");
        yield return new WaitForSeconds(.2f);

        yield return HitComboCar();
        Assert.That(number.text, Is.EqualTo("7"));
        Assert.That(stars.Count(star => star.gameObject.activeSelf), Is.EqualTo(6));
        CollectionAssert.AreEqual(starIds, stars.Select(star => star.GetInstanceID()).ToArray());
        yield return new WaitForSeconds(.12f);
        PointerDown(FindSceneComponent("LaneInputController"), "SportsCar"); // No target: a real miss.
        yield return null;
        yield return null;
        Assert.That(stars.All(star => !star.gameObject.activeSelf), Is.True);
        Assert.That(fever.text, Is.EqualTo("FEVER  0/6"));
        Assert.That(fill.enabled, Is.False);
        yield return new WaitForSeconds(.25f);
        Assert.That(((CanvasGroup)GetField(view, "_readoutGroup")).alpha, Is.Zero);
        yield return HitComboCar();
        Assert.That(number.text, Is.EqualTo("1"));
        Assert.That(number.colorGradient.bottomLeft, Is.EqualTo(normalColor));
        Assert.That(stars.All(star => !star.gameObject.activeSelf), Is.True);
    }

    [UnityTest]
    public IEnumerator RhythmCombo_RepeatedRefreshDoesNotReplayAndFourDigitsFit()
    {
        InvokeStatic(RequiredType("SessionState"), "SelectStage", 14);
        yield return PreparePowaMain();
        object hud = FindSceneComponent("GimmickHudController");
        Component view = (Component)FindSceneComponent("RhythmComboHudView");
        TMP_Text number = (TMP_Text)GetField(view, "_number");
        object state = System.Activator.CreateInstance(RequiredType("ScoreState"), new object[] { 0, 3, 6 });
        object carType = System.Enum.Parse(RequiredType("CarType"), "CompactCar");
        for (int i = 0; i < 1000; i++) Invoke(state, "ApplySuccess", carType);
        Invoke(hud, "UpdateState", state);
        yield return new WaitForSeconds(.7f);
        Invoke(hud, "UpdateState", state);
        yield return null;
        number.ForceMeshUpdate();
        Assert.That(number.text, Is.EqualTo("1000"));
        TMP_Text comboLabel = (TMP_Text)GetField(view, "_label");
        comboLabel.ForceMeshUpdate();
        Assert.That(comboLabel.text, Is.EqualTo("COMBO  x2.0"));
        Assert.That(comboLabel.isTextOverflowing, Is.False);
        Assert.That(number.isTextOverflowing, Is.False);
        Assert.That(number.rectTransform.localScale, Is.EqualTo(Vector3.one));
        Assert.That(((Image[])GetField(view, "_stars")).All(star => !star.gameObject.activeSelf), Is.True);
        CaptureTheme("Combo_FourDigits");
        Invoke(state, "ReviveFromContinue");
        Invoke(hud, "UpdateState", state);
        yield return new WaitForSeconds(.25f);
        Assert.That(((CanvasGroup)GetField(view, "_readoutGroup")).alpha, Is.Zero);
        Assert.That(comboLabel.text, Is.EqualTo("COMBO"));
    }

    [UnityTest]
    public IEnumerator RhythmCombo_TenthSuccessAwardsBonusAndMissResetsMultiplier()
    {
        InvokeStatic(RequiredType("SessionState"), "SelectStage", 12);
        yield return PreparePowaMain();
        object score = FindSceneComponent("ScoreManager");
        Component view = (Component)FindSceneComponent("RhythmComboHudView");
        TMP_Text label = (TMP_Text)GetField(view, "_label");
        for (int i = 0; i < 9; i++)
        {
            yield return HitComboCar();
            yield return new WaitForSeconds(.1f); // Normal inputs have an 80ms cooldown.
        }
        Assert.That(GetProperty(score, "CurrentScore"), Is.EqualTo(90));
        Assert.That(label.text, Is.EqualTo("COMBO"));
        yield return HitComboCar();
        Assert.That(GetProperty(score, "CurrentScore"), Is.EqualTo(101));
        Assert.That(label.text, Is.EqualTo("COMBO  x1.1"));
        label.ForceMeshUpdate();
        Assert.That(label.isTextOverflowing, Is.False);
        CaptureTheme("Combo_ScoreBonus");
        yield return null;
        yield return new WaitForSeconds(.1f);
        PointerDown(FindSceneComponent("LaneInputController"), "SportsCar");
        yield return null;
        yield return null;
        Assert.That(GetProperty(score, "CurrentScore"), Is.EqualTo(96));
        Assert.That(label.text, Is.EqualTo("COMBO"));
        yield return new WaitForSeconds(.2f); // Respect the existing 0.18-second input guard after a miss.
        yield return HitComboCar();
        Assert.That(GetProperty(score, "CurrentScore"), Is.EqualTo(106));
        Assert.That(GetProperty(score, "ComboCount"), Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator CorrectSoundKeepsTheOriginalClipAndRaisesPitchEveryTenCombos()
    {
        yield return null;
        object sound = GetStaticProperty(RequiredType("SoundManager"), "Instance");
        var normalSource = (AudioSource)GetField(sound, "_seSource");
        var pitchedSources = (AudioSource[])GetField(sound, "_pitchedCorrectSources");
        AudioSource[] previousSources = pitchedSources.ToArray();
        bool wasEnabled = (bool)GetField(sound, "_isSeOn");
        float previousVolume = (float)GetField(sound, "_seVolume");
        try
        {
            Invoke(sound, "SetSeEnabled", true);
            Assert.That(GetField(sound, "_correctClip"), Is.SameAs(Resources.Load<AudioClip>("Audio/Correct")));
            Invoke(sound, "PlayCorrect", 9);
            Assert.That(pitchedSources, Is.EqualTo(previousSources));

            Invoke(sound, "PlayCorrect", 10);
            Assert.That(pitchedSources[0].pitch, Is.EqualTo(Mathf.Pow(2f, 0.5f / 12f)).Within(.001f));
            Invoke(sound, "PlayCorrect", 19);
            Assert.That(pitchedSources[1], Is.SameAs(previousSources[1]));
            Invoke(sound, "PlayCorrect", 20);
            Assert.That(pitchedSources[1].pitch, Is.EqualTo(Mathf.Pow(2f, 1f / 12f)).Within(.001f));

            Invoke(sound, "PlayCorrect", 239);
            Assert.That(pitchedSources[22].pitch, Is.EqualTo(Mathf.Pow(2f, 11.5f / 12f)).Within(.001f));
            Invoke(sound, "PlayCorrect", 240);
            AudioSource octaveSource = pitchedSources[23];
            Assert.That(octaveSource.pitch, Is.EqualTo(2f).Within(.001f));
            Invoke(sound, "PlayCorrect", 1000);
            Assert.That(pitchedSources[^1], Is.SameAs(octaveSource));

            Invoke(sound, "PlayCorrect", 1);
            Assert.That(normalSource.pitch, Is.EqualTo(1f));
            Invoke(sound, "SetSeVolume", .35f);
            Assert.That(pitchedSources[0].volume, Is.EqualTo(.35f).Within(.001f));
            Invoke(sound, "SetSeEnabled", false);
            Assert.That(pitchedSources[0].mute, Is.True);
        }
        finally
        {
            Invoke(sound, "SetSeVolume", previousVolume);
            Invoke(sound, "SetSeEnabled", wasEnabled);
        }
    }

    private static IEnumerator HitComboCar()
    {
        SpawnFixedCar(FindSceneComponent("CarSpawner"), "CompactCar");
        PointerDown(FindSceneComponent("LaneInputController"), "CompactCar");
        yield return null;
        yield return null;
        yield return new WaitForSeconds(.035f);
    }
}
