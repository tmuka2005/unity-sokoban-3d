using System;
using UnityEngine;

internal static class Main
{
  private static AsyncAction MainAsync(Transform root, AssetRegistry assets) => async ct =>
  {
    var preferences = assets.DefaultPreferences.Value;
    root.CreateChild(
      assets.ApplicationEnterTransition,
      out var appEnterTransition
    );
    var titleEnterFadeIn = appEnterTransition.CoverInstant();
    while (true)
    {
      ct.ThrowIfCancellationRequested();
      GameStagePreset stage;
      AsyncAction gameFadeIn;
      using (root.CreateChild(assets.TitleView, out var title))
      {
        (stage, gameFadeIn) =
          await title.PlayAsync(
            transitionParent: root,
            fadeIn: titleEnterFadeIn
          ).Dispatch(ct);
      }
      using (root.CreateChild(assets.GameView, out var game))
      {
        titleEnterFadeIn =
          await game.PlayAsync(
            transitionParent: root,
            fadeIn: gameFadeIn,
            preset: stage,
            pref: preferences
          ).Dispatch(ct);
      }
    }
  };

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  private static async void Boot()
  {
    try
    {
      var request = Resources.LoadAsync<AssetRegistry>("AssetRegistry");
      await Awaitable.FromAsyncOperation(request);
      var rootObject = new GameObject("Root");
      await MainAsync(rootObject.transform, (AssetRegistry)request.asset)
        .Dispatch(Application.exitCancellationToken);
    }
    catch (OperationCanceledException)
    {
    }
    catch (Exception e)
    {
      Debug.LogError($"An exception was not handled: {e}");
    }
    finally
    {
#if UNITY_EDITOR
      UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
  }
}
