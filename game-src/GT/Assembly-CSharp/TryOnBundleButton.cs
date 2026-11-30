using System;
using GorillaNetworking.Store;
using UnityEngine;

[AddComponentMenu("GorillaTag/Cosmetics/Try On Bundle Button")]
public class TryOnBundleButton : GorillaPressableButton
{
	public override void ButtonActivationWithHand(bool isLeftHand)
	{
		base.ButtonActivationWithHand(isLeftHand);
		BundleManager.instance.PressTryOnBundleButton(this, isLeftHand);
	}

	public override void UpdateColor()
	{
		if (this.playfabBundleID == "NULL")
		{
			this.buttonRenderer.material = this.unpressedMaterial;
			if (this.myText != null)
			{
				this.myText.text = "";
			}
			return;
		}
		base.UpdateColor();
	}

	public int buttonIndex;

	public string playfabBundleID = "NULL";
}
