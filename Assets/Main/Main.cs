using System;
using UnityEngine;

internal static class Main
{
  private static AsyncAction MainAsync(Transform root, AssetRegistry assets) => async ct =>
  {
    var preferences = Preferences.Load(assets.DefaultPreferences.Value);
    root.CreateChild(
      assets.ApplicationEnterTransition,
      out var appEnterTransition
    );
    var fadeIn = appEnterTransition.CoverInstant();
    while (true)
    {
      ct.ThrowIfCancellationRequested();
      GameStagePreset stage;
      using (root.CreateChild(assets.TitleView, out var title))
      {
        (stage, fadeIn, preferences) =
          await title.PlayAsync(
            transitionParent: root,
            fadeIn: fadeIn,
            pref: preferences
          ).Dispatch(ct);
      }
      GameView.Result result;
      do
      {
        using (root.CreateChild(assets.GameView, out var game))
        {
          (result, fadeIn) =
            await game.PlayAsync(
              transitionParent: root,
              fadeIn: fadeIn,
              preset: stage,
              pref: preferences
            ).Dispatch(ct);
        }
      } while (result is GameView.Result.Retry);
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
