using UnityEngine;

[CreateAssetMenu(menuName = "Game/DefaultPreferences")]
public sealed class DefaultPreferences : ScriptableObject
{
  [SerializeField]
  private float cameraYawDegreesPerScreenHeight = 155f;

  [SerializeField]
  private float cameraPitchDegreesPerScreenHeight = -93f;

  public Preferences Value => new(
    CameraYawDegreesPerScreenHeight: cameraYawDegreesPerScreenHeight,
    CameraPitchDegreesPerScreenHeight: cameraPitchDegreesPerScreenHeight
  );
}
