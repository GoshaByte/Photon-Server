using System;
using GorillaTag.Reactions;
using UnityEngine;

namespace Cosmetics
{
	public class RaycastLineRenderer : MonoBehaviour, ITickSystemPost
	{
		public bool PostTickRunning { get; set; }

		private void Awake()
		{
			if (this.lineRenderer == null)
			{
				this.lineRenderer = base.GetComponentInChildren<LineRenderer>();
			}
			if (this.lineRenderer != null)
			{
				this.lineRenderer.useWorldSpace = true;
			}
		}

		private void OnDisable()
		{
			this.DisableLine();
		}

		public void EnableLine()
		{
			if (this.lineRenderer != null)
			{
				this.lineRenderer.enabled = true;
			}
			TickSystem<object>.AddPostTickCallback(this);
		}

		public void DisableLine()
		{
			TickSystem<object>.RemovePostTickCallback(this);
			if (this.lineRenderer != null)
			{
				this.lineRenderer.enabled = false;
			}
			if (this.impactFx != null)
			{
				this.impactFx.SetActive(false);
			}
		}

		public void PostTick()
		{
			this.UpdateLine();
		}

		private void UpdateLine()
		{
			if (this.origin == null || this.lineRenderer == null)
			{
				return;
			}
			Vector3 position = this.origin.position;
			Vector3 rayDirection = this.GetRayDirection();
			bool flag = Physics.Raycast(position, rayDirection, out this.hit, this.maxDistance, this.hitLayers, QueryTriggerInteraction.Ignore);
			bool flag2 = Physics.Raycast(position, rayDirection, out this.impactHit, this.maxDistance, this.impactLayers, QueryTriggerInteraction.Ignore);
			Vector3 vector = (flag ? this.hit.point : (position + rayDirection * this.maxDistance));
			this.lineRenderer.positionCount = 2;
			this.lineRenderer.SetPosition(0, position);
			this.lineRenderer.SetPosition(1, vector);
			if (flag && this.surfaceEffectSpawner != null)
			{
				this.surfaceEffectSpawner.RequestSpawn(this.hit.point, this.hit.normal);
			}
			if (this.impactFx == null)
			{
				return;
			}
			if (flag2)
			{
				this.impactFx.transform.position = this.impactHit.point;
				if (this.orientImpactToSurface)
				{
					this.impactFx.transform.up = this.impactHit.normal;
				}
				if (!this.impactFx.activeSelf)
				{
					this.impactFx.SetActive(true);
					return;
				}
			}
			else if (this.impactFx.activeSelf)
			{
				this.impactFx.SetActive(false);
			}
		}

		private Vector3 GetRayDirection()
		{
			if (this.directionSpace == RaycastLineRenderer.DirectionSpace.World)
			{
				switch (this.directionAxis)
				{
				case RaycastLineRenderer.CastAxis.Forward:
					return Vector3.forward;
				case RaycastLineRenderer.CastAxis.Back:
					return Vector3.back;
				case RaycastLineRenderer.CastAxis.Right:
					return Vector3.right;
				case RaycastLineRenderer.CastAxis.Left:
					return Vector3.left;
				case RaycastLineRenderer.CastAxis.Up:
					return Vector3.up;
				case RaycastLineRenderer.CastAxis.Down:
					return Vector3.down;
				default:
					return Vector3.forward;
				}
			}
			else
			{
				switch (this.directionAxis)
				{
				case RaycastLineRenderer.CastAxis.Forward:
					return this.origin.forward;
				case RaycastLineRenderer.CastAxis.Back:
					return -this.origin.forward;
				case RaycastLineRenderer.CastAxis.Right:
					return this.origin.right;
				case RaycastLineRenderer.CastAxis.Left:
					return -this.origin.right;
				case RaycastLineRenderer.CastAxis.Up:
					return this.origin.up;
				case RaycastLineRenderer.CastAxis.Down:
					return -this.origin.up;
				default:
					return this.origin.forward;
				}
			}
		}

		[Tooltip("Origin of the line. The ray is cast from this transform's position.")]
		[SerializeField]
		private Transform origin;

		[SerializeField]
		private RaycastLineRenderer.DirectionSpace directionSpace;

		[SerializeField]
		private RaycastLineRenderer.CastAxis directionAxis;

		[Tooltip("Maximum length of the line in meters")]
		[SerializeField]
		private float maxDistance = 10f;

		[SerializeField]
		private LayerMask hitLayers = 134218241;

		[Tooltip("Line renderer drawn between the origin and the hit point")]
		[SerializeField]
		private LineRenderer lineRenderer;

		[Tooltip("Object placed at the point of contact.\nThis must already live in the prefab")]
		[SerializeField]
		private GameObject impactFx;

		[SerializeField]
		private LayerMask impactLayers = 134218241;

		[Tooltip("Align the impact FX up (y+) axis to the surface normal at the hit point.")]
		[SerializeField]
		private bool orientImpactToSurface = true;

		[Tooltip("Needs to be in the object pool system")]
		[SerializeField]
		private SpawnWorldEffects surfaceEffectSpawner;

		private RaycastHit hit;

		private RaycastHit impactHit;

		private enum DirectionSpace
		{
			Local,
			World
		}

		private enum CastAxis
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
