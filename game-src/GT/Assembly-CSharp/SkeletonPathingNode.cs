using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Environment/Skeleton Pathing Node")]
public class SkeletonPathingNode : MonoBehaviour
{
	private void Awake()
	{
		base.gameObject.SetActive(false);
	}

	public bool ejectionPoint;

	public SkeletonPathingNode[] connectedNodes;

	public float distanceToExitNode;
}
