using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/KID/KIDUI_Debug Screen")]
public class KIDUI_DebugScreen : MonoBehaviour
{
	private void Awake()
	{
		Object.DestroyImmediate(base.gameObject);
	}

	public void OnResetUserAndQuit()
	{
	}

	public void OnClose()
	{
	}

	public static string GetOrCreateUsername()
	{
		return null;
	}

	public void ResetAll()
	{
	}

	public const string KID_ENABLED_KEY = "dbg-kid-enabled";
}
