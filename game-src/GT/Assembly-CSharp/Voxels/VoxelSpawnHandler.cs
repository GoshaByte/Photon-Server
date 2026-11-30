using System;
using UnityEngine;

namespace Voxels
{
	[RequireComponent(typeof(GameEntity))]
	[RequireComponent(typeof(XSceneRefTarget))]
	public class VoxelSpawnHandler : MonoBehaviour, IGameEntityComponent
	{
		private void Reset()
		{
			this.entity = base.GetComponent<GameEntity>();
		}

		private void Awake()
		{
			this.RegisterSpawnables();
		}

		private void OnDisable()
		{
			this.UpdateListeningState();
		}

		private void RegisterSpawnables()
		{
			if (this._spawnablesRegistered)
			{
				return;
			}
			VoxelSpawnHandler.SpawnableSet[] array = this.spawnables;
			for (int i = 0; i < array.Length; i++)
			{
				GameEntityManager.AddToFactory(array[i].prefabs);
			}
			this._spawnablesRegistered = true;
		}

		public void OnEntityInit()
		{
			this._counts = new int[this.materialSet.Materials.Length];
			this.RegisterSpawnables();
			this.entity.manager.OnAuthorityChanged += this.OnAuthorityChanged;
			this.entity.manager.OnZoneActiveChanged += this.OnZoneActiveChanged;
			this.SetIsAuthority(this.entity.IsAuthority());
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
			if (newAuthority == this._managerIsAuthority)
			{
				return;
			}
			this._managerIsAuthority = newAuthority;
			this.UpdateListeningState();
		}

		private void SetZoneActive(bool newActive)
		{
			if (newActive == this._zoneIsActive)
			{
				return;
			}
			this._zoneIsActive = newActive;
			this.UpdateListeningState();
		}

		private void UpdateListeningState()
		{
			bool flag = this._managerIsAuthority && this._zoneIsActive;
			if (flag == this._isListening)
			{
				return;
			}
			if (flag)
			{
				VoxelEvents.OnResourcesMined += this.OnResourcesMined;
			}
			else
			{
				VoxelEvents.OnResourcesMined -= this.OnResourcesMined;
			}
			this._isListening = flag;
		}

		private void OnResourcesMined(VoxelWorld world, Vector3 hitPoint, Vector3 hitNormal, int[] amounts)
		{
			if (world.MaterialSet != this.materialSet)
			{
				return;
			}
			ZoneDef zoneDef = ZoneGraphBSP.Instance.FindZoneAtPoint(hitPoint);
			if (((zoneDef != null) ? zoneDef.zoneId : GTZone.none) != this.entity.manager.zone)
			{
				return;
			}
			for (int i = 0; i < amounts.Length; i++)
			{
				this._counts[i] += amounts[i];
				while (this._counts[i] >= this.spawnables[i].interval)
				{
					this._counts[i] -= this.spawnables[i].interval;
					if (Random.value < this.spawnables[i].chance)
					{
						this.SpawnItem(this.spawnables[i], hitPoint, hitNormal);
					}
				}
			}
		}

		private void SpawnItem(VoxelSpawnHandler.SpawnableSet spawns, Vector3 hitPoint, Vector3 hitNormal)
		{
			GameEntity gameEntity = spawns.prefabs[Random.Range(0, spawns.prefabs.Length)];
			Quaternion quaternion = Quaternion.LookRotation(hitNormal) * Quaternion.Euler(0f, (float)Random.Range(0, 360), 0f);
			GameEntityId gameEntityId = this.entity.manager.RequestCreateItem(gameEntity.name.GetStaticHash(), hitPoint - hitNormal * 0.1f, quaternion, 0L);
			GameEntity gameEntity2 = this.entity.manager.GetGameEntity(gameEntityId);
			if (gameEntity2)
			{
				Rigidbody component = gameEntity2.GetComponent<Rigidbody>();
				component.linearVelocity = hitNormal * 3f;
				component.angularVelocity = Random.insideUnitSphere * 32f;
				gameEntity2.PlayThrowFx();
			}
		}

		[SerializeField]
		private GameEntity entity;

		[SerializeField]
		private VoxelMaterialSet materialSet;

		[SerializeField]
		private VoxelSpawnHandler.SpawnableSet[] spawnables;

		private bool _managerIsAuthority;

		private bool _zoneIsActive;

		private bool _isListening;

		private int[] _counts;

		private bool _spawnablesRegistered;

		[Serializable]
		private class SpawnableSet
		{
			public int interval = 100;

			public float chance = 0.1f;

			public GameEntity[] prefabs;
		}
	}
}
