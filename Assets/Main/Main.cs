using System;
using UnityEngine;

internal static class Main
{
  private static AsyncAction MainAsync(Transform root, AssetRegistry assets) => async ct =>
  {
    var catalog = assets.StageCatalog;
    var progress = new StageProgress();
    var preferences = Preferences.Load(assets.DefaultPreferences.Value);
    root.CreateChild(
      assets.ApplicationEnterTransition,
      out var appEnterTransition
    );
    var fadeIn = appEnterTransition.CoverInstant();
    while (true)
    {
      ct.ThrowIfCancellationRequested();
      StagePosition position;
      using (root.CreateChild(assets.TitleView, out var title))
      {
        (position, fadeIn, preferences) =
          await title.PlayAsync(
            catalog, progress,
            transitionParent: root,
            fadeIn: fadeIn,
            pref: preferences
          ).Dispatch(ct);
      }
      var retry = false;
      while (true)
      {
        var stage = catalog.GetStage(position);
        GameView.Result result;
        using (root.CreateChild(assets.GameView, out var game))
        {
          (result, fadeIn) =
            await game.PlayAsync(
              transitionParent: root,
              fadeIn: fadeIn,
              preset: stage,
              introPosition: retry ? null : position,
              pref: preferences
            ).Dispatch(ct);
        }
        retry = result is GameView.Result.Retry;
        if (retry)
        {
          continue;
        }
        if (result is GameView.Result.Cleared)
        {
          progress.MarkCleared(stage);
          if (catalog.GetNext(position) is { } next)
          {
            position = next;
            continue;
          }
        }
        break;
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
