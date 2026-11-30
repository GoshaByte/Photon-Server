using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(GameEntity))]
[RequireComponent(typeof(XSceneRefTarget))]
[RequireComponent(typeof(Rigidbody))]
[AddComponentMenu("Gorilla Tag/Game Entity/Basketball Hoop")]
public class BasketballHoop : MonoBehaviour, IGameEntityComponent, IGameEntitySerialize, IGameEntityCustomStateChange
{
	public event Action OnScoresChanged;

	public IReadOnlyList<BasketballHoop.ScoreEntry> Scores
	{
		get
		{
			return this._scores;
		}
	}

	private void Reset()
	{
		this.entity = base.GetComponent<GameEntity>();
		this.entity.pickupable = false;
		Rigidbody component = base.GetComponent<Rigidbody>();
		component.useGravity = false;
		component.isKinematic = true;
		base.gameObject.layer = LayerMask.NameToLayer("Gorilla Trigger");
	}

	private void Awake()
	{
		this._trigger = base.GetComponent<Collider>();
		this._lastScoreTimes = new float[this.balls.Length];
		this._ballHomes = new Vector3[this.balls.Length];
		for (int i = 0; i < this.balls.Length; i++)
		{
			if (this.balls[i])
			{
				this._ballHomes[i] = this.balls[i].transform.position;
			}
		}
	}

	private void OnEnable()
	{
		RoomSystem.LeftRoomEvent += new Action(this.OnLeftRoom);
		RoomSystem.PlayerLeftEvent += new Action<NetPlayer>(this.OnPlayerLeftRoom);
		if (this._grabHandlers == null)
		{
			this._grabHandlers = new Action[this.balls.Length];
		}
		for (int i = 0; i < this.balls.Length; i++)
		{
			GameEntity ball = this.balls[i];
			if (ball)
			{
				ref Action ptr = ref this._grabHandlers[i];
				if (ptr == null)
				{
					ptr = delegate
					{
						this.AddPlayer(ball.heldByActorNumber);
					};
				}
				GameEntity ball2 = ball;
				ball2.OnGrabbed = (Action)Delegate.Combine(ball2.OnGrabbed, this._grabHandlers[i]);
			}
		}
		if (this.gameArea)
		{
			this.gameArea.OnCountChanged += this.OnGameAreaCountChanged;
		}
		this.OnGameAreaCountChanged();
	}

	private void OnDisable()
	{
		RoomSystem.LeftRoomEvent -= new Action(this.OnLeftRoom);
		RoomSystem.PlayerLeftEvent -= new Action<NetPlayer>(this.OnPlayerLeftRoom);
		for (int i = 0; i < this.balls.Length; i++)
		{
			if (this.balls[i])
			{
				GameEntity gameEntity = this.balls[i];
				gameEntity.OnGrabbed = (Action)Delegate.Remove(gameEntity.OnGrabbed, this._grabHandlers[i]);
			}
		}
		if (this.gameArea)
		{
			this.gameArea.OnCountChanged -= this.OnGameAreaCountChanged;
		}
		this._armedBalls.Clear();
		this.ClearPendingRequests();
	}

	private void Update()
	{
		if (this._pendingReset || this._pendingScorers.Count > 0)
		{
			this.ApplyNextRequest();
		}
	}

	private void OnLeftRoom()
	{
		this.entity.SetState(0L);
		this._scores.Clear();
		this.ClearPendingRequests();
		Action onScoresChanged = this.OnScoresChanged;
		if (onScoresChanged == null)
		{
			return;
		}
		onScoresChanged();
	}

	private void OnPlayerLeftRoom(NetPlayer player)
	{
		int num = this.FindEntry(player.ActorNumber);
		if (num < 0)
		{
			return;
		}
		this._scores.RemoveAt(num);
		Action onScoresChanged = this.OnScoresChanged;
		if (onScoresChanged == null)
		{
			return;
		}
		onScoresChanged();
	}

	private void OnTriggerEnter(Collider other)
	{
		GameEntity gameEntity;
		Rigidbody rigidbody;
		if (!this.TryGetLocalPlayersBall(other, out gameEntity, out rigidbody))
		{
			return;
		}
		if (rigidbody.linearVelocity.y >= 0f || rigidbody.worldCenterOfMass.y <= this._trigger.bounds.center.y)
		{
			return;
		}
		for (int i = 0; i < this._armedBalls.Count; i++)
		{
			if (this._armedBalls[i].Item1 == gameEntity)
			{
				this._armedBalls[i] = new ValueTuple<GameEntity, float>(gameEntity, Time.time);
				return;
			}
		}
		this._armedBalls.Add(new ValueTuple<GameEntity, float>(gameEntity, Time.time));
	}

	private void OnTriggerExit(Collider other)
	{
		GameEntity ball;
		Rigidbody rigidbody;
		if (!this.TryGetLocalPlayersBall(other, out ball, out rigidbody))
		{
			return;
		}
		int num = this._armedBalls.FindIndex(([TupleElementNames(new string[] { "ball", "time" })] ValueTuple<GameEntity, float> a) => a.Item1 == ball);
		if (num < 0)
		{
			return;
		}
		float item = this._armedBalls[num].Item2;
		this._armedBalls.RemoveAt(num);
		if (rigidbody.worldCenterOfMass.y >= this._trigger.bounds.min.y || Time.time > item + 1f)
		{
			return;
		}
		int num2 = Array.IndexOf<GameEntity>(this.balls, ball);
		if (Time.time < this._lastScoreTimes[num2] + this.ballScoreCooldown)
		{
			return;
		}
		this._lastScoreTimes[num2] = Time.time;
		this.RequestScore();
	}

	private bool TryGetLocalPlayersBall(Collider other, out GameEntity ball, out Rigidbody rb)
	{
		ball = null;
		rb = other.attachedRigidbody;
		return rb && rb.TryGetComponent<GameEntity>(out ball) && Array.IndexOf<GameEntity>(this.balls, ball) >= 0 && !ball.IsHeld() && NetworkSystem.Instance.LocalPlayer != null && ball.lastHeldByActorNumber == NetworkSystem.Instance.LocalPlayer.ActorNumber;
	}

	private void RequestScore()
	{
		long state = this.entity.GetState();
		this.SendRequest(BasketballHoop.Pack(BasketballHoop.GetResetGeneration(state), BasketballHoop.GetBasketCount(state) + 1, NetworkSystem.Instance.LocalPlayer.ActorNumber));
	}

	public void RequestReset()
	{
		if (!this._canStartNewGame)
		{
			return;
		}
		long state = this.entity.GetState();
		this.SendRequest(BasketballHoop.Pack(BasketballHoop.GetResetGeneration(state) + 1, 0, -1));
	}

	private void SendRequest(long request)
	{
		if (!this.entity.manager || NetworkSystem.Instance.LocalPlayer == null)
		{
			return;
		}
		if (this.entity.manager.IsAuthority())
		{
			this.QueueRequest(request, NetworkSystem.Instance.LocalPlayer.ActorNumber);
			return;
		}
		this.entity.RequestState(request);
	}

	public bool CanChangeState(long newState, int playerId)
	{
		this.QueueRequest(newState, playerId);
		return false;
	}

	private void QueueRequest(long request, int playerId)
	{
		int resetGeneration = BasketballHoop.GetResetGeneration(this.entity.GetState());
		if (BasketballHoop.GetResetGeneration(request) == ((resetGeneration + 1) & 65535) && BasketballHoop.GetScorer(request) == -1)
		{
			this._pendingReset = true;
			this._pendingScorers.Clear();
			return;
		}
		if (BasketballHoop.GetResetGeneration(request) == resetGeneration && BasketballHoop.GetScorer(request) == playerId && !this._pendingReset && this._pendingScorers.Count < 32)
		{
			this._pendingScorers.Enqueue(playerId);
		}
	}

	private void ApplyNextRequest()
	{
		if (this._awaitingState && Time.time < this._stateRequestTime + 1f)
		{
			return;
		}
		long state = this.entity.GetState();
		int resetGeneration = BasketballHoop.GetResetGeneration(state);
		long num;
		if (this._pendingReset)
		{
			this._pendingReset = false;
			num = BasketballHoop.Pack(resetGeneration + 1, 0, -1);
		}
		else
		{
			num = BasketballHoop.Pack(resetGeneration, BasketballHoop.GetBasketCount(state) + 1, this._pendingScorers.Dequeue());
		}
		this._awaitingState = true;
		this._stateRequestTime = Time.time;
		this.entity.RequestState(num);
	}

	private void ClearPendingRequests()
	{
		this._pendingScorers.Clear();
		this._pendingReset = false;
		this._awaitingState = false;
	}

	private void OnGameAreaCountChanged()
	{
		this._canStartNewGame = !this.gameArea || this.gameArea.RigCount == 0;
		if (!this.newGameButton)
		{
			return;
		}
		this.newGameButton.isOn = this._canStartNewGame;
		this.newGameButton.UpdateColor();
	}

	private static long Pack(int resetGeneration, int basketCount, int scorer)
	{
		return ((long)(resetGeneration & 65535) << 48) | ((long)(basketCount & 65535) << 32) | (long)((ulong)scorer);
	}

	private static int GetResetGeneration(long state)
	{
		return (int)((state >> 48) & 65535L);
	}

	private static int GetBasketCount(long state)
	{
		return (int)((state >> 32) & 65535L);
	}

	private static int GetScorer(long state)
	{
		return (int)state;
	}

	private int FindEntry(int actorNumber)
	{
		for (int i = 0; i < this._scores.Count; i++)
		{
			if (this._scores[i].actorNumber == actorNumber)
			{
				return i;
			}
		}
		return -1;
	}

	private int AddPlayer(int actorNumber)
	{
		int num = this.FindEntry(actorNumber);
		if (num >= 0 || actorNumber == -1 || this._scores.Count >= 32)
		{
			return num;
		}
		this._scores.Add(new BasketballHoop.ScoreEntry
		{
			actorNumber = actorNumber
		});
		Action onScoresChanged = this.OnScoresChanged;
		if (onScoresChanged != null)
		{
			onScoresChanged();
		}
		return this._scores.Count - 1;
	}

	private void AddScore(int actorNumber, int amount)
	{
		int num = this.AddPlayer(actorNumber);
		if (num < 0)
		{
			return;
		}
		BasketballHoop.ScoreEntry scoreEntry = this._scores[num];
		scoreEntry.score += amount;
		this._scores[num] = scoreEntry;
		Action onScoresChanged = this.OnScoresChanged;
		if (onScoresChanged == null)
		{
			return;
		}
		onScoresChanged();
	}

	private void ResetGame(bool live)
	{
		this._scores.Clear();
		this._armedBalls.Clear();
		for (int i = 0; i < this.balls.Length; i++)
		{
			GameEntity gameEntity = this.balls[i];
			if (gameEntity)
			{
				GameEntityDelayedReturn gameEntityDelayedReturn;
				if (gameEntity.IsHeld())
				{
					this.AddPlayer(gameEntity.heldByActorNumber);
				}
				else if (live && gameEntity.snappedByActorNumber == -1 && gameEntity.attachedToEntityId == GameEntityId.Invalid && (gameEntity.transform.position - this._ballHomes[i]).sqrMagnitude > 0.0025000002f && gameEntity.TryGetComponent<GameEntityDelayedReturn>(out gameEntityDelayedReturn))
				{
					gameEntityDelayedReturn.ReturnNow();
				}
			}
		}
		Action onScoresChanged = this.OnScoresChanged;
		if (onScoresChanged == null)
		{
			return;
		}
		onScoresChanged();
	}

	public void OnEntityInit()
	{
		Action onScoresChanged = this.OnScoresChanged;
		if (onScoresChanged == null)
		{
			return;
		}
		onScoresChanged();
	}

	public void OnEntityDestroy()
	{
	}

	public void OnEntityStateChange(long prevState, long newState)
	{
		this._awaitingState = false;
		bool flag = this.entity.manager && this.entity.manager.IsZoneActive();
		if (BasketballHoop.GetResetGeneration(newState) != BasketballHoop.GetResetGeneration(prevState))
		{
			this.ResetGame(flag);
			if (flag)
			{
				UnityEvent onGameReset = this.OnGameReset;
				if (onGameReset == null)
				{
					return;
				}
				onGameReset.Invoke();
			}
			return;
		}
		int num = (BasketballHoop.GetBasketCount(newState) - BasketballHoop.GetBasketCount(prevState)) & 65535;
		if (num == 0 || !flag)
		{
			return;
		}
		this.AddScore(BasketballHoop.GetScorer(newState), num);
		if (this.fx)
		{
			this.fx.SetActive(false);
			this.fx.SetActive(true);
		}
		UnityEvent onBasket = this.OnBasket;
		if (onBasket == null)
		{
			return;
		}
		onBasket.Invoke();
	}

	public void OnGameEntitySerialize(BinaryWriter writer)
	{
		writer.Write((byte)this._scores.Count);
		foreach (BasketballHoop.ScoreEntry scoreEntry in this._scores)
		{
			writer.Write(scoreEntry.actorNumber);
			writer.Write(scoreEntry.score);
		}
	}

	public void OnGameEntityDeserialize(BinaryReader reader)
	{
		this._scores.Clear();
		int num = (int)reader.ReadByte();
		for (int i = 0; i < num; i++)
		{
			BasketballHoop.ScoreEntry scoreEntry = new BasketballHoop.ScoreEntry
			{
				actorNumber = reader.ReadInt32(),
				score = reader.ReadInt32()
			};
			if (this._scores.Count < 32 && scoreEntry.actorNumber != -1 && this.FindEntry(scoreEntry.actorNumber) < 0)
			{
				this._scores.Add(scoreEntry);
			}
		}
		Action onScoresChanged = this.OnScoresChanged;
		if (onScoresChanged == null)
		{
			return;
		}
		onScoresChanged();
	}

	private const int MAX_ENTRIES = 32;

	private const float MAX_ARMED_TIME = 1f;

	private const float AT_HOME_DISTANCE_SQ = 0.0025000002f;

	private const float STATE_APPLY_TIMEOUT = 1f;

	[SerializeField]
	private GameEntity entity;

	[Tooltip("Balls that can score in this hoop. Grabbing one adds the player to the scoreboard.")]
	[SerializeField]
	private GameEntity[] balls;

	[Tooltip("Seconds before the same ball can score again")]
	[SerializeField]
	private float ballScoreCooldown = 1f;

	[Tooltip("Re-enabled every time a basket is scored")]
	[SerializeField]
	private GameObject fx;

	[Tooltip("Triggers on every client when a basket is scored")]
	[SerializeField]
	private UnityEvent OnBasket;

	[Tooltip("Triggers on every client when the game is reset")]
	[SerializeField]
	private UnityEvent OnGameReset;

	[Tooltip("The new game button can't be pressed while any player is inside this volume")]
	[SerializeField]
	private RigEventVolume gameArea;

	[Tooltip("Shown on (enabled) while the game area is empty")]
	[SerializeField]
	private GorillaPressableButton newGameButton;

	private readonly List<BasketballHoop.ScoreEntry> _scores = new List<BasketballHoop.ScoreEntry>();

	[TupleElementNames(new string[] { "ball", "time" })]
	private readonly List<ValueTuple<GameEntity, float>> _armedBalls = new List<ValueTuple<GameEntity, float>>();

	private float[] _lastScoreTimes;

	private Vector3[] _ballHomes;

	private Action[] _grabHandlers;

	private Collider _trigger;

	private bool _canStartNewGame;

	private readonly Queue<int> _pendingScorers = new Queue<int>();

	private bool _pendingReset;

	private bool _awaitingState;

	private float _stateRequestTime;

	public struct ScoreEntry
	{
		public int actorNumber;

		public int score;
	}
}
