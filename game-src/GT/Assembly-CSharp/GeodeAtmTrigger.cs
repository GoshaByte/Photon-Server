using System;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Cosmetics/Geode Atm Trigger")]
public class GeodeAtmTrigger : MonoBehaviour
{
	private void OnTriggerEnter(Collider other)
	{
		if (this.OnTrigger != null)
		{
			this.OnTrigger.Invoke();
		}
	}

	[SerializeField]
	private UnityEvent OnTrigger;
}
