using System;
using UnityEngine;

public class OpenWebBrowser : MonoBehaviour
{
	public void Navigate()
	{
		Application.OpenURL(this.url);
	}

	private void Start()
	{
		if (this.selfDisable())
		{
			base.gameObject.SetActive(false);
		}
	}

	private bool selfDisable()
	{
		return !this.PC;
	}

	[SerializeField]
	private string url;

	[SerializeField]
	private bool PC;

	[SerializeField]
	private bool Quest;

	[SerializeField]
	private bool Unknown;
}
