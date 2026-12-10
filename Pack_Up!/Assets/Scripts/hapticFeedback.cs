using UnityEngine;
using TMPro;

public class hapticFeedback : MonoBehaviour
{
    [Header("Settings UI")]
    [SerializeField] private TMP_Text hapticsButtonText;
    [SerializeField] private TMP_Text pauseHapticsButtonText;

    private const string preferenceKey =
    "PackUp.HapticsEnabled";

    private bool hapticsEnabled;
    private bool unavailableThisSession;

    public bool HapticsEnabled
    {
        get { return hapticsEnabled; }
    }

    private void Awake()
    {
        hapticsEnabled =
        PlayerPrefs.GetInt(preferenceKey, 1) == 1;

        refreshSettingsText();
    }

    public void toggleHaptics()
    {
        hapticsEnabled = !hapticsEnabled;

        PlayerPrefs.SetInt(
            preferenceKey,
            hapticsEnabled ? 1 : 0);

        PlayerPrefs.Save();

        refreshSettingsText();

        Debug.Log(
            "Haptic feedback enabled: " +
            hapticsEnabled);
    }

    private void refreshSettingsText()
    {
        string settingText = hapticsEnabled
        ? "VIBRATION: ON"
        : "VIBRATION: OFF";

        if (hapticsButtonText != null)
        {
            hapticsButtonText.text = settingText;
        }

        if (pauseHapticsButtonText != null)
        {
            pauseHapticsButtonText.text = settingText;
        }
    }

    public void playPerfectParcel()
    {
        if (!hapticsEnabled ||
            unavailableThisSession)
        {
            return;
        }

        #if UNITY_ANDROID && !UNITY_EDITOR

        try
        {
            using (AndroidJavaClass unityPlayer =
            new AndroidJavaClass(
                "com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject activity =
                unityPlayer.GetStatic<AndroidJavaObject>(
                    "currentActivity"))
                {
                    using (AndroidJavaObject vibrator =
                    activity.Call<AndroidJavaObject>(
                        "getSystemService", "vibrator"))
                    {
                        if (vibrator == null ||
                            !vibrator.Call<bool>("hasVibrator"))
                        {
                            unavailableThisSession = true;
                            return;
                        }
                    }
                }
            }

            Handheld.Vibrate();
        }
        catch (System.Exception exception)
        {
            unavailableThisSession = true;

            Debug.LogWarning(
                "Vibration unavailable: " +
                exception.Message);
        }

        #elif UNITY_IOS && !UNITY_EDITOR

        try
        {
            Handheld.Vibrate();
        }
        catch (System.Exception exception)
        {
            unavailableThisSession = true;

            Debug.LogWarning(
                "Vibration unavailable: " +
                exception.Message);
        }

        #else

        Debug.Log(
            "Perfect parcel haptic event - Editor.");

        #endif
    }
}
