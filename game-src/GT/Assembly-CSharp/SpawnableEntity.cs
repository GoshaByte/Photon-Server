using System;
using UnityEngine;

[RequireComponent(typeof(GameEntity))]
[AddComponentMenu("GorillaTag/Game Entity/Spawnable Entity")]
public class SpawnableEntity : MonoBehaviour, IGorillaSliceableSimple
{
	public void SetSpawner(EntitySpawner spawner)
	{
		this._spawner = spawner;
	}

	private void Reset()
	{
		this.entity = base.GetComponent<GameEntity>();
	}

	private void Start()
	{
		if (this.entity == null)
		{
			this.entity = base.GetComponent<GameEntity>();
		}
		if (this.lifespan > 0f)
		{
			if (this.entity != null)
			{
				GameEntity gameEntity = this.entity;
				gameEntity.OnGrabbed = (Action)Delegate.Combine(gameEntity.OnGrabbed, new Action(this.OnGrabbed));
				GameEntity gameEntity2 = this.entity;
				gameEntity2.OnReleased = (Action)Delegate.Combine(gameEntity2.OnReleased, new Action(this.OnReleased));
			}
			this.StartCountdown();
		}
	}

	private void OnDestroy()
	{
		if (ApplicationQuittingState.IsQuitting)
		{
			return;
		}
		if (this.lifespan > 0f)
		{
			if (this.entity != null)
			{
				GameEntity gameEntity = this.entity;
				gameEntity.OnGrabbed = (Action)Delegate.Remove(gameEntity.OnGrabbed, new Action(this.OnGrabbed));
				GameEntity gameEntity2 = this.entity;
				gameEntity2.OnReleased = (Action)Delegate.Remove(gameEntity2.OnReleased, new Action(this.OnReleased));
			}
			this.StopCountdown();
		}
		if (this._spawner != null)
		{
			this._spawner.Unregister(this);
		}
	}

	private void OnGrabbed()
	{
		this._held = true;
	}

	private void OnReleased()
	{
		this._expireTime = Time.time + this.lifespan;
		this._held = false;
	}

	private void StartCountdown()
	{
		this._expireTime = Time.time + this.lifespan;
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
	}

	private void StopCountdown()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.LateUpdate);
	}

	public void SliceUpdate()
	{
		if (this._held || !this.entity.IsAuthority())
		{
			return;
		}
		if (Time.time >= this._expireTime)
		{
			this.entity.manager.RequestDestroyItem(this.entity.id);
		}
	}

	public GameEntity entity;

	[Tooltip("Lifespan in seconds.  If zero, object will not expire.")]
	public float lifespan = 300f;

	public string type;

	private float _expireTime;

	private bool _held;

	private EntitySpawner _spawner;
}
