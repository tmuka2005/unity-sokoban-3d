using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using LitMotion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GameView : MonoBehaviour
{
  [SerializeField]
  private PauseView pauseView;

  [SerializeField]
  private CanvasGroup gameClearOverlay;

  [SerializeField]
  private AudioSource gameClearSound;

  [SerializeField]
  private TransitionView returnTransitionPrefab;

  [SerializeField]
  private Button undoButton;

  [SerializeField]
  private Button redoButton;

  [SerializeField]
  private AudioSource musicSource;

  [SerializeField]
  private AudioSource seSource;

  public AsyncFunc<AsyncAction> PlayAsync(
    Transform parent,
    AsyncAction fadeIn,
    GameStagePreset preset,
    Preferences pref
  ) => async ct =>
  {
    using (parent.CreateChild(this, out var instantiated, copyIfExisting: false))
    using (instantiated.gameObject.CreateChild(preset.StageCameraPrefab, out var stageCamera))
    {
      var (idToObj, stage) = CreateStage(instantiated.transform, preset);
      var players = idToObj.Values.OfType<PlayerStageObject>().ToImmutableList();
      var bounds = new Bounds(center: preset.Center, size: preset.Size);
      stageCamera.Init(bounds);

      using var inputAction = new PlayerInputActions();
      var gameInput = inputAction.Game;
      try
      {
        await Delay(seconds: 0.25f).Dispatch(ct);
        instantiated.musicSource.clip = preset.Music;
        instantiated.musicSource.Play();
        await Delay(seconds: 0.75f).Dispatch(ct);
        await fadeIn.Dispatch(ct);
        gameInput.Enable();

        using (OrbitCameraForInput(gameInput.MoveCamera, stageCamera, pref))
        {
          var exit =
            await Race(
              instantiated.WaitForReturnToTitleActionAsync(parent, gameInput),
              instantiated.WaitForStageCompletionAsync(
                parent,
                gameInput.MovePlayerForward,
                gameInput.MovePlayerRight,
                gameInput.MovePlayerBackward,
                gameInput.MovePlayerLeft,
                stage,
                stageCamera,
                id => idToObj[id],
                players
              )
            ).Dispatch(ct);
          return await exit.Dispatch(ct);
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
        var delta = (current - last) / Screen.height;
        camera.Orbit(
          deltaYaw: delta.x * pref.Current.CameraYawDegreesPerScreenHeight,
          deltaPitch: delta.y * pref.Current.CameraPitchDegreesPerScreenHeight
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

  private AsyncFunc<AsyncFunc<AsyncAction>> WaitForStageCompletionAsync(
    Transform transitionParent,
    InputAction moveForward,
    InputAction moveRight,
    InputAction moveBackward,
    InputAction moveLeft,
    GameStage stage,
    StageCamera camera,
    Func<GameStage.EntityId, StageObject> idToObj,
    IReadOnlyCollection<PlayerStageObject> players
  ) => async ct =>
  {
    var facing = new PlayerFacing();
    while (true)
    {
      ct.ThrowIfCancellationRequested();
      var animate =
        await Race(
          MovePlayerForInputAsync(
            moveForward,
            moveRight,
            moveBackward,
            moveLeft,
            stage,
            camera,
            facing,
            idToObj,
            players
          ),
          UndoMovementForInputAsync(stage, facing, idToObj),
          RedoMovementForInputAsync(stage, facing, idToObj)
        ).Dispatch(ct);
      await animate.Dispatch(ct);
      if (stage.IsCleared)
      {
        musicSource.Stop();
        gameClearSound.Play();
        await LMotion.Create(gameClearOverlay.alpha, 0.9f, 2f)
          .WithEase(Ease.OutQuad)
          .Bind(x => gameClearOverlay.alpha = x)
          .ToValueTask(ct);
        await Delay(seconds: 1f).Dispatch(ct);
        transitionParent.CreateChild(returnTransitionPrefab, out var transition);
        return transition.CoverAsync();
      }
    }
  };

  private AsyncFunc<AsyncAction> MovePlayerForInputAsync(
    InputAction moveForward,
    InputAction moveRight,
    InputAction moveBackward,
    InputAction moveLeft,
    GameStage stage,
    StageCamera camera,
    PlayerFacing facing,
    Func<GameStage.EntityId, StageObject> idToObj,
    IReadOnlyCollection<PlayerStageObject> players
  ) => async ct =>
  {
    var worldDirection =
      await WaitForPlayerMoveInputAsync(moveForward, moveRight, moveBackward, moveLeft)
        .Dispatch(ct);
    var direction = camera.CameraLocalInput(worldDirection);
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
    undoButton.interactable = stage.CanUndo;
    redoButton.interactable = stage.CanRedo;

    return async ct1 =>
    {
      undoButton.interactable = false;
      redoButton.interactable = false;
      if (movements.Count > 0)
      {
        await All(
          movements.Select(entry =>
            AnimatePathAsync(idToObj(entry.Key), entry.Value, rewind: false, direction))
        ).Dispatch(ct1);
      }
      else if (bumped)
      {
        await All(players.Select(it => it.BumpAsync(direction))).Dispatch(ct1);
      }
      else
      {
        await All(players.Select(it => it.TurnAsync(direction))).Dispatch(ct1);
      }
      undoButton.interactable = stage.CanUndo;
      redoButton.interactable = stage.CanRedo;
    };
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

  private AsyncFunc<AsyncAction> UndoMovementForInputAsync(
    GameStage stage,
    PlayerFacing facing,
    Func<GameStage.EntityId, StageObject> idToObj
  ) => async ct =>
  {
    await Clicked(undoButton).Dispatch(ct);
    var undone = stage.Undo();
    if (undone.Count > 0)
    {
      facing.Undo();
    }
    var restored = facing.Current;
    undoButton.interactable = stage.CanUndo;
    redoButton.interactable = stage.CanRedo;
    return async ct1 =>
    {
      undoButton.interactable = false;
      redoButton.interactable = false;
      await All(
        undone.Select(entry =>
          AnimatePathAsync(idToObj(entry.Key), entry.Value, rewind: true, restored))
      ).Dispatch(ct1);
      undoButton.interactable = stage.CanUndo;
      redoButton.interactable = stage.CanRedo;
    };
  };

  private AsyncFunc<AsyncAction> RedoMovementForInputAsync(
    GameStage stage,
    PlayerFacing facing,
    Func<GameStage.EntityId, StageObject> idToObj
  ) => async ct =>
  {
    await Clicked(redoButton).Dispatch(ct);
    var redone = stage.Redo();
    if (redone.Count > 0)
    {
      facing.Redo();
    }
    var restored = facing.Current;
    undoButton.interactable = stage.CanUndo;
    redoButton.interactable = stage.CanRedo;
    return async ct1 =>
    {
      undoButton.interactable = false;
      redoButton.interactable = false;
      await All(
        redone.Select(entry =>
          AnimatePathAsync(idToObj(entry.Key), entry.Value, rewind: false, restored))
      ).Dispatch(ct1);
      undoButton.interactable = stage.CanUndo;
      redoButton.interactable = stage.CanRedo;
    };
  };

  private AsyncFunc<AsyncFunc<AsyncAction>> WaitForReturnToTitleActionAsync(
    Transform parent,
    PlayerInputActions.GameActions inputAction
  ) => async ct =>
  {
    while (true)
    {
      ct.ThrowIfCancellationRequested();
      await Performed(inputAction.Pause).Dispatch(ct);
      musicSource.Pause();
      var pauseResult = await pauseView.ShowAndWaitForAction(seSource, inputAction).Dispatch(ct);
      switch (pauseResult)
      {
        case PauseView.Result.Resume:
          musicSource.UnPause();
          continue;
        case PauseView.Result.ReturnToTitle:
          parent.CreateChild(returnTransitionPrefab, out var transition);
          return transition.CoverAsync();
        default:
          throw new Exception($"Unknown {typeof(PauseView.Result)} type >.<");
      }
    }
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
