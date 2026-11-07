using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Only an explicit, recent server opt-in permits advertising in the Android player.</summary>
public sealed class RemoteAdPolicy : MonoBehaviour
{
    private const string Url = "https://einn2534.github.io/siwakenja-privacy/ads-enabled.txt";
    private const int RefreshSeconds = 300;
    public static bool Enabled { get; private set; } =
#if UNITY_EDITOR
        true;
#else
        false;
#endif
    public static bool AdsSuppressed => !Enabled || AdRemovalEntitlement.IsOwned;
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetPolicy()
    {
        // Editor tests exercise both paths without depending on a live service.
        Enabled = Application.isEditor;
        Changed = null;
    }

    internal static void ApplyResponse(string response)
    {
        bool enabled = string.Equals(response?.Trim(), "on", StringComparison.Ordinal);
        if (Enabled == enabled) return;
        Enabled = enabled;
        Changed?.Invoke();
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private double _nextRefresh;
    private bool _fetching;

    private void OnApplicationPause(bool paused)
    {
        if (paused) return;
        if (Time.realtimeSinceStartupAsDouble >= _nextRefresh) ApplyResponse(null);
        _nextRefresh = 0;
    }

    private void Update()
    {
        if (!_fetching && Time.realtimeSinceStartupAsDouble >= _nextRefresh)
            StartCoroutine(Fetch());
    }

    private IEnumerator Fetch()
    {
        _fetching = true;
        _nextRefresh = Time.realtimeSinceStartupAsDouble + RefreshSeconds;
        // Share a CDN cache key across devices and bound its lifetime.
        long window = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / RefreshSeconds;
        using var request = UnityWebRequest.Get(Url + "?v=" + window);
        request.timeout = 6;
        yield return request.SendWebRequest();
        ApplyResponse(request.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : null);
        _fetching = false;
    }
#endif
}
