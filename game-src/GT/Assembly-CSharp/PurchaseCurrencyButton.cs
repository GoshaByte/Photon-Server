using System;
using System.Collections;
using GorillaNetworking.Store;
using UnityEngine;

[AddComponentMenu("GorillaTag/Cosmetics/Purchase Currency Button")]
public class PurchaseCurrencyButton : GorillaPressableButton
{
	public override void ButtonActivation()
	{
		base.ButtonActivation();
		ATM_Manager.instance.PressCurrencyPurchaseButton(base.GetComponentInParent<ATM_UI>(), this.purchaseCurrencySize);
		base.StartCoroutine(this.ButtonColorUpdate());
	}

	private IEnumerator ButtonColorUpdate()
	{
		this.buttonRenderer.sharedMaterial = this.pressedMaterial;
		yield return new WaitForSeconds(this.buttonFadeTime);
		this.buttonRenderer.sharedMaterial = this.unpressedMaterial;
		yield break;
	}

	public string purchaseCurrencySize;

	public float buttonFadeTime = 0.25f;
}
