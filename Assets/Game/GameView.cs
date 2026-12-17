using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using LitMotion;
using TatsuyaMukai.ClosedSwitch;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GameView : MonoBehaviour
{
  [SerializeField]
  private PauseView pauseView;

  [SerializeField]
  private TMP_Text stageIntro;

  [SerializeField]
  private CanvasGroup gameClearOverlay;

  [SerializeField]
  private AudioSource gameClearSound;

  [SerializeField]
  private Prefab<TransitionView> returnTransition;

  [SerializeField]
  private Prefab<TransitionView> retryTransition;

  [SerializeField]
  private Button undoButton;

  [SerializeField]
  private Button redoButton;

  [SerializeField]
  private Button menuButton;

  [SerializeField]
  private AudioSource musicSource;

  [SerializeField]
  private AudioSource seSource;

  public AsyncFunc<(Result result, AsyncAction fadeIn)> PlayAsync(
    Transform transitionParent,
    AsyncAction fadeIn,
    GameStagePreset preset,
    StagePosition? introPosition,
    Preferences pref
  ) => async ct =>
  {
    using (gameObject.CreateChild(preset.StageCameraPrefab, out var stageCamera))
    {
      var (idToObj, stage) = CreateStage(transform, preset);
      var players = idToObj.Values.OfType<PlayerStageObject>().ToImmutableList();
      var bounds = new Bounds(center: preset.Center, size: preset.Size);
      stageCamera.Init(bounds);

      using var inputAction = new PlayerInputActions();
      var gameInput = inputAction.Game;
      try
      {
        if (introPosition is { } position)
        {
          stageIntro.text = $"STAGE {position.Label}";
          stageIntro.alpha = 0f;
          stageIntro.gameObject.SetActive(true);
          LMotion.Create(0f, 1f, 0.3f)
            .WithEase(Ease.OutQuad)
            .Bind(alpha => stageIntro.alpha = alpha)
            .AddTo(this);
        }
        await Delay(seconds: 0.25f).Dispatch(ct);
        musicSource.clip = preset.Music;
        musicSource.Play();
        await Delay(seconds: 0.75f).Dispatch(ct);
        if (introPosition.HasValue)
        {
          LMotion.Create(1f, 0f, 0.65f)
            .WithEase(Ease.InQuad)
            .WithOnComplete(() => stageIntro.gameObject.SetActive(false))
            .Bind(alpha => stageIntro.alpha = alpha)
            .AddTo(this);
        }
        await fadeIn.Dispatch(ct);
        gameInput.Enable();

        using (OrbitCameraForInput(gameInput.MoveCamera, stageCamera, pref))
        {
          var result = await PlayStageAsync(
            gameInput,
            stage,
            stageCamera,
            id => idToObj[id],
            players
          ).Dispatch(ct);
          transitionParent.CreateChild(
            result switch
            {
              Result.Retry => retryTransition,
              Result.Cleared => returnTransition,
              Result.ReturnToTitle => returnTransition,
            },
            out var transition
          );
          return (result, await transition.CoverAsync().Dispatch(ct));
        }
      }
      finally
      {
        gameInput.Disable();
      }
    }
  };

  private static (
    IReadOnlyDictionary<GameStage.EntityId, StageObject> idToObj,
    GameStage stage
  ) CreateStage(Transform parent, GameStagePreset preset)
  {
    var id = 0;
    var prefabToPos = preset.GetGameObjectPositions();
    var typeToRules = new Dictionary<GameStage.TypeId, IReadOnlyCollection<GameStage.Rule>>();
    var objToData =
      prefabToPos.SelectMany((kv, type) =>
      {
        var (prefab, positions) = kv;
        var typeId = new GameStage.TypeId(type);
        typeToRules.Add(typeId, prefab.Rules);

        return positions.Select(pos =>
        {
          parent.CreateChild(prefab, out var spawned);
          spawned.transform.SetLocalPositionAndRotation(
            localPosition: new(pos.X, pos.Y, pos.Z),
            localRotation: Quaternion.Euler(0f, 180f, 0f)
          );
          var data = (typeId, pos);
          return (spawned, data);
        });
      }).ToImmutableDictionary(it => it.spawned, it => it.data);
    var idToObj = objToData.ToImmutableDictionary((_) => new GameStage.EntityId(id++), it => it.Key);
    var idToData =
      idToObj.Join(
        inner: objToData,
        outerKeySelector: idToPrefab => idToPrefab.Value,
        innerKeySelector: prefabToPos1 => prefabToPos1.Key,
        resultSelector:
          (idToPrefab, prefabToPos1) => new { idToPrefab.Key, prefabToPos1.Value }
      ).ToImmutableDictionary(it => it.Key, it => it.Value);
    var size = preset.Size;
    var stage =
      new GameStage(
        (size.x, size.y, size.z),
        idToData,
        typeToRules.ToImmutableDictionary()
      );
    parent.CreateChild(preset.GroundPrefab, out var ground);
    ground.Build(preset.Size);
    return (idToObj, stage);
  }

  private static IDisposable OrbitCameraForInput(
    InputAction pointerPosition,
    StageCamera camera,
    Preferences pref
  )
  {
    Vector2? previous = null;

    void OnPerform(InputAction.CallbackContext ctx)
    {
      var current = ctx.ReadValue<Vector2>();
      if (previous is { } last)
      {
        var delta = (current - last) / Screen.height * pref.CameraSensitivity;
        camera.Orbit(
          deltaYaw: delta.x * pref.CameraYawDegreesPerScreenHeight,
          deltaPitch: delta.y * pref.CameraPitchDegreesPerScreenHeight
        );
      }
      previous = current;
    }

    void OnCancel(InputAction.CallbackContext ctx) => previous = null;

    pointerPosition.performed += OnPerform;
    pointerPosition.canceled += OnCancel;
    return new Disposable(() =>
    {
      pointerPosition.performed -= OnPerform;
      pointerPosition.canceled -= OnCancel;
    });
  }

  private AsyncFunc<Result> PlayStageAsync(
    PlayerInputActions.GameActions input,
    GameStage stage,
    StageCamera camera,
    Func<GameStage.EntityId, StageObject> idToObj,
    IReadOnlyCollection<PlayerStageObject> players
  ) => async ct =>
  {
    Result exit = null;
    var facing = new PlayerFacing();
    GameStage.Direction? queued = null;
    while (true)
    {
      ct.ThrowIfCancellationRequested();
      if (queued is { } next)
      {
        queued = null;
        await MoveWhileQueueingAsync(next).Dispatch(ct);
      }
      else
      {
        menuButton.interactable = true;
        undoButton.interactable = stage.CanUndo;
        redoButton.interactable = stage.CanRedo;
        await Race(
          Race(Performed(input.Pause), Clicked(menuButton)).OnWin(ShowMenuAsync),
          WaitForPlayerMoveInputAsync(
            input.MovePlayerForward,
            input.MovePlayerRight,
            input.MovePlayerBackward,
            input.MovePlayerLeft
          )
            .OnWin(it => MoveWhileQueueingAsync(camera.CameraLocalInput(it))),
          HistoryInput(undoButton, input.Undo).OnWin(UndoMovementAsync(stage, facing, idToObj)),
          HistoryInput(redoButton, input.Redo).OnWin(RedoMovementAsync(stage, facing, idToObj))
        ).Dispatch(ct);
      }
      if (exit != null)
      {
        return exit;
      }
      if (stage.IsCleared)
      {
        return await PlayClearAnimationAsync().Dispatch(ct);
      }
    }

    static AsyncAction HistoryInput(Button button, InputAction shortcut) =>
      button.interactable ? Race(Clicked(button), Performed(shortcut)) : Never;

    async System.Threading.Tasks.Task ShowMenuAsync(System.Threading.CancellationToken token)
    {
      DisableButtons();
      musicSource.Pause();
      var choice = await pauseView.ShowAndWaitForAction(seSource, input).Dispatch(token);
      switch (choice)
      {
        case PauseView.Result.Resume:
          musicSource.UnPause();
          break;
        case PauseView.Result.Retry:
          exit = new Result.Retry();
          break;
        case PauseView.Result.ReturnToTitle:
          exit = new Result.ReturnToTitle();
          break;
      }
    }

    AsyncAction MoveWhileQueueingAsync(GameStage.Direction direction) => async ct1 =>
    {
      using (
        OnPlayerMoveInput(
          input.MovePlayerForward,
          input.MovePlayerRight,
          input.MovePlayerBackward,
          input.MovePlayerLeft,
          it => queued = camera.CameraLocalInput(it)
        )
      )
      {
        await MovePlayersAsync(direction, stage, facing, idToObj, players).Dispatch(ct1);
      }
    };
  };

  private void DisableButtons()
  {
    undoButton.interactable = false;
    redoButton.interactable = false;
    menuButton.interactable = false;
  }

  private AsyncFunc<Result> PlayClearAnimationAsync() => async ct =>
  {
    musicSource.Stop();
    gameClearSound.Play();
    await LMotion.Create(gameClearOverlay.alpha, 0.9f, 2f)
      .WithEase(Ease.OutQuad)
      .Bind(x => gameClearOverlay.alpha = x)
      .ToValueTask(ct);
    await Delay(seconds: 1f).Dispatch(ct);
    return new Result.Cleared();
  };

  private AsyncAction MovePlayersAsync(
    GameStage.Direction direction,
    GameStage stage,
    PlayerFacing facing,
    Func<GameStage.EntityId, StageObject> idToObj,
    IReadOnlyCollection<PlayerStageObject> players
  ) => async ct =>
  {
    var movements = stage.MovePlayers(direction);
    var bumped = movements.Count <= 0 && facing.Current == direction;
    if (movements.Count > 0)
    {
      facing.Advance(direction);
    }
    else
    {
      facing.Turn(direction);
    }

    DisableButtons();
    if (movements.Count > 0)
    {
      await All(
        movements.Select(entry =>
          AnimatePathAsync(idToObj(entry.Key), entry.Value, rewind: false, direction))
      ).Dispatch(ct);
    }
    else if (bumped)
    {
      await All(players.Select(it => it.BumpAsync(direction))).Dispatch(ct);
    }
    else
    {
      await All(players.Select(it => it.TurnAsync(direction))).Dispatch(ct);
    }
  };

  private static AsyncFunc<GameStage.Direction> WaitForPlayerMoveInputAsync(
    InputAction moveForward,
    InputAction moveRight,
    InputAction moveBackward,
    InputAction moveLeft
  )
  {
    return Race(
      DirectionOf(moveForward, GameStage.Direction.PlusZ),
      DirectionOf(moveRight, GameStage.Direction.PlusX),
      DirectionOf(moveBackward, GameStage.Direction.MinusZ),
      DirectionOf(moveLeft, GameStage.Direction.MinusX)
    );

    static AsyncFunc<GameStage.Direction> DirectionOf(
      InputAction action,
      GameStage.Direction direction
    ) => async ct =>
    {
      await Performed(action).Dispatch(ct);
      return direction;
    };
  }

  private static IDisposable OnPlayerMoveInput(
    InputAction moveForward,
    InputAction moveRight,
    InputAction moveBackward,
    InputAction moveLeft,
    Action<GameStage.Direction> callback
  )
  {
    var listeners = new (InputAction action, Action<InputAction.CallbackContext> listener)[]
    {
      (moveForward, _ => callback(GameStage.Direction.PlusZ)),
      (moveRight, _ => callback(GameStage.Direction.PlusX)),
      (moveBackward, _ => callback(GameStage.Direction.MinusZ)),
      (moveLeft, _ => callback(GameStage.Direction.MinusX)),
    };
    foreach (var (action, listener) in listeners)
    {
      action.performed += listener;
    }
    return new Disposable(() =>
    {
      foreach (var (action, listener) in listeners)
      {
        action.performed -= listener;
      }
    });
  }

  private AsyncAction UndoMovementAsync(
    GameStage stage,
    PlayerFacing facing,
    Func<GameStage.EntityId, StageObject> idToObj
  ) => async ct =>
  {
    var undone = stage.Undo();
    if (undone.Count > 0)
    {
      facing.Undo();
    }
    var restored = facing.Current;
    DisableButtons();
    await All(
      undone.Select(entry =>
        AnimatePathAsync(idToObj(entry.Key), entry.Value, rewind: true, restored))
    ).Dispatch(ct);
  };

  private AsyncAction RedoMovementAsync(
    GameStage stage,
    PlayerFacing facing,
    Func<GameStage.EntityId, StageObject> idToObj
  ) => async ct =>
  {
    var redone = stage.Redo();
    if (redone.Count > 0)
    {
      facing.Redo();
    }
    var restored = facing.Current;
    DisableButtons();
    await All(
      redone.Select(entry =>
        AnimatePathAsync(idToObj(entry.Key), entry.Value, rewind: false, restored))
    ).Dispatch(ct);
  };

  private static AsyncAction AnimatePathAsync(
    StageObject stageObject,
    IReadOnlyList<GameStage.Movement> path,
    bool rewind,
    GameStage.Direction facing
  ) =>
    stageObject is PlayerStageObject player
      ? AnimatePlayerPathAsync(player, path, rewind, facing)
      : AnimateOrderedAsync(stageObject, Ordered(path, rewind), rewind, turnAt: -1, null);

  private static AsyncAction AnimatePlayerPathAsync(
    PlayerStageObject player,
    IReadOnlyList<GameStage.Movement> path,
    bool rewind,
    GameStage.Direction facing
  ) => async ct =>
  {
    var ordered = Ordered(path, rewind);
    var turnAt = rewind
      ? ordered.FindLastIndex(IsHorizontal)
      : ordered.FindIndex(IsHorizontal);
    await AnimateOrderedAsync(player, ordered, rewind, turnAt, facing).Dispatch(ct);
    if (turnAt < 0)
    {
      await player.TurnAsync(facing).Dispatch(ct);
    }
  };

  private static AsyncAction AnimateOrderedAsync(
    StageObject stageObject,
    ImmutableList<GameStage.Movement> ordered,
    bool rewind,
    int turnAt,
    GameStage.Direction? facing
  ) => async ct =>
  {
    for (var i = 0; i < ordered.Count; i++)
    {
      var animation = AnimateAsync(stageObject, ordered[i], rewind);
      if (i == turnAt && facing is { } direction && stageObject is PlayerStageObject player)
      {
        await All(animation, player.TurnAsync(direction)).Dispatch(ct);
      }
      else
      {
        await animation.Dispatch(ct);
      }
    }
  };

  private static ImmutableList<GameStage.Movement> Ordered(
    IReadOnlyList<GameStage.Movement> path,
    bool rewind
  ) => (rewind ? path.Reverse() : path).ToImmutableList();

  private static bool IsHorizontal(GameStage.Movement movement) =>
    movement.From.X != movement.To.X || movement.From.Z != movement.To.Z;

  private static AsyncAction AnimateAsync(
    StageObject stageObject,
    GameStage.Movement movement,
    bool rewind
  )
  {
    var ((x0, y0, z0), (x1, y1, z1)) = movement;
    var past = new Vector3(x0, y0, z0);
    var current = new Vector3(x1, y1, z1);
    return (y1 - y0) switch
    {
      > 0 => stageObject.ClimbAsync((past, current), rewind),
      < 0 => stageObject.FallAsync((past.y, current.y), rewind),
      _ =>
        stageObject.WalkAsync(
          ((past.x, past.z), (current.x, current.z)),
          rewind
        ),
    };
  }

  [Closed]
  public abstract record Result
  {
    private Result() { }

    public sealed record Cleared : Result;

    public sealed record Retry : Result;

    public sealed record ReturnToTitle : Result;
  }

  private sealed class PlayerFacing
  {
    private readonly Stack<GameStage.Direction> _moveHistory = new();
    private readonly Stack<GameStage.Direction> _undoHistory = new();

    public GameStage.Direction Current { get; private set; } = InitialDirection;

    private const GameStage.Direction InitialDirection = GameStage.Direction.MinusZ;

    public void Advance(GameStage.Direction direction)
    {
      _moveHistory.Push(direction);
      _undoHistory.Clear();
      Current = direction;
    }

    public void Turn(GameStage.Direction direction) => Current = direction;

    public void Undo()
    {
      if (_moveHistory.Count <= 0)
      {
        return;
      }
      _undoHistory.Push(_moveHistory.Pop());
      Current = _moveHistory.Count > 0 ? _moveHistory.Peek() : InitialDirection;
    }

    public void Redo()
    {
      if (_undoHistory.Count <= 0)
      {
        return;
      }
      _moveHistory.Push(_undoHistory.Pop());
      Current = _moveHistory.Peek();
    }
  }
}
