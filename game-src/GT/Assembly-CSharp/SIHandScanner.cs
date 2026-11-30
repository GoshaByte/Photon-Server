using System;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Super Infection/SI Hand Scanner")]
public class SIHandScanner : MonoBehaviour
{
	public void HandScanned(SIPlayer scannedPlayer)
	{
		if (!scannedPlayer.gamePlayer.IsLocal())
		{
			return;
		}
		this.onHandScanned.Invoke(NetworkSystem.Instance.LocalPlayerID);
	}

	public UnityEvent<int> onHandScanned;
}
