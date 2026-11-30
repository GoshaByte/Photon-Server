using System;
using UnityEngine;

public class WhoDisabledMe : MonoBehaviour
{
	private void OnDisable()
	{
		if (!base.gameObject.activeSelf)
		{
			Debug.Log("[WhoDisabledMe] " + base.name + " disabled directly", this);
			return;
		}
		Transform transform = base.transform.parent;
		while (transform != null && transform.gameObject.activeSelf)
		{
			transform = transform.parent;
		}
		Debug.Log(string.Concat(new string[]
		{
			"[WhoDisabledMe] ",
			base.name,
			" disabled via ancestor '",
			transform ? transform.name : "?",
			"'"
		}), this);
	}

	private bool destroying;
}
