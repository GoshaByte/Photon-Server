using System;
using GorillaLocomotion;
using UnityEngine;

public class TeleportMarker : MonoBehaviour
{
	private void OnEnable()
	{
	}

	public void SetMarkAtLocalPlayer()
	{
		if (!base.enabled)
		{
			return;
		}
		Transform transform = GTPlayer.Instance.mainCamera.transform;
		base.transform.SetPositionAndRotation(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
	}

	public void TeleportLocalPlayerToMark()
	{
		if (!base.enabled)
		{
			return;
		}
		GTPlayer.Instance.TeleportTo(base.transform, this.matchRotation, this.maintainVelocity);
		if (this.teleportToZone != GTZone.none)
		{
			ZoneManagement.SetActiveZone(this.teleportToZone);
		}
	}

	[Tooltip("Face the player the way they were facing when the mark was set.")]
	[SerializeField]
	private bool matchRotation = true;

	[Tooltip("Keep the player's velocity through the teleport.")]
	[SerializeField]
	private bool maintainVelocity;

	[Tooltip("Zone to make active after teleporting to the mark. None = leave zones unchanged.")]
	[SerializeField]
	private GTZone teleportToZone = GTZone.none;
}
