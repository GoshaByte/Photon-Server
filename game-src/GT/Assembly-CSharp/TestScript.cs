using System;
using GorillaTag;
using UnityEngine;

[GTStripGameObjectFromBuild("!QATESTING")]
public class TestScript : MonoBehaviour
{
	public int callbackOrder
	{
		get
		{
			return 0;
		}
	}

	public static bool IsUIOpen
	{
		get
		{
			return false;
		}
	}

	public GameObject testDelete;
}
