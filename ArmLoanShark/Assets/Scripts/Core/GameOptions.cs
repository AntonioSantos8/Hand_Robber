using UnityEngine;

/// <summary>
/// Opções do jogo (menu Options). Ficam no PlayerPrefs e são aplicadas assim que o jogo abre.
/// </summary>
public static class GameOptions
{
    private const string VolumeKey = "options.volume";
    private const string SensitivityKey = "options.sensitivity";
    private const string InvertYKey = "options.invertY";
    private const string FullscreenKey = "options.fullscreen";
    private const string QualityKey = "options.quality";
    private const string VSyncKey = "options.vsync";

    public static float MasterVolume { get; private set; } = 1f;
    /// <summary>Multiplica a sensibilidade do PlayerSettings.</summary>
    public static float MouseSensitivity { get; private set; } = 1f;
    public static bool InvertY { get; private set; }
    public static bool Fullscreen { get; private set; } = true;
    public static int Quality { get; private set; }
    public static bool VSync { get; private set; } = true;

    private static int _defaultQuality;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        _defaultQuality = QualitySettings.GetQualityLevel();
        Load();
        Apply();
    }

    public static void Load()
    {
        MasterVolume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        MouseSensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1f);
        InvertY = PlayerPrefs.GetInt(InvertYKey, 0) == 1;
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        Quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
        VSync = PlayerPrefs.GetInt(VSyncKey, QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
    }

    public static void SetVolume(float value) { MasterVolume = Mathf.Clamp01(value); Commit(); }
    public static void SetSensitivity(float value) { MouseSensitivity = Mathf.Clamp(value, 0.25f, 3f); Commit(); }
    public static void SetInvertY(bool value) { InvertY = value; Commit(); }
    public static void SetFullscreen(bool value) { Fullscreen = value; Commit(); }
    public static void SetQuality(int value) { Quality = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1); Commit(); }
    public static void SetVSync(bool value) { VSync = value; Commit(); }

    public static void ResetToDefaults()
    {
        MasterVolume = 1f;
        MouseSensitivity = 1f;
        InvertY = false;
        Fullscreen = true;
        Quality = _defaultQuality;
        VSync = true;
        Commit();
    }

    private static void Commit()
    {
        Apply();
        PlayerPrefs.SetFloat(VolumeKey, MasterVolume);
        PlayerPrefs.SetFloat(SensitivityKey, MouseSensitivity);
        PlayerPrefs.SetInt(InvertYKey, InvertY ? 1 : 0);
        PlayerPrefs.SetInt(FullscreenKey, Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt(QualityKey, Quality);
        PlayerPrefs.SetInt(VSyncKey, VSync ? 1 : 0);
        PlayerPrefs.Save();
    }

    private static void Apply()
    {
        AudioListener.volume = MasterVolume;
        if (QualitySettings.GetQualityLevel() != Quality) QualitySettings.SetQualityLevel(Quality, true);
        // Depois da qualidade: trocar de nível reseta o VSync pro valor daquele nível.
        QualitySettings.vSyncCount = VSync ? 1 : 0;

        var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        if (Screen.fullScreenMode != mode) Screen.fullScreenMode = mode;
    }
}
