using UnityEngine;

/// <summary>Short vibration pulses on Android (Handheld.Vibrate is too long for hits).</summary>
public static class Haptics
{
#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrator;
#endif

    public static void Pulse(long milliseconds)
    {
        if (!GameSettings.Vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (vibrator == null)
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            vibrator?.Call("vibrate", milliseconds);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Vibration failed: " + e.Message);
            vibrator = null;
        }
#endif
    }

#if UNITY_ANDROID || UNITY_IOS
    // Keeps Unity adding the VIBRATE permission to the Android manifest
    static void Unused() => Handheld.Vibrate();
#endif
}
