using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Seasonal/Player Game Event Location Trigger")]
public class PlayerGameEventLocationTrigger : MonoBehaviour
{
	private void OnTriggerEnter(Collider other)
	{
		if (other.gameObject == GorillaTagger.Instance.headCollider.gameObject)
		{
			PlayerGameEvents.TriggerEnterLocation(this.locationName);
		}
	}

	[SerializeField]
	private string locationName;
}
