using System;
using System.Collections;
using UnityEngine;

[AddComponentMenu("GorillaTag/Cosmetics/Geode ATM Purchase Button")]
public class GeodeATMPurchaseButton : GorillaPressableButton
{
	public override void ButtonActivation()
	{
		base.ButtonActivation();
		base.StartCoroutine(this.ButtonColorUpdate());
	}

	private IEnumerator ButtonColorUpdate()
	{
		this.buttonRenderer.sharedMaterial = this.pressedMaterial;
		yield return new WaitForSeconds(this.buttonFadeTime);
		this.buttonRenderer.sharedMaterial = this.unpressedMaterial;
		yield break;
	}

	public float buttonFadeTime = 0.25f;
}
