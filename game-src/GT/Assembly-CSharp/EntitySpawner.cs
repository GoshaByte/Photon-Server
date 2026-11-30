using System;
using System.Collections.Generic;
using UnityEngine;

[AddComponentMenu("GorillaTag/Game Entity/Entity Spawner")]
public class EntitySpawner : MonoBehaviour, IGorillaSliceableSimple
{
	public SpawnableEntity[] Spawnables
	{
		get
		{
			return this.spawnables;
		}
	}

	public bool IsSpawning
	{
		get
		{
			return this._isSpawning;
		}
	}

	public bool IsFull
	{
		get
		{
			return this.maxSpawns > 0 && this._spawns.Count >= this.maxSpawns;
		}
	}

	private bool MissingManager()
	{
		return !base.GetComponentInParent<EntitySpawnManager>(true);
	}

	private void Awake()
	{
		this._manager = base.GetComponentInParent<EntitySpawnManager>(true);
		if (!this._manager)
		{
			Debug.LogError(base.name + ": EntitySpawner requires an EntitySpawnManager on a parent object", this);
		}
	}

	private void OnEnable()
	{
		if (this.startSpawningOnEnable)
		{
			this.StartSpawning();
		}
	}

	private void OnDisable()
	{
		if (ApplicationQuittingState.IsQuitting)
		{
			return;
		}
		this.StopSpawning();
		if (this.destroySpawnsOnDisable)
		{
			this.DestroyAllSpawns();
		}
	}

	public void SpawnEntity()
	{
		if (!this._manager || !this._manager.CanSpawn || this.spawnables.Length == 0)
		{
			return;
		}
		SpawnableEntity spawnableEntity = this.spawnables[Random.Range(0, this.spawnables.Length)];
		Vector3 vector = base.transform.TransformPoint(new Vector3(Random.Range(-this.spawnArea.x / 2f, this.spawnArea.x / 2f), Random.Range(-this.spawnArea.y / 2f, this.spawnArea.y / 2f), Random.Range(-this.spawnArea.z / 2f, this.spawnArea.z / 2f)));
		Quaternion quaternion = (this.randomizeRotation ? Quaternion.Euler((float)Random.Range(0, 360), (float)Random.Range(0, 360), (float)Random.Range(0, 360)) : base.transform.rotation);
		SpawnableEntity spawnableEntity2 = this._manager.SpawnEntity(spawnableEntity, vector, quaternion);
		if (spawnableEntity2)
		{
			this._spawns.Add(spawnableEntity2);
			spawnableEntity2.SetSpawner(this);
		}
	}

	public void StartSpawning()
	{
		if (this._isSpawning)
		{
			return;
		}
		this._isSpawning = true;
		this._lastSliceTime = Time.time;
		this._spawnAccumulator = 0f;
		GorillaSlicerSimpleManager.RegisterSliceable(this);
	}

	public void StopSpawning()
	{
		if (!this._isSpawning)
		{
			return;
		}
		this._isSpawning = false;
		GorillaSlicerSimpleManager.UnregisterSliceable(this);
	}

	public void DestroyAllSpawns()
	{
		foreach (SpawnableEntity spawnableEntity in this._spawns)
		{
			if (spawnableEntity)
			{
				spawnableEntity.entity.manager.RequestDestroyItem(spawnableEntity.entity.id);
			}
		}
	}

	public void SliceUpdate()
	{
		float time = Time.time;
		this._spawnAccumulator += (time - this._lastSliceTime) * this.spawnRate;
		this._lastSliceTime = time;
		while (this._spawnAccumulator >= 1f)
		{
			this._spawns.RemoveAll((SpawnableEntity s) => !s);
			if (this.IsFull)
			{
				this._spawnAccumulator = 0f;
				if (this.stopWhenFull)
				{
					this.StopSpawning();
				}
				return;
			}
			this._spawnAccumulator -= 1f;
			this.SpawnEntity();
		}
	}

	public void Unregister(SpawnableEntity spawn)
	{
		if (!spawn)
		{
			return;
		}
		this._spawns.Remove(spawn);
	}

	private void OnDrawGizmos()
	{
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Gizmos.DrawWireCube(Vector3.zero, this.spawnArea);
		Gizmos.matrix = Matrix4x4.identity;
	}

	[SerializeField]
	private SpawnableEntity[] spawnables;

	[SerializeField]
	private Vector3 spawnArea;

	[SerializeField]
	private bool randomizeRotation;

	[Tooltip("Number of entities spawned per second while spawning")]
	[SerializeField]
	private float spawnRate = 1f;

	[Tooltip("Maximum number of live spawns. 0 = no limit")]
	[SerializeField]
	private int maxSpawns = 5;

	[Tooltip("If true, spawning stops once maxSpawns is reached. If false, spawning pauses until there is room again")]
	[SerializeField]
	private bool stopWhenFull = true;

	[Tooltip("If true, will start spawning immediately")]
	[SerializeField]
	private bool startSpawningOnEnable;

	[Tooltip("If true, will destroy all spawned objects on disable")]
	[SerializeField]
	private bool destroySpawnsOnDisable;

	private EntitySpawnManager _manager;

	private List<SpawnableEntity> _spawns = new List<SpawnableEntity>();

	private bool _isSpawning;

	private float _lastSliceTime;

	private float _spawnAccumulator;
}
