using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public delegate Task AsyncAction(CancellationToken ct);

public delegate Task<R> AsyncFunc<R>(CancellationToken ct);

public readonly struct Racer
{
  internal AsyncFunc<AsyncAction> Run { get; }

  internal Racer(AsyncFunc<AsyncAction> run)
  {
    Run = run;
  }
}

public readonly struct Racer<R>
{
  internal AsyncFunc<AsyncFunc<R>> Run { get; }

  internal Racer(AsyncFunc<AsyncFunc<R>> run)
  {
    Run = run;
  }
}

public static class Tasks
{
  public static Task Dispatch(this AsyncAction action, CancellationToken ct) => action(ct);

  public static Task<R> Dispatch<R>(this AsyncFunc<R> func, CancellationToken ct) => func(ct);

  public static AsyncAction Never { get; } = Once(_ => () => { });

  public static AsyncAction Delay(float seconds) => async ct =>
    await Awaitable.WaitForSecondsAsync(seconds, ct);

  public static AsyncAction Clicked(Button button) => Once(signal =>
  {
    UnityAction listener = () => signal();
    button.onClick.AddListener(listener);
    return () => button.onClick.RemoveListener(listener);
  });

  public static AsyncFunc<R> Clicked<R>(Button button, R result) => async ct =>
  {
    await Clicked(button).Dispatch(ct);
    return result;
  };

  public static AsyncAction Performed(InputAction action) => Once(signal =>
  {
    Action<InputAction.CallbackContext> listener = _ => signal();
    action.performed += listener;
    return () => action.performed -= listener;
  });

  public static AsyncFunc<R> Race<R>(params AsyncFunc<R>[] funcs) =>
    Race((IEnumerable<AsyncFunc<R>>)funcs);

  public static AsyncFunc<R> Race<R>(IEnumerable<AsyncFunc<R>> funcs) => async ct =>
  {
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    var tasks = funcs.Select(f => f.Dispatch(cts.Token)).ToArray();
    try
    {
      return await await Task.WhenAny(tasks);
    }
    finally
    {
      cts.Cancel();
      await Settle(tasks);
    }
  };

  public static AsyncAction Race(params AsyncAction[] actions) =>
    Race((IEnumerable<AsyncAction>)actions);

  public static AsyncAction Race(IEnumerable<AsyncAction> actions) => async ct =>
    await Race(actions.Select(Unit)).Dispatch(ct);

  public static AsyncAction Race(params Racer[] racers) => async ct =>
  {
    var onWin = await Race(racers.Select(it => it.Run)).Dispatch(ct);
    await onWin.Dispatch(ct);
  };

  public static AsyncFunc<R> Race<R>(params Racer<R>[] racers) => async ct =>
  {
    var onWin = await Race(racers.Select(it => it.Run)).Dispatch(ct);
    return await onWin.Dispatch(ct);
  };

  public static Racer<T> AsRacer<T>(this AsyncFunc<T> trigger) => new(async ct =>
  {
    var result = await trigger.Dispatch(ct);
    return _ => Task.FromResult(result);
  });

  public static Racer OnWin(this AsyncAction trigger, AsyncAction body) => new(async ct =>
  {
    await trigger.Dispatch(ct);
    return body;
  });

  public static Racer<R> OnWin<R>(this AsyncAction trigger, AsyncFunc<R> body) => new(async ct =>
  {
    await trigger.Dispatch(ct);
    return body;
  });

  public static Racer OnWin<T>(this AsyncFunc<T> trigger, Func<T, AsyncAction> body) =>
    new(async ct => body(await trigger.Dispatch(ct)));

  public static AsyncAction All(params AsyncAction[] actions) =>
    All((IEnumerable<AsyncAction>)actions);

  public static AsyncAction All(IEnumerable<AsyncAction> actions) => async ct =>
  {
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
    await Task.WhenAll(actions.Select(async action =>
    {
      try
      {
        await action.Dispatch(cts.Token);
      }
      catch
      {
        cts.Cancel();
        throw;
      }
    }).ToArray());
  };

  private static AsyncFunc<bool> Unit(AsyncAction action) => async ct =>
  {
    await action.Dispatch(ct);
    return true;
  };

  private static AsyncAction Once(Func<Action, Action> subscribe) => async ct =>
  {
    var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    using var registration = ct.Register(() => tcs.TrySetCanceled(ct));
    var unsubscribe = subscribe(() => tcs.TrySetResult(true));
    try
    {
      await tcs.Task;
    }
    finally
    {
      unsubscribe();
    }
  };

  private static async Task Settle(IEnumerable<Task> tasks)
  {
    foreach (var task in tasks)
    {
      try
      {
        await task;
      }
      catch (OperationCanceledException)
      {
      }
    }
  }
}
