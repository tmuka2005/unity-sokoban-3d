using UnityEngine;
using UnityEngine.Audio;

public readonly record struct Preferences(
  float CameraYawDegreesPerScreenHeight,
  float CameraPitchDegreesPerScreenHeight,
  float CameraSensitivity,
  float MusicVolume,
  float SoundVolume
)
{
  private const float MinDecibels = -80f;

  public static Preferences Load(Preferences fallback) => fallback with
  {
    CameraSensitivity =
      PlayerPrefs.GetFloat(nameof(CameraSensitivity), fallback.CameraSensitivity),
    MusicVolume = PlayerPrefs.GetFloat(nameof(MusicVolume), fallback.MusicVolume),
    SoundVolume = PlayerPrefs.GetFloat(nameof(SoundVolume), fallback.SoundVolume),
  };

  public void Save()
  {
    PlayerPrefs.SetFloat(nameof(CameraSensitivity), CameraSensitivity);
    PlayerPrefs.SetFloat(nameof(MusicVolume), MusicVolume);
    PlayerPrefs.SetFloat(nameof(SoundVolume), SoundVolume);
    PlayerPrefs.Save();
  }

  /// <summary>
  /// The mixer must expose its volume parameters as "MusicVolume" and "SoundVolume".
  /// </summary>
  public void ApplyVolumes(AudioMixer mixer)
  {
    mixer.SetFloat(nameof(MusicVolume), ToDecibels(MusicVolume));
    mixer.SetFloat(nameof(SoundVolume), ToDecibels(SoundVolume));
  }

  private static float ToDecibels(float linear) =>
    Mathf.Max(MinDecibels, 20f * Mathf.Log10(linear));
}
