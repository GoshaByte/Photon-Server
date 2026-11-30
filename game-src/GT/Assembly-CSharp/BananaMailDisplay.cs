using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class BananaMailDisplay : MonoBehaviour
{
	private void OnEnable()
	{
		this.BananaMail_BananaMailStatusChange();
		BananaMail.BananaMailStatusChange += this.BananaMail_BananaMailStatusChange;
		BananaMail.BananaMailUnreadChange += this.BananaMail_BananaMailStatusChange;
		this.blinkRate = Mathf.Max(this.blinkRate, 1f);
	}

	private void BananaMail_BananaMailStatusChange()
	{
		base.StopAllCoroutines();
		if (BananaMail.Status == BananaMail.BananaMailStatus.ready && BananaMail.Unread > 0)
		{
			base.StartCoroutine(this.cr_Blink(BananaMail.Unread));
		}
	}

	private IEnumerator cr_Blink(int unread)
	{
		for (;;)
		{
			int num;
			for (int i = 0; i < unread; i = num + 1)
			{
				UnityEvent highlightOn = this.HighlightOn;
				if (highlightOn != null)
				{
					highlightOn.Invoke();
				}
				yield return new WaitForSeconds(0.3f);
				UnityEvent highlightOff = this.HighlightOff;
				if (highlightOff != null)
				{
					highlightOff.Invoke();
				}
				yield return new WaitForSeconds(0.2f);
				num = i;
			}
			yield return new WaitForSeconds(this.blinkRate);
		}
		yield break;
	}

	private void OnDisable()
	{
		base.StopAllCoroutines();
		BananaMail.BananaMailStatusChange -= this.BananaMail_BananaMailStatusChange;
		BananaMail.BananaMailUnreadChange -= this.BananaMail_BananaMailStatusChange;
	}

	private void OnDestroy()
	{
		base.StopAllCoroutines();
		BananaMail.BananaMailStatusChange -= this.BananaMail_BananaMailStatusChange;
		BananaMail.BananaMailUnreadChange -= this.BananaMail_BananaMailStatusChange;
	}

	[SerializeField]
	private UnityEvent HighlightOn;

	[SerializeField]
	private UnityEvent HighlightOff;

	[SerializeField]
	private float blinkRate = 2f;
}
