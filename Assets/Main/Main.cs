using System;
using UnityEngine;

internal static class Main
{
  private static AsyncAction MainAsync(Transform root, AssetRegistry assets) => async ct =>
  {
    var preferences = Preferences.Of(assets.DefaultPreferences);
    root.CreateChild(
      assets.ApplicationEnterTransition,
      out var appEnterTransition
    );
    var titleEnterFadeIn = appEnterTransition.CoverInstant();
    while (true)
    {
      ct.ThrowIfCancellationRequested();
      var (stage, gameFadeIn) =
        await assets.TitleView.PlayAsync(
          parent: root,
          fadeIn: titleEnterFadeIn,
          pref: preferences
        ).Dispatch(ct);
      titleEnterFadeIn =
        await assets.GameView.PlayAsync(
          parent: root,
          fadeIn: gameFadeIn,
          preset: stage,
          pref: preferences
        ).Dispatch(ct);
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
