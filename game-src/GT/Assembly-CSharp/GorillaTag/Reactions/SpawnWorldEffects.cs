using System;
using GorillaExtensions;
using GorillaNetworking;
using UnityEngine;

namespace GorillaTag.Reactions
{
	public class SpawnWorldEffects : MonoBehaviour
	{
		protected void OnEnable()
		{
			if (GorillaComputer.instance == null)
			{
				Debug.LogError("SpawnWorldEffects: Disabling because GorillaComputer not found! Hierarchy path: " + base.transform.GetPath(), this);
				base.enabled = false;
				return;
			}
			if (this._prefabToSpawn != null && !this._isPrefabInPool)
			{
				if (ObjectPools.instance == null)
				{
					Debug.LogError("SpawnWorldEffects: Disabling because ObjectPools not found! Hierarchy path: " + base.transform.GetPath(), this);
					base.enabled = false;
					return;
				}
				if (this._prefabToSpawn.CompareTag("Untagged"))
				{
					Debug.LogError("SpawnWorldEffects: Disabling because Spawn Prefab has no tag! Hierarchy path: " + base.transform.GetPath(), this);
					base.enabled = false;
					return;
				}
				this._isPrefabInPool = ObjectPools.instance.DoesPoolExist(this._prefabToSpawn);
				if (!this._isPrefabInPool)
				{
					Debug.LogError("SpawnWorldEffects: Disabling because Spawn Prefab not in pool! Hierarchy path: " + base.transform.GetPath(), this);
					base.enabled = false;
					return;
				}
				this.TryGetPool();
			}
			this._hasPrefabToSpawn = this._prefabToSpawn != null && this._isPrefabInPool;
		}

		private bool TryGetPool()
		{
			if (this._pool == null && ObjectPools.instance != null && ObjectPools.instance.initialized)
			{
				this._pool = ObjectPools.instance.GetPoolByObjectType(this._prefabToSpawn);
			}
			return this._pool != null;
		}

		public void RequestSpawn(Vector3 worldPosition)
		{
			this.RequestSpawn(worldPosition, Vector3.up);
		}

		public void RequestSpawn(Vector3 worldPosition, Vector3 normal)
		{
			if (this._maxParticleHitReactionRate < 1E-05f || !FireManager.hasInstance)
			{
				return;
			}
			double num = GTTime.TimeAsDouble();
			if ((float)(num - this._lastCollisionTime) < 1f / this._maxParticleHitReactionRate)
			{
				return;
			}
			if (this._hasPrefabToSpawn && this.TryGetPool() && this._pool.GetInactiveCount() > 0)
			{
				Vector3 vector = normal;
				if (this._requireSurfaceLayer || this._useNormalOrientation)
				{
					Vector3 vector2;
					bool flag = this.TryGetSurfaceNormal(worldPosition, normal, out vector2);
					if (this._requireSurfaceLayer && !flag)
					{
						return;
					}
					if (this._useNormalOrientation)
					{
						vector = vector2;
					}
				}
				Quaternion? quaternion = null;
				if (this._forwardOrientationSource != null)
				{
					Vector3 vector3 = Vector3.ProjectOnPlane(SpawnWorldEffects.GetAxisVector(this._forwardOrientationSource, this._forwardSourceAxis), vector);
					if (vector3.sqrMagnitude < 0.0001f)
					{
						vector3 = Vector3.ProjectOnPlane((Mathf.Abs(vector.y) < 0.99f) ? Vector3.up : Vector3.right, vector);
					}
					quaternion = new Quaternion?(Quaternion.LookRotation(vector3.normalized, vector));
				}
				FireManager.SpawnFire(this._pool, worldPosition, vector, base.transform.lossyScale.x, quaternion);
			}
			this._lastCollisionTime = num;
		}

		private static Vector3 GetAxisVector(Transform source, SpawnWorldEffects.TransformAxis axis)
		{
			Vector3 vector;
			switch (axis)
			{
			case SpawnWorldEffects.TransformAxis.Forward:
				vector = source.forward;
				break;
			case SpawnWorldEffects.TransformAxis.Back:
				vector = -source.forward;
				break;
			case SpawnWorldEffects.TransformAxis.Right:
				vector = source.right;
				break;
			case SpawnWorldEffects.TransformAxis.Left:
				vector = -source.right;
				break;
			case SpawnWorldEffects.TransformAxis.Up:
				vector = source.up;
				break;
			case SpawnWorldEffects.TransformAxis.Down:
				vector = -source.up;
				break;
			default:
				vector = source.forward;
				break;
			}
			return vector;
		}

		private bool TryGetSurfaceNormal(Vector3 worldPosition, Vector3 hitNormal, out Vector3 surfaceNormal)
		{
			Vector3 vector2;
			if (this._raycastDirectionSource != null)
			{
				Vector3 vector = this._raycastDirectionSource.forward;
				if (this._raycastDirectionUseNegativeForward)
				{
					vector = -vector;
				}
				vector2 = ((vector.sqrMagnitude > 1E-06f) ? vector.normalized : Vector3.down);
			}
			else
			{
				vector2 = -((hitNormal.sqrMagnitude > 1E-06f) ? hitNormal.normalized : Vector3.up);
			}
			Vector3 vector3 = worldPosition + -vector2 * 0.05f;
			Vector3 vector4 = vector2;
			RaycastHit raycastHit;
			if (Physics.Raycast(vector3, vector4, out raycastHit, this._normalRaycastDistance + 0.05f, this._normalRaycastLayers, QueryTriggerInteraction.Ignore))
			{
				surfaceNormal = raycastHit.normal;
				return true;
			}
			surfaceNormal = hitNormal;
			return false;
		}

		[Tooltip("The defaults are numbers for the flamethrower hair dryer.")]
		private readonly float _maxParticleHitReactionRate = 2f;

		[Tooltip("Must be in the global object pool and have a tag.")]
		[SerializeField]
		private GameObject _prefabToSpawn;

		[Tooltip("When enabled, a short raycast is fired from the spawn position to find the exact surface normal. The spawned object's Up vector will be aligned to that normal instead of world Up.")]
		[SerializeField]
		private bool _useNormalOrientation;

		[Tooltip("When enabled, the spawn only happens if the surface raycast hits a collider on Normal Raycast Layers. If the raycast misses (surface not on an allowed layer, or out of range), the effect is not spawned. Independent of Use Normal Orientation.")]
		[SerializeField]
		private bool _requireSurfaceLayer;

		[SerializeField]
		private float _normalRaycastDistance = 0.3f;

		[SerializeField]
		private LayerMask _normalRaycastLayers = 134218241;

		[Header("Raycast Direction Override")]
		[Tooltip("Optional. When assigned, the raycast used for normal-orientation will shoot along this transform's forward axis instead of along the incoming hit normal.")]
		[SerializeField]
		private Transform _raycastDirectionSource;

		[Tooltip("If true, uses -forward instead of forward from Raycast Direction Source.")]
		[SerializeField]
		private bool _raycastDirectionUseNegativeForward;

		[Header("Forward Orientation")]
		[Tooltip("Optional. When assigned, the spawned object's forward vector will be aligned to the chosen axis of this transform, projected onto the spawn surface.")]
		[SerializeField]
		private Transform _forwardOrientationSource;

		[Tooltip("Which local axis of the Forward Orientation Source to use as the spawned object's forward.")]
		[SerializeField]
		private SpawnWorldEffects.TransformAxis _forwardSourceAxis;

		private bool _hasPrefabToSpawn;

		private bool _isPrefabInPool;

		private double _lastCollisionTime;

		private SinglePool _pool;

		private enum TransformAxis
		{
			Forward,
			Back,
			Right,
			Left,
			Up,
			Down
		}
	}
}
