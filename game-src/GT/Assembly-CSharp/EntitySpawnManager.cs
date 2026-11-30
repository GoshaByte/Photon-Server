using System;
using UnityEngine;

[RequireComponent(typeof(GameEntity))]
[RequireComponent(typeof(XSceneRefTarget))]
[AddComponentMenu("GorillaTag/Game Entity/Entity Spawn Manager")]
public class EntitySpawnManager : MonoBehaviour, IGameEntityComponent
{
	public bool CanSpawn
	{
		get
		{
			return this._managerIsAuthority && this._zoneIsActive;
		}
	}

	private void Reset()
	{
		this.entity = base.GetComponent<GameEntity>();
	}

	private void Awake()
	{
		this._spawners = base.GetComponentsInChildren<EntitySpawner>(true);
		this.RegisterSpawnables();
	}

	private void RegisterSpawnables()
	{
		foreach (EntitySpawner entitySpawner in this._spawners)
		{
			if (entitySpawner && entitySpawner.Spawnables != null)
			{
				GameEntityManager.AddToFactory(entitySpawner.Spawnables);
			}
		}
	}

	public SpawnableEntity SpawnEntity(SpawnableEntity[] spawns, Vector3 position, Quaternion rotation)
	{
		if (!this.CanSpawn)
		{
			return null;
		}
		if (spawns == null || spawns.Length == 0)
		{
			return null;
		}
		SpawnableEntity spawnableEntity = spawns[Random.Range(0, spawns.Length)];
		if (!spawnableEntity)
		{
			return null;
		}
		GameEntityId gameEntityId = this.entity.manager.RequestCreateItem(spawnableEntity.name.GetStaticHash(), position, rotation, 0L);
		GameEntity gameEntity = this.entity.manager.GetGameEntity(gameEntityId);
		if (gameEntity == null)
		{
			return null;
		}
		return gameEntity.GetComponent<SpawnableEntity>();
	}

	public SpawnableEntity SpawnEntity(SpawnableEntity prefab, Vector3 position, Quaternion rotation)
	{
		if (!this.CanSpawn)
		{
			return null;
		}
		if (!prefab)
		{
			return null;
		}
		GameEntityId gameEntityId = this.entity.manager.RequestCreateItem(prefab.name.GetStaticHash(), position, rotation, 0L);
		GameEntity gameEntity = this.entity.manager.GetGameEntity(gameEntityId);
		if (gameEntity == null)
		{
			return null;
		}
		return gameEntity.GetComponent<SpawnableEntity>();
	}

	public void OnEntityInit()
	{
		this.RegisterSpawnables();
		this.entity.manager.OnAuthorityChanged += this.OnAuthorityChanged;
		this.entity.manager.OnZoneActiveChanged += this.OnZoneActiveChanged;
		this.SetIsAuthority(this.entity.manager.IsAuthority());
		this.SetZoneActive(this.entity.manager.IsZoneActive());
	}

	public void OnEntityDestroy()
	{
		this.entity.manager.OnAuthorityChanged -= this.OnAuthorityChanged;
		this.entity.manager.OnZoneActiveChanged -= this.OnZoneActiveChanged;
	}

	public void OnEntityStateChange(long prevState, long newState)
	{
	}

	private void OnAuthorityChanged(NetPlayer fromPlayer, NetPlayer toPlayer)
	{
		this.SetIsAuthority(toPlayer != null && toPlayer.IsLocal);
	}

	private void OnZoneActiveChanged(bool zoneActive)
	{
		this.SetZoneActive(zoneActive);
	}

	private void SetIsAuthority(bool newAuthority)
	{
		this._managerIsAuthority = newAuthority;
	}

	private void SetZoneActive(bool newActive)
	{
		this._zoneIsActive = newActive;
	}

	[SerializeField]
	private GameEntity entity;

	private EntitySpawner[] _spawners;

	private bool _managerIsAuthority;

	private bool _zoneIsActive;
}
