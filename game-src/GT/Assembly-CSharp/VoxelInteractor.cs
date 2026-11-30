using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Voxels;

public class VoxelInteractor : MonoBehaviour
{
	private void OnDisable()
	{
		this.StopOngoingAction();
	}

	public void StartOngoingAction()
	{
		if (this._active)
		{
			return;
		}
		if (this._actionRoutine != null)
		{
			base.StopCoroutine(this._actionRoutine);
		}
		this._active = true;
		this._actionRoutine = base.StartCoroutine(this.DoContinuousAction());
	}

	public void StopOngoingAction()
	{
		if (this._actionRoutine != null)
		{
			base.StopCoroutine(this._actionRoutine);
			this._actionRoutine = null;
		}
		this._active = false;
	}

	public void PerformAction()
	{
		if (Time.time < this._nextActionTime)
		{
			return;
		}
		RaycastHit raycastHit;
		if (Physics.Linecast(base.transform.position, base.transform.position + base.transform.forward * this.rayLength, out raycastHit, this.layerMask, QueryTriggerInteraction.Ignore))
		{
			ChunkComponent component = raycastHit.collider.GetComponent<ChunkComponent>();
			if (component)
			{
				component.World.Mine(raycastHit, this.action);
			}
		}
		this._nextActionTime = Time.time + this.cooldown;
	}

	public void PerformActionOmnidirectional()
	{
		if (Time.time < this._nextActionTime)
		{
			return;
		}
		if (VoxelInteractor._hitWorlds == null)
		{
			VoxelInteractor._hitWorlds = new List<VoxelWorld>();
		}
		if (VoxelInteractor._hitColliders == null)
		{
			VoxelInteractor._hitColliders = new Collider[20];
		}
		VoxelInteractor._hitWorlds.Clear();
		int num = Physics.OverlapSphereNonAlloc(base.transform.position, this.action.radius, VoxelInteractor._hitColliders, this.layerMask);
		if (num == VoxelInteractor._hitColliders.Length)
		{
			Array.Resize<Collider>(ref VoxelInteractor._hitColliders, VoxelInteractor._hitColliders.Length * 2);
		}
		for (int i = 0; i < num; i++)
		{
			ChunkComponent chunkComponent;
			if (VoxelInteractor._hitColliders[i].TryGetComponent<ChunkComponent>(out chunkComponent) && !VoxelInteractor._hitWorlds.Contains(chunkComponent.World))
			{
				VoxelInteractor._hitWorlds.Add(chunkComponent.World);
				chunkComponent.World.PerformAction(base.transform.position, this.action);
			}
		}
		this._nextActionTime = Time.time + this.cooldown;
	}

	private IEnumerator DoContinuousAction()
	{
		while (this._active)
		{
			while (Time.time < this._nextActionTime)
			{
				yield return null;
			}
			if (this._active)
			{
				this.PerformAction();
			}
		}
		this._actionRoutine = null;
		yield break;
	}

	public bool ApplyVoxelAction(Collision collision)
	{
		ChunkComponent component = collision.gameObject.GetComponent<ChunkComponent>();
		if (component)
		{
			component.World.Mine(collision, this.action);
		}
		return component;
	}

	public bool ApplyVoxelAction(RaycastHit hit)
	{
		ChunkComponent component = hit.collider.GetComponent<ChunkComponent>();
		if (component)
		{
			component.World.Mine(hit, this.action);
		}
		return component;
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.green;
		Vector3 vector = base.transform.position + base.transform.forward * this.rayLength;
		Gizmos.DrawLine(base.transform.position, vector);
		Gizmos.DrawWireSphere(base.transform.position, 0.01f);
		Gizmos.DrawWireSphere(vector, 0.01f);
	}

	[SerializeField]
	private LayerMask layerMask = 1;

	[SerializeField]
	private float rayLength = 0.1f;

	[SerializeField]
	[Range(0.25f, 2f)]
	private float cooldown = 0.25f;

	[SerializeField]
	private VoxelAction action = new VoxelAction
	{
		strength = 0.5f,
		radius = 0.5f,
		operation = OperationType.Subtract
	};

	private bool _active;

	private Coroutine _actionRoutine;

	private float _nextActionTime;

	[OnEnterPlay_SetNull]
	private static List<VoxelWorld> _hitWorlds;

	[OnEnterPlay_SetNull]
	private static Collider[] _hitColliders;
}
