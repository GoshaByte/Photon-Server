using System;
using UnityEngine;

public class ForceRecalculateBounds : MonoBehaviourTick
{
	private void Awake()
	{
		this.skinnedMesh = base.GetComponentInChildren<SkinnedMeshRenderer>();
		this.bounds = Vector3.one * 1000f;
		this.mainCamera = Camera.main.transform;
	}

	public override void Tick()
	{
		if (this.skinnedMesh == null)
		{
			return;
		}
		if (this.mainCamera == null)
		{
			this.mainCamera = Camera.main.transform;
			return;
		}
		this.skinnedMesh.bounds = new Bounds(this.mainCamera.position, this.bounds);
	}

	private SkinnedMeshRenderer skinnedMesh;

	private Transform mainCamera;

	private Vector3 bounds;
}
