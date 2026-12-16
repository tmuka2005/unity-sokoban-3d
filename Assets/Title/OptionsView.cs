using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class OptionsView : MonoBehaviour
{
  [SerializeField]
  private CanvasGroup group;

  [SerializeField]
  private Slider cameraSensitivitySlider;

  [SerializeField]
  private Slider musicVolumeSlider;

  [SerializeField]
  private Slider soundVolumeSlider;

  [SerializeField]
  private Button backButton;

  [SerializeField]
  private AudioMixer mixer;

  public void ApplyVolumes(Preferences pref) => pref.ApplyVolumes(mixer);

  public AsyncFunc<Preferences> ShowAsync(Preferences pref) => async ct =>
  {
    cameraSensitivitySlider.SetValueWithoutNotify(pref.CameraSensitivity);
    musicVolumeSlider.SetValueWithoutNotify(pref.MusicVolume);
    soundVolumeSlider.SetValueWithoutNotify(pref.SoundVolume);

    Preferences Current() => pref with
    {
      CameraSensitivity = cameraSensitivitySlider.value,
      MusicVolume = musicVolumeSlider.value,
      SoundVolume = soundVolumeSlider.value,
    };

    UnityAction<float> onVolumeChanged = _ => ApplyVolumes(Current());
    musicVolumeSlider.onValueChanged.AddListener(onVolumeChanged);
    soundVolumeSlider.onValueChanged.AddListener(onVolumeChanged);
    using (new Disposable(() =>
    {
      musicVolumeSlider.onValueChanged.RemoveListener(onVolumeChanged);
      soundVolumeSlider.onValueChanged.RemoveListener(onVolumeChanged);
    }))
    {
      group.SetVisible(true);
      await Clicked(backButton).Dispatch(ct);
      group.SetVisible(false);
    }

    var result = Current();
    result.Save();
    return result;
  };
}
