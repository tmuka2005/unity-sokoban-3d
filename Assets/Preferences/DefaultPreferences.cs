using UnityEngine;

[CreateAssetMenu(menuName = "Game/DefaultPreferences")]
public sealed class DefaultPreferences : ScriptableObject
{
  [SerializeField]
  private float cameraYawDegreesPerScreenHeight = 155f;

  [SerializeField]
  private float cameraPitchDegreesPerScreenHeight = -93f;

  [SerializeField]
  private float cameraSensitivity = 1f;

  [SerializeField]
  private float musicVolume = 1f;

  [SerializeField]
  private float soundVolume = 1f;

  public Preferences Value => new(
    CameraYawDegreesPerScreenHeight: cameraYawDegreesPerScreenHeight,
    CameraPitchDegreesPerScreenHeight: cameraPitchDegreesPerScreenHeight,
    CameraSensitivity: cameraSensitivity,
    MusicVolume: musicVolume,
    SoundVolume: soundVolume
  );
}
