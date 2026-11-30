using System;
using UnityEngine;

public class KIDUI_AgeAppealScreen : MonoBehaviour
{
	public void OnDisable()
	{
		KIDAudioManager instance = KIDAudioManager.Instance;
		if (instance == null)
		{
			return;
		}
		instance.PlaySoundWithDelay(KIDAudioManager.KIDSoundType.PageTransition);
	}

	public void ShowRestrictedAccessScreen()
	{
		base.gameObject.SetActive(true);
	}

	public void OnChangeAgePressed()
	{
		base.gameObject.SetActive(false);
	}
}
