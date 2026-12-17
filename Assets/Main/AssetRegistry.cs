using UnityEngine;

[CreateAssetMenu(menuName = "Game/AssetRegistry")]
public sealed class AssetRegistry : ScriptableObject
{
  [SerializeField]
  private Prefab<TransitionView> applicationEnterTransition;

  [SerializeField]
  private Prefab<TitleView> titleView;

  [SerializeField]
  private Prefab<GameView> gameView;

  [SerializeField]
  private DefaultPreferences defaultPreferences;

  [SerializeField]
  private StageCatalog stageCatalog;

  // ===

  public StageCatalog StageCatalog => stageCatalog;

  public Prefab<TransitionView> ApplicationEnterTransition => applicationEnterTransition;

  public Prefab<TitleView> TitleView => titleView;

  public Prefab<GameView> GameView => gameView;

  public DefaultPreferences DefaultPreferences => defaultPreferences;
}
