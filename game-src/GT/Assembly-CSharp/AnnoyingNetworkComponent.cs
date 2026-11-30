using System;

public abstract class AnnoyingNetworkComponent : NetworkComponent, IAnnoyingFeature
{
	public static event Action<IAnnoyingFeature, bool> AlertActive;

	internal override void OnEnable()
	{
		base.OnEnable();
		Action<IAnnoyingFeature, bool> alertActive = AnnoyingNetworkComponent.AlertActive;
		if (alertActive == null)
		{
			return;
		}
		alertActive(this, true);
	}

	internal override void OnDisable()
	{
		base.OnDisable();
		Action<IAnnoyingFeature, bool> alertActive = AnnoyingNetworkComponent.AlertActive;
		if (alertActive == null)
		{
			return;
		}
		alertActive(this, false);
	}

	public abstract void Allowed(bool v);
}
