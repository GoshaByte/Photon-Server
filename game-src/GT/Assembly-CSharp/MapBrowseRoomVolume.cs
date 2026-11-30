using System;
using GorillaLocomotion;
using UnityEngine;

[AddComponentMenu("GorillaTag/Virtual Stump/Map Browse Room Volume")]
public class MapBrowseRoomVolume : MonoBehaviour
{
	public static bool IsLocalPlayerInside { get; private set; }

	public void OnTriggerEnter(Collider other)
	{
		if (other != GTPlayer.Instance.headCollider)
		{
			return;
		}
		MapBrowseRoomVolume.IsLocalPlayerInside = true;
	}

	public void OnTriggerExit(Collider other)
	{
		if (other != GTPlayer.Instance.headCollider)
		{
			return;
		}
		MapBrowseRoomVolume.IsLocalPlayerInside = false;
		CustomMapsTerminal.ReleaseLocalTerminalControl();
	}

	private void OnDisable()
	{
		MapBrowseRoomVolume.IsLocalPlayerInside = false;
	}
}
