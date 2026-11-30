using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using GorillaTag.Audio;
using UnityEngine;

namespace GorillaTag.Reactions
{
	public class FireManager : ITickSystemPost
	{
		internal static FireManager instance { get; private set; }

		internal static bool hasInstance { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Initialize()
		{
			if (ApplicationQuittingState.IsQuitting || FireManager.hasInstance)
			{
				return;
			}
			FireManager.instance = new FireManager();
			FireManager.hasInstance = true;
			TickSystem<object>.AddPostTickCallback(FireManager.instance);
		}

		internal static void Register(FireInstance f)
		{
			if (ApplicationQuittingState.IsQuitting)
			{
				return;
			}
			if (f == null)
			{
				Debug.LogError("FireManager: You tried to register null!");
				return;
			}
			if (!(f.GetComponentAndSetFieldIfNullElseLogAndDisable<ThermalSourceVolume>(ref f._thermalVolume, "_thermalVolume", "ThermalSourceVolume", "Disabling.", "Register") & f.GetComponentAndSetFieldIfNullElseLogAndDisable<AudioSource>(ref f._loopingAudioSource, "_loopingAudioSource", "AudioSource", "Disabling.", "Register") & f.DisableIfNull(f._extinguishSound.obj, "_extinguishSound", "AudioClip", "Register") & f.DisableIfNull(f._igniteSound.obj, "_igniteSound", "AudioClip", "Register")))
			{
				return;
			}
			int instanceID = f.gameObject.GetInstanceID();
			if (!FireManager._kGObjInstId_to_fire.TryAdd(instanceID, f))
			{
				Debug.LogError("FireManager: \"" + f.name + "\" was attempted to be registered more than once!", f);
				return;
			}
			f._isRegistered = true;
			f._transform = f.transform;
			f._gameObjectId = instanceID;
			f._defaultTemperature = f._thermalVolume.celsius;
			f._timeSinceExtinguished = f._stayExtinguishedDuration;
			f._deathStateDuration = 0f;
		}

		internal static void Unregister(FireInstance f)
		{
			if (ApplicationQuittingState.IsQuitting || !f._isRegistered)
			{
				return;
			}
			f._isRegistered = false;
			int instanceID = f.gameObject.GetInstanceID();
			FireInstance fireInstance;
			if (FireManager._kGObjInstId_to_fire.TryGetValue(instanceID, out fireInstance) && fireInstance == f)
			{
				FireManager._kGObjInstId_to_fire.Remove(instanceID);
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Vector3Int GetSpatialGridPos(Vector3 pos)
		{
			return Vector3Int.FloorToInt(pos / 0.2f);
		}

		private static void ResetFireValues(FireInstance f)
		{
			f._timeSinceExtinguished = Mathf.Min(f._timeSinceExtinguished, f._stayExtinguishedDuration);
			f._timeSinceDyingStart = 0f;
			f._isDespawning = false;
			f._timeAlive = 0f;
			f._thermalVolume.celsius = f._defaultTemperature;
		}

		internal static void SpawnFire(SinglePool pool, Vector3 pos, Vector3 normal, float scale)
		{
			FireManager.SpawnFire(pool, pos, normal, scale, null);
		}

		internal static void SpawnFire(SinglePool pool, Vector3 pos, Vector3 normal, float scale, Quaternion? rotationOverride)
		{
			int num;
			FireInstance fireInstance;
			if (FireManager._fireSpatialGrid.TryGetValue(FireManager.GetSpatialGridPos(pos), out num) && FireManager._kGObjInstId_to_fire.TryGetValue(num, out fireInstance))
			{
				FireManager.ResetFireValues(fireInstance);
				return;
			}
			GameObject gameObject = pool.Instantiate(false);
			Transform transform = gameObject.transform;
			transform.position = pos;
			if (rotationOverride != null)
			{
				transform.rotation = rotationOverride.Value;
			}
			else
			{
				transform.up = normal;
			}
			transform.localScale = Vector3.one * scale;
			gameObject.SetActive(true);
		}

		internal static void OnEnable(FireInstance f)
		{
			if (ApplicationQuittingState.IsQuitting || !f._isRegistered)
			{
				return;
			}
			if (f._despawnOnExtinguish && (ObjectPools.instance == null || !ObjectPools.instance.initialized))
			{
				return;
			}
			FireManager.ResetFireValues(f);
			Vector3 position = f._transform.position;
			FireManager.UpdateSpatialGrid(f, position);
			f._enabledIndex = FireManager._kEnabledReactions.Count;
			FireManager._kEnabledReactions.Add(f);
			if (GTAudioOneShot.isInitialized && Time.realtimeSinceStartup > 10f)
			{
				GTAudioOneShot.Play(f._igniteSound, position, f._igniteSoundVolume, 1f);
			}
			f._hasAudioSlot = FireManager.HasLoopingClip(f) && FireManager._activeAudioSources < 8;
			if (f._hasAudioSlot)
			{
				FireManager._activeAudioSources++;
			}
			f._loopingAudioSource.enabled = f._hasAudioSlot;
		}

		internal static void OnDisable(FireInstance f)
		{
			if (ApplicationQuittingState.IsQuitting)
			{
				return;
			}
			int enabledIndex = f._enabledIndex;
			if (enabledIndex >= 0)
			{
				int num = FireManager._kEnabledReactions.Count - 1;
				FireInstance fireInstance = FireManager._kEnabledReactions[num];
				FireManager._kEnabledReactions[enabledIndex] = fireInstance;
				fireInstance._enabledIndex = enabledIndex;
				FireManager._kEnabledReactions.RemoveAt(num);
				f._enabledIndex = -1;
			}
			if (f._isInSpatialGrid)
			{
				FireManager._fireSpatialGrid.Remove(f._spatialGridPosition);
				f._isInSpatialGrid = false;
			}
			if (f._hasAudioSlot)
			{
				FireManager._activeAudioSources = Mathf.Max(FireManager._activeAudioSources - 1, 0);
				f._hasAudioSlot = false;
				FireManager.GiveFreeAudioSlotToSilentFire();
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static bool HasLoopingClip(FireInstance f)
		{
			return f._loopingAudioSource.clip != null;
		}

		private static void GiveFreeAudioSlotToSilentFire()
		{
			if (FireManager._activeAudioSources >= 8)
			{
				return;
			}
			for (int i = 0; i < FireManager._kEnabledReactions.Count; i++)
			{
				FireInstance fireInstance = FireManager._kEnabledReactions[i];
				if (!fireInstance._hasAudioSlot && !fireInstance._isDespawning && FireManager.HasLoopingClip(fireInstance))
				{
					fireInstance._hasAudioSlot = true;
					FireManager._activeAudioSources++;
					fireInstance._loopingAudioSource.enabled = true;
					return;
				}
			}
		}

		private static void UpdateSpatialGrid(FireInstance f, Vector3 pos)
		{
			Vector3Int spatialGridPos = FireManager.GetSpatialGridPos(pos);
			if (f._isInSpatialGrid)
			{
				if (spatialGridPos == f._spatialGridPosition)
				{
					return;
				}
				FireManager._fireSpatialGrid.Remove(f._spatialGridPosition);
				f._isInSpatialGrid = false;
			}
			f._spatialGridPosition = spatialGridPos;
			f._isInSpatialGrid = FireManager._fireSpatialGrid.TryAdd(spatialGridPos, f._gameObjectId);
		}

		internal static void OnTriggerEnter(FireInstance f, Collider other)
		{
			if (f._isDespawning || ApplicationQuittingState.IsQuitting)
			{
				return;
			}
			if (other.gameObject.layer == 4)
			{
				FireManager.Extinguish(f.gameObject, float.MaxValue);
			}
		}

		internal static bool Extinguish(GameObject gObj, float extinguishAmount)
		{
			if (ApplicationQuittingState.IsQuitting || extinguishAmount <= 0f)
			{
				return false;
			}
			FireInstance fireInstance;
			if (!FireManager._kGObjInstId_to_fire.TryGetValue(gObj.GetInstanceID(), out fireInstance))
			{
				return false;
			}
			if (fireInstance._enabledIndex < 0 || fireInstance._isDespawning)
			{
				return false;
			}
			if (fireInstance._defaultTemperature <= 0f)
			{
				return false;
			}
			float celsius = fireInstance._thermalVolume.celsius;
			if (celsius <= 0f)
			{
				fireInstance._timeSinceExtinguished = 0f;
				return true;
			}
			float num = celsius - extinguishAmount;
			if (num > 0f)
			{
				fireInstance._thermalVolume.celsius = num;
				return true;
			}
			fireInstance._thermalVolume.celsius = 0f;
			fireInstance._timeSinceExtinguished = 0f;
			GTAudioOneShot.Play(fireInstance._extinguishSound, fireInstance._transform.position, fireInstance._extinguishSoundVolume, 1f);
			if (fireInstance._despawnOnExtinguish)
			{
				FireManager.StartDying(fireInstance);
			}
			return true;
		}

		private static void StartDying(FireInstance f)
		{
			f._isDespawning = true;
			f._timeSinceDyingStart = 0f;
			f._dyingStartTemperature = f._thermalVolume.celsius;
		}

		bool ITickSystemPost.PostTickRunning { get; set; }

		void ITickSystemPost.PostTick()
		{
			if (ApplicationQuittingState.IsQuitting)
			{
				return;
			}
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			for (int i = 0; i < FireManager._kEnabledReactions.Count; i++)
			{
				FireManager.TickFire(FireManager._kEnabledReactions[i], unscaledDeltaTime);
			}
			if (FireManager._kFiresToDespawn.Count == 0)
			{
				return;
			}
			for (int j = 0; j < FireManager._kFiresToDespawn.Count; j++)
			{
				ObjectPools.instance.Destroy(FireManager._kFiresToDespawn[j].gameObject);
			}
			FireManager._kFiresToDespawn.Clear();
		}

		private static void TickFire(FireInstance f, float deltaTime)
		{
			FireManager.UpdateSpatialGrid(f, f._transform.position);
			f._timeAlive += deltaTime;
			bool isExtinguished = f.isExtinguished;
			f._timeSinceExtinguished += deltaTime;
			bool isExtinguished2 = f.isExtinguished;
			if (f._isDespawning)
			{
				f._timeSinceDyingStart += deltaTime;
				if (f._timeSinceDyingStart >= f._deathStateDuration)
				{
					FireManager._kFiresToDespawn.Add(f);
				}
			}
			else if (f._despawnOnExtinguish && f._timeAlive > f._maxLifetime)
			{
				FireManager.StartDying(f);
				GTAudioOneShot.Play(f._extinguishSound, f._transform.position, f._extinguishSoundVolume, 1f);
			}
			else if (isExtinguished && !isExtinguished2)
			{
				GTAudioOneShot.Play(f._igniteSound, f._transform.position, f._igniteSoundVolume, 1f);
			}
			float num = f._thermalVolume.celsius;
			if (f._isDespawning)
			{
				num = ((f._deathStateDuration > 0f) ? Mathf.Lerp(f._dyingStartTemperature, 0f, f._timeSinceDyingStart / f._deathStateDuration) : 0f);
			}
			else if (!isExtinguished2 && num < f._defaultTemperature)
			{
				num = Mathf.Min(num + f._reheatSpeed * deltaTime, f._defaultTemperature);
			}
			f._thermalVolume.celsius = num;
			if (f._hasAudioSlot)
			{
				f._loopingAudioSource.volume = ((f._defaultTemperature > 0f) ? (num / f._defaultTemperature) : 1f);
			}
		}

		[OnEnterPlay_Clear]
		private static readonly Dictionary<int, FireInstance> _kGObjInstId_to_fire = new Dictionary<int, FireInstance>(256);

		[OnEnterPlay_Clear]
		private static readonly List<FireInstance> _kEnabledReactions = new List<FireInstance>(256);

		[OnEnterPlay_Clear]
		private static readonly List<FireInstance> _kFiresToDespawn = new List<FireInstance>(256);

		[OnEnterPlay_Clear]
		private static readonly Dictionary<Vector3Int, int> _fireSpatialGrid = new Dictionary<Vector3Int, int>(256);

		private const float _kSpatialGridCellSize = 0.2f;

		private const int _kMaxAudioSources = 8;

		[OnEnterPlay_Set(0)]
		private static int _activeAudioSources;
	}
}
