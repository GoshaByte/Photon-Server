using System;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(GameEntity))]
[RequireComponent(typeof(XSceneRefTarget))]
[RequireComponent(typeof(Rigidbody))]
[AddComponentMenu("GorillaTag/Game Entity/Spawnable Entity Deposit")]
public class SpawnableEntityDeposit : MonoBehaviour, IGameEntityComponent
{
	protected virtual void Reset()
	{
		this.entity = base.GetComponent<GameEntity>();
		this.entity.pickupable = false;
		this.fx = base.GetComponentInChildren<ParticleSystem>();
		if (this.fx)
		{
			this.fx.gameObject.SetActive(false);
		}
		Rigidbody component = base.GetComponent<Rigidbody>();
		component.useGravity = false;
		component.isKinematic = true;
		base.gameObject.layer = LayerMask.NameToLayer("Gorilla Trigger");
	}

	protected virtual void OnEnable()
	{
		RoomSystem.LeftRoomEvent += new Action(this.OnLeftRoom);
	}

	protected virtual void OnDisable()
	{
		RoomSystem.LeftRoomEvent -= new Action(this.OnLeftRoom);
	}

	private void OnLeftRoom()
	{
		this.entity.SetState(0L);
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!this.entity.IsAuthority())
		{
			return;
		}
		SpawnableEntity componentInParent = other.GetComponentInParent<SpawnableEntity>();
		if (componentInParent == null)
		{
			return;
		}
		if (!string.IsNullOrEmpty(this.acceptedType) && !componentInParent.type.StartsWith(this.acceptedType))
		{
			return;
		}
		this.entity.manager.RequestDestroyItem(componentInParent.entity.id);
		this.entity.RequestState(this.entity.GetState() + 1L);
	}

	public virtual void OnEntityInit()
	{
		this.OnEntityStateChange(this.entity.GetState(), this.entity.GetState());
	}

	public virtual void OnEntityDestroy()
	{
	}

	public virtual void OnEntityStateChange(long prevState, long newState)
	{
		if (newState > prevState && newState > 0L)
		{
			if (this.fx)
			{
				this.fx.gameObject.SetActive(true);
			}
			UnityEvent onCountIncrement = this.OnCountIncrement;
			if (onCountIncrement != null)
			{
				onCountIncrement.Invoke();
			}
		}
		UnityEvent<int> onCountChange = this.OnCountChange;
		if (onCountChange == null)
		{
			return;
		}
		onCountChange.Invoke((int)newState);
	}

	[SerializeField]
	protected GameEntity entity;

	[Tooltip("Only SpawnableEntities with a type starting with this value will be accepted.  If this is empty, any SpawnableEntity will be accepted.")]
	[SerializeField]
	private string acceptedType;

	[SerializeField]
	private ParticleSystem fx;

	[Tooltip("This event will trigger any time the count goes up.")]
	[SerializeField]
	private UnityEvent OnCountIncrement;

	[Tooltip("This event will trigger any time the count changes.  Number passed is the new count.")]
	[SerializeField]
	private UnityEvent<int> OnCountChange;
}
