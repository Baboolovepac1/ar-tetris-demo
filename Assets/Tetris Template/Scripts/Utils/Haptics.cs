using UnityEngine;

// Short vibrations for game events. Can be turned off in Settings; the choice is saved.
public static class Haptics
{
    private const string PrefKey = "ARTetris.Haptics";

    // Never true; referencing Handheld.Vibrate makes Unity add the VIBRATE permission.
    private static readonly bool UseLegacyVibrate = false;

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static void Light() => Vibrate(15, 60);
    public static void Medium() => Vibrate(35, 150);
    public static void Heavy() => Vibrate(70, 255);

    private static void Vibrate(long milliseconds, int amplitude)
    {
        if (!Enabled)
            return;

        if (UseLegacyVibrate)
            Handheld.Vibrate();

#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidVibrate(milliseconds, amplitude);
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject vibrator;
    private static int sdk;
    private static bool unavailable;

    private static void AndroidVibrate(long milliseconds, int amplitude)
    {
        if (unavailable)
            return;

        try
        {
            if (vibrator == null)
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    sdk = version.GetStatic<int>("SDK_INT");
            }

            if (sdk >= 26)
            {
                using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
                using (AndroidJavaObject effect = effects.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                    vibrator.Call("vibrate", effect);
            }
            else
            {
                vibrator.Call("vibrate", milliseconds);
            }
        }
        catch (System.Exception e)
        {
            unavailable = true; // no vibrator or no permission: stay quiet from now on
            Debug.LogWarning("[Haptics] " + e.Message);
        }
    }
#endif
}
