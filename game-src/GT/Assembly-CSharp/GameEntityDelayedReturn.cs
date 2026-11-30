using System;
using GorillaTag.Audio;
using UnityEngine;

[AddComponentMenu("GorillaTag/Game Entity/Game Entity Delayed Return")]
public class GameEntityDelayedReturn : MonoBehaviour, IGameEntityComponent, IDelayedExecListener
{
	public void OnEntityInit()
	{
		Transform transform = base.transform;
		this.initialPosition = transform.position;
		this.initialRotation = transform.rotation;
		this.initialScale = transform.localScale;
		Rigidbody componentInParent = base.GetComponentInParent<Rigidbody>();
		this.initialIsKinematic = componentInParent != null && componentInParent.isKinematic;
		this.initialized = true;
		GameEntity gameEntity = this.gameEntity;
		gameEntity.OnGrabbed = (Action)Delegate.Combine(gameEntity.OnGrabbed, new Action(this.OnInteractionStarted));
		GameEntity gameEntity2 = this.gameEntity;
		gameEntity2.OnSnapped = (Action)Delegate.Combine(gameEntity2.OnSnapped, new Action(this.OnInteractionStarted));
		GameEntity gameEntity3 = this.gameEntity;
		gameEntity3.OnAttached = (Action)Delegate.Combine(gameEntity3.OnAttached, new Action(this.OnInteractionStarted));
		GameEntity gameEntity4 = this.gameEntity;
		gameEntity4.OnReleased = (Action)Delegate.Combine(gameEntity4.OnReleased, new Action(this.OnInteractionEnded));
		GameEntity gameEntity5 = this.gameEntity;
		gameEntity5.OnUnsnapped = (Action)Delegate.Combine(gameEntity5.OnUnsnapped, new Action(this.OnInteractionEnded));
		GameEntity gameEntity6 = this.gameEntity;
		gameEntity6.OnDetached = (Action)Delegate.Combine(gameEntity6.OnDetached, new Action(this.OnInteractionEnded));
		if (!this.IsCurrentlyInteracting())
		{
			this.StartTimer();
		}
	}

	public void OnEntityDestroy()
	{
		if (!this.initialized)
		{
			return;
		}
		GameEntity gameEntity = this.gameEntity;
		gameEntity.OnGrabbed = (Action)Delegate.Remove(gameEntity.OnGrabbed, new Action(this.OnInteractionStarted));
		GameEntity gameEntity2 = this.gameEntity;
		gameEntity2.OnSnapped = (Action)Delegate.Remove(gameEntity2.OnSnapped, new Action(this.OnInteractionStarted));
		GameEntity gameEntity3 = this.gameEntity;
		gameEntity3.OnAttached = (Action)Delegate.Remove(gameEntity3.OnAttached, new Action(this.OnInteractionStarted));
		GameEntity gameEntity4 = this.gameEntity;
		gameEntity4.OnReleased = (Action)Delegate.Remove(gameEntity4.OnReleased, new Action(this.OnInteractionEnded));
		GameEntity gameEntity5 = this.gameEntity;
		gameEntity5.OnUnsnapped = (Action)Delegate.Remove(gameEntity5.OnUnsnapped, new Action(this.OnInteractionEnded));
		GameEntity gameEntity6 = this.gameEntity;
		gameEntity6.OnDetached = (Action)Delegate.Remove(gameEntity6.OnDetached, new Action(this.OnInteractionEnded));
		this.CancelTimer();
	}

	public void OnEntityStateChange(long prevState, long newState)
	{
		this.RestartTimer();
	}

	private void OnDestroy()
	{
		this.CancelDelayedFx();
	}

	private void OnInteractionStarted()
	{
		this.CancelTimer();
	}

	private void OnInteractionEnded()
	{
		if (!this.IsCurrentlyInteracting())
		{
			this.StartTimer();
		}
	}

	public void StartTimer()
	{
		this.CancelDelayedFx();
		this._callGenerationId++;
		int callGenerationId = this._callGenerationId;
		GameEntityDelayedReturn.Options options = this.m_options;
		GTDelayedExec.Add(this, options.delay, (callGenerationId << 2) | 1);
		GTDelayedExec.Add(this, options.delay + options.reappearDelay, (callGenerationId << 2) | 2);
		this._timerRunning = true;
		if (options.disappearSound != null)
		{
			this._delayedDisappearAudioIndex = GTAudioOneShot.PlayDelayed(options.disappearSound, base.transform.parent, base.transform.localPosition, options.delay, options.disappearVolume, 1f);
		}
		else
		{
			this._delayedDisappearAudioIndex = -1;
		}
		if (options.pooledDisappearPrefab != null)
		{
			this._delayedDisappearPoolIndex = ObjectPools.InstantiateDelayed(options.pooledDisappearPrefab, base.transform.parent, base.transform.localPosition, options.delay);
		}
		else
		{
			this._delayedDisappearPoolIndex = -1;
		}
		if (options.beepSound == null || options.beepPhases == null || options.beepPhases.Length == 0)
		{
			return;
		}
		int num = (callGenerationId << 2) | 0;
		for (int i = 0; i < options.beepPhases.Length; i++)
		{
			float interval = options.beepPhases[i].interval;
			if (interval > 0f)
			{
				float num2 = ((i + 1 < options.beepPhases.Length) ? options.beepPhases[i + 1].timeRemaining : 0f);
				float num3 = Mathf.Min(options.beepPhases[i].timeRemaining, options.delay);
				if (num3 > num2)
				{
					float num4 = options.delay - num3;
					float num5 = options.delay - num2;
					for (float num6 = num4; num6 < num5; num6 += interval)
					{
						GTDelayedExec.Add(this, num6, num);
					}
				}
			}
		}
	}

	public void RestartTimer()
	{
		if (!this.IsCurrentlyInteracting())
		{
			this.StartTimer();
		}
	}

	public void CancelTimer()
	{
		if (!this._timerRunning)
		{
			return;
		}
		this._callGenerationId++;
		this._timerRunning = false;
		this.CancelDelayedFx();
		if (!this.gameEntity.gameObject.activeSelf)
		{
			this.gameEntity.gameObject.SetActive(true);
		}
	}

	private void CancelDelayedFx()
	{
		if (this._delayedDisappearAudioIndex >= 0)
		{
			GTAudioOneShot.CancelDelayed(this._delayedDisappearAudioIndex);
			this._delayedDisappearAudioIndex = -1;
		}
		if (this._delayedDisappearPoolIndex >= 0)
		{
			ObjectPools.CancelDelayedInstantiate(this._delayedDisappearPoolIndex);
			this._delayedDisappearPoolIndex = -1;
		}
	}

	void IDelayedExecListener.OnDelayedAction(int contextId)
	{
		if (contextId >> 2 != this._callGenerationId)
		{
			return;
		}
		if (this.gameEntity == null)
		{
			return;
		}
		int num = contextId & 3;
		GameEntityDelayedReturn.Options options = this.m_options;
		switch (num)
		{
		case 0:
			if (this._delayedDisappearAudioIndex >= 0)
			{
				GTAudioOneShot.UpdateDelayed(this._delayedDisappearAudioIndex, base.transform.parent, base.transform.localPosition);
			}
			if (this._delayedDisappearPoolIndex >= 0)
			{
				ObjectPools.UpdateDelayedInstantiate(this._delayedDisappearPoolIndex, base.transform.parent, base.transform.localPosition);
			}
			if (options.beepSound != null)
			{
				GTAudioOneShot.Play(options.beepSound, base.transform.position, options.beepVolume, 1f);
				return;
			}
			break;
		case 1:
			this.Disappear();
			return;
		case 2:
			this.Reappear();
			break;
		default:
			return;
		}
	}

	private bool IsCurrentlyInteracting()
	{
		return this.gameEntity.IsHeld() || this.gameEntity.snappedByActorNumber != -1 || this.gameEntity.attachedToEntityId != GameEntityId.Invalid;
	}

	private void Disappear()
	{
		this.gameEntity.gameObject.SetActive(false);
	}

	private void Reappear()
	{
		this._timerRunning = false;
		if (this.resetTarget != null)
		{
			base.transform.SetPositionAndRotation(this.resetTarget.position, this.resetTarget.rotation);
			base.transform.localScale = this.resetTarget.localScale;
		}
		else
		{
			base.transform.SetPositionAndRotation(this.initialPosition, this.initialRotation);
			base.transform.localScale = this.initialScale;
		}
		Rigidbody componentInParent = base.GetComponentInParent<Rigidbody>(true);
		if (componentInParent != null)
		{
			componentInParent.linearVelocity = Vector3.zero;
			componentInParent.angularVelocity = Vector3.zero;
			componentInParent.isKinematic = this.forceKinematicOnReset || this.initialIsKinematic;
		}
		this.gameEntity.gameObject.SetActive(true);
		Vector3 position = base.transform.position;
		GameEntityDelayedReturn.Options options = this.m_options;
		if (options.reappearSound != null)
		{
			GTAudioOneShot.Play(options.reappearSound, position, options.reappearVolume, 1f);
		}
		if (options.pooledReappearPrefab != null)
		{
			ObjectPools.instance.Instantiate(options.pooledReappearPrefab, position, true);
		}
	}

	public void ReturnNow()
	{
		this.CancelTimer();
		this.Disappear();
		this.Reappear();
	}

	public void SetResetTarget(Transform target)
	{
		this.resetTarget = target;
	}

	internal void Configure(GameEntityDelayedReturn.Options options)
	{
		this.m_options = options;
	}

	private const int k_actionBits = 2;

	private const int k_actionMask = 3;

	private const int k_actionBeep = 0;

	private const int k_actionDisappear = 1;

	private const int k_actionReappear = 2;

	public GameEntity gameEntity;

	[SerializeField]
	private GameEntityDelayedReturn.Options m_options = new GameEntityDelayedReturn.Options
	{
		delay = 30f,
		reappearDelay = 0.5f,
		disappearSound = null,
		disappearVolume = 1f,
		pooledDisappearPrefab = null,
		reappearSound = null,
		reappearVolume = 1f,
		pooledReappearPrefab = null,
		beepSound = null,
		beepVolume = 1f,
		beepPhases = null
	};

	[Tooltip("If set, the entity teleports here instead of its initial position.")]
	public Transform resetTarget;

	[Tooltip("If true, the Rigidbody is forced kinematic after return regardless of its initial state.")]
	public bool forceKinematicOnReset;

	private Vector3 initialPosition;

	private Quaternion initialRotation;

	private Vector3 initialScale;

	private bool initialIsKinematic;

	private bool initialized;

	private int _callGenerationId;

	private int _delayedDisappearAudioIndex = -1;

	private int _delayedDisappearPoolIndex = -1;

	private bool _timerRunning;

	[Serializable]
	public struct Options
	{
		public float delay;

		[Tooltip("Seconds the entity stays hidden between disappear and reappear.")]
		public float reappearDelay;

		public AudioClip disappearSound;

		public float disappearVolume;

		public GameObject pooledDisappearPrefab;

		public AudioClip reappearSound;

		public float reappearVolume;

		public GameObject pooledReappearPrefab;

		public AudioClip beepSound;

		public float beepVolume;

		[Tooltip("Beep phases keyed by seconds remaining. Must be ordered from most to least time remaining.")]
		public GameEntityDelayedReturn.BeepPhase[] beepPhases;
	}

	[Serializable]
	public struct BeepPhase
	{
		[Tooltip("Beeping starts when this many seconds remain.")]
		public float timeRemaining;

		[Tooltip("Seconds between beeps during this phase.")]
		public float interval;
	}
}
