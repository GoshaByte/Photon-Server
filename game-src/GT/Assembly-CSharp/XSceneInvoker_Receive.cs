using System;
using UnityEngine;
using UnityEngine.Events;

public class XSceneInvoker_Receive : MonoBehaviour
{
	public void Invoke()
	{
		this.evt.Invoke();
	}

	[SerializeField]
	private UnityEvent evt;
}
