using System;
using UnityEngine;

[RequireComponent(typeof(CustomMapSlidingDoor))]
[AddComponentMenu("GorillaTag/Virtual Stump/Private Room Custom Map Sliding Door")]
public class PrivateRoomCustomMapSlidingDoor : MonoBehaviour
{
	private void Awake()
	{
		this.door = base.GetComponent<CustomMapSlidingDoor>();
	}

	private void Update()
	{
		if (this.door == null)
		{
			return;
		}
		if (PrivateRoomCustomMapSlidingDoor.ShouldBeOpen())
		{
			this.door.OpenDoor();
			return;
		}
		if (MapBrowseRoomVolume.IsLocalPlayerInside)
		{
			this.door.CloseDoor();
		}
	}

	private static bool ShouldBeOpen()
	{
		return CustomMapLoader.KeepTunnelDoorOpen || CustomMapLoader.IsAwaitingPlayerEntry() || CustomMapLoader.IsMapLoaded();
	}

	private CustomMapSlidingDoor door;
}
