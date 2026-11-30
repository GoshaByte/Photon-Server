using System;
using UnityEngine;

public class XSceneInvoker_Send : MonoBehaviour
{
	public void Invoke()
	{
		XSceneInvoker_Receive xsceneInvoker_Receive;
		if (this.target.TryResolve<XSceneInvoker_Receive>(out xsceneInvoker_Receive))
		{
			xsceneInvoker_Receive.Invoke();
		}
	}

	[SerializeField]
	private XSceneRef target;
}
