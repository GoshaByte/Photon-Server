using System;
using GorillaTagScripts.VirtualStumpCustomMaps;
using UnityEngine;

[RequireComponent(typeof(TeleportNode))]
[AddComponentMenu("GorillaTag/Virtual Stump/Stump Return Router")]
public class StumpReturnRouter : MonoBehaviour
{
	private void Awake()
	{
		this.node = base.GetComponent<TeleportNode>();
	}

	private void Update()
	{
		VirtualStumpActivateMode currentActivateMode = CustomMapManager.CurrentActivateMode;
		if (this.hasApplied && currentActivateMode == this.appliedMode)
		{
			return;
		}
		Transform transform;
		if (!this.GetDestination(currentActivateMode).TryResolve<Transform>(out transform))
		{
			return;
		}
		this.appliedMode = currentActivateMode;
		this.hasApplied = true;
		if (transform == null)
		{
			Debug.LogWarning(string.Format("[StumpReturnRouter] No return destination assigned for mode {0}; the ", currentActivateMode) + "return node will fall back to its serialized teleportToRef.", this);
		}
		Debug.LogWarning(string.Format("[StumpReturnRouter] on node '{0}': mode={1} -> destination=", this.node.gameObject.name, currentActivateMode) + ((transform != null) ? transform.name : "NULL"));
		this.node.SetDestinationOverride(transform);
	}

	public void OnReturnedToHallway()
	{
		CustomMapManager.ExitVStump();
	}

	private XSceneRef GetDestination(VirtualStumpActivateMode mode)
	{
		if (mode == VirtualStumpActivateMode.FeatureA)
		{
			return this.featureADestination;
		}
		if (mode != VirtualStumpActivateMode.FeatureB)
		{
			return this.customDestination;
		}
		return this.featureBDestination;
	}

	[Tooltip("Where the return node drops the player back into the Custom hallway.")]
	[SerializeField]
	private XSceneRef customDestination;

	[Tooltip("Where the return node drops the player back into the Feature A hallway.")]
	[SerializeField]
	private XSceneRef featureADestination;

	[Tooltip("Where the return node drops the player back into the Feature B hallway.")]
	[SerializeField]
	private XSceneRef featureBDestination;

	private TeleportNode node;

	private VirtualStumpActivateMode appliedMode;

	private bool hasApplied;
}
