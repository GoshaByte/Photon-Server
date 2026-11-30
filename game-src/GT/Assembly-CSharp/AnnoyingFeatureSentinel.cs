using System;
using System.Collections.Generic;
using UnityEngine;

public class AnnoyingFeatureSentinel : MonoBehaviour
{
	private void OnEnable()
	{
		AnnoyingFeatureDisabler.OnRequestDisable += this.AnnoyingFeatureDisabler_OnRequestDisable;
		AnnoyingNetworkComponent.AlertActive += this.AlertActive;
		AnnoyingMonoBehaviour.AlertActive += this.AlertActive;
	}

	private void OnDisable()
	{
		AnnoyingFeatureDisabler.OnRequestDisable -= this.AnnoyingFeatureDisabler_OnRequestDisable;
		AnnoyingNetworkComponent.AlertActive -= this.AlertActive;
		AnnoyingMonoBehaviour.AlertActive -= this.AlertActive;
	}

	private void OnDestroy()
	{
		AnnoyingFeatureDisabler.OnRequestDisable -= this.AnnoyingFeatureDisabler_OnRequestDisable;
		AnnoyingNetworkComponent.AlertActive -= this.AlertActive;
		AnnoyingMonoBehaviour.AlertActive -= this.AlertActive;
	}

	private void AlertActive(IAnnoyingFeature af, bool b)
	{
		if (b && !this.annoyingFeatures.Contains(af))
		{
			this.annoyingFeatures.Add(af);
			af.Allowed(this.disableRequests == 0);
			return;
		}
		if (!b && this.annoyingFeatures.Contains(af))
		{
			this.annoyingFeatures.Remove(af);
			af.Allowed(true);
		}
	}

	private void AnnoyingFeatureDisabler_OnRequestDisable(bool v)
	{
		if (v)
		{
			this.disableRequests++;
		}
		else
		{
			this.disableRequests = Math.Max(0, this.disableRequests - 1);
		}
		for (int i = 0; i < this.annoyingFeatures.Count; i++)
		{
			this.annoyingFeatures[i].Allowed(this.disableRequests == 0);
		}
	}

	private List<IAnnoyingFeature> annoyingFeatures = new List<IAnnoyingFeature>();

	private int disableRequests;
}
