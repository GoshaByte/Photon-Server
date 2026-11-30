using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Super Infection/SI Resource Monke Idol")]
public class SIResourceMonkeIdol : SIResource
{
	protected override void OnEnable()
	{
		base.OnEnable();
		this.depositEnabledParticle.SetActive(SIPlayer.LocalPlayer.CanLimitedResourceBeDeposited(this.limitedDepositType));
	}

	public override void HandleDepositAuth(SIPlayer depositingPlayer)
	{
		SIPlayer.LocalPlayer.TriggerIdolDepositedCelebration(base.transform.position);
	}

	[SerializeField]
	private GameObject depositEnabledParticle;
}
