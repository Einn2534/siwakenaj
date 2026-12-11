using System;
using UnityEngine;

public static class InterstitialGate
{
    public const double MinimumSeconds = 180d;
    // Cleared and failed campaign runs both count toward the next advertisement.
    public const int MinimumFinishedRuns = 2;
    private const string LastShownUtcTicksKey = "Interstitial_LastShownUtcTicks";
    private const string CompletedSinceLastKey = "Interstitial_CompletedSinceLast";

    // Set for the result that follows each finished run; not saved between launches.
    private static bool _skipCurrentResult;

    // A failed run in which the player just watched the revival advertisement still counts,
    // but its own result does not show another advertisement.
    public static void RecordFinishedRun(bool skipThisResult)
    {
        _skipCurrentResult = skipThisResult;
        if (!RemoteAdPolicy.Enabled) return;
        // Give the first advertisement the same cooldown as later ones.
        if (!TryReadCooldownStart(out _))
        {
            PlayerPrefs.SetString(LastShownUtcTicksKey, DateTime.UtcNow.Ticks.ToString());
        }
        PlayerPrefs.SetInt(CompletedSinceLastKey, Mathf.Max(0, PlayerPrefs.GetInt(CompletedSinceLastKey, 0)) + 1);
        PlayerPrefs.Save();
    }

    public static bool CanShow(GameMode mode, DateTime utcNow)
    {
        if (_skipCurrentResult || RemoteAdPolicy.AdsSuppressed || mode != GameMode.Stage)
        {
            return false;
        }

        int completed = Mathf.Max(0, PlayerPrefs.GetInt(CompletedSinceLastKey, 0));
        if (completed < MinimumFinishedRuns || !TryReadCooldownStart(out DateTime cooldownStart))
        {
            return false;
        }

        return (utcNow.ToUniversalTime() - cooldownStart).TotalSeconds >= MinimumSeconds;
    }

    private static bool TryReadCooldownStart(out DateTime cooldownStart)
    {
        cooldownStart = default;
        if (!long.TryParse(PlayerPrefs.GetString(LastShownUtcTicksKey, "0"), out long ticks)
            || ticks <= 0L || ticks > DateTime.MaxValue.Ticks) return false;
        cooldownStart = new DateTime(ticks, DateTimeKind.Utc);
        return true;
    }

    public static void RecordShown(DateTime utcNow)
    {
        PlayerPrefs.SetString(LastShownUtcTicksKey, utcNow.ToUniversalTime().Ticks.ToString());
        PlayerPrefs.SetInt(CompletedSinceLastKey, 0);
        PlayerPrefs.Save();
    }
}
