using System;
using System.Collections;
using GorillaLocomotion;
using GorillaTagScripts;
using UnityEngine;
using UnityEngine.Events;

public class TeleportNode : GorillaTriggerBox
{
	public void SetDestinationOverride(Transform destination)
	{
		this.destinationOverride = destination;
	}

	public void ClearDestinationOverride()
	{
		this.destinationOverride = null;
	}

	public override void OnBoxTriggered()
	{
		if (this.subsOnly && !SubscriptionManager.IsLocalSubscribed())
		{
			return;
		}
		if (Time.time - this.teleportTime < 0.1f)
		{
			return;
		}
		base.OnBoxTriggered();
		Transform transform;
		if (!this.teleportFromRef.TryResolve<Transform>(out transform))
		{
			Debug.LogError("[TeleportNode] Failed to resolve teleportFromRef.");
			return;
		}
		Transform transform2;
		if (this.destinationOverride != null)
		{
			transform2 = this.destinationOverride;
		}
		else if (!this.teleportToRef.TryResolve<Transform>(out transform2))
		{
			Debug.LogError("[TeleportNode] Failed to resolve teleportToRef.");
			return;
		}
		Debug.LogWarning(string.Concat(new string[]
		{
			"[TeleportNode] '",
			base.gameObject.name,
			"' fired -> destination '",
			transform2.name,
			"' ",
			string.Format("(override={0})", this.destinationOverride != null)
		}));
		GTPlayer instance = GTPlayer.Instance;
		if (instance == null)
		{
			Debug.LogError("[TeleportNode] GTPlayer.Instance is null.");
			return;
		}
		Physics.SyncTransforms();
		Vector3 vector = transform2.transform.position;
		if (this.seamless)
		{
			vector = transform2.TransformPoint(transform.InverseTransformPoint(instance.transform.position));
		}
		Quaternion quaternion = Quaternion.Inverse(transform.rotation) * instance.transform.rotation;
		Quaternion quaternion2 = transform2.rotation * quaternion;
		Quaternion quaternion3 = transform2.rotation * Quaternion.Inverse(transform.rotation);
		base.StartCoroutine(this.DelayedTeleport(instance, vector, quaternion2, quaternion3));
		this.teleportTime = Time.time;
	}

	private IEnumerator DelayedTeleport(GTPlayer p, Vector3 position, Quaternion rotation, Quaternion rotationDelta)
	{
		UnityEvent unityEvent = this.beforeTeleport;
		if (unityEvent != null)
		{
			unityEvent.Invoke();
		}
		yield return null;
		p.TeleportTo(position, rotation, this.keepVelocity, !this.seamless);
		if (this.teleportToZone != GTZone.none)
		{
			ZoneManagement.SetActiveZone(this.teleportToZone);
		}
		UnityEvent unityEvent2 = this.onTeleport;
		if (unityEvent2 != null)
		{
			unityEvent2.Invoke();
		}
		yield break;
	}

	[SerializeField]
	private XSceneRef teleportFromRef;

	[SerializeField]
	private XSceneRef teleportToRef;

	[SerializeField]
	private GTZone teleportToZone = GTZone.none;

	[SerializeField]
	private bool seamless = true;

	[SerializeField]
	private bool keepVelocity = true;

	[SerializeField]
	private bool subsOnly;

	[SerializeField]
	private UnityEvent beforeTeleport;

	[SerializeField]
	private UnityEvent onTeleport;

	private float teleportTime;

	private Transform destinationOverride;
}
