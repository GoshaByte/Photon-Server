using System;
using Liv.Lck.Cosmetics;
using UnityEngine;

public class GtLckNetworkCosmeticDependantPlayerIdSupplier : MonoBehaviour, ILckCosmeticDependantPlayerIdSupplier
{
	public event PlayerIdUpdatedEvent PlayerIdUpdated;

	public string GetPlayerId()
	{
		NetPlayer creator = this.vrrig.Creator;
		if (creator == null)
		{
			return null;
		}
		return creator.UserId;
	}

	public void UpdatePlayerId()
	{
		PlayerIdUpdatedEvent playerIdUpdated = this.PlayerIdUpdated;
		if (playerIdUpdated == null)
		{
			return;
		}
		playerIdUpdated();
	}

	[SerializeField]
	private VRRig vrrig;
}
