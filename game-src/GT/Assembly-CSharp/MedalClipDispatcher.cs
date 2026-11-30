using System;
using UnityEngine;

public class MedalClipDispatcher : MonoBehaviour
{
	public static event Action<MedalClipRelay.MedalClip.ClipType> DispatchClipEvent;

	public void DispatchClip(MedalClipRelay.MedalClip.ClipType v)
	{
		Action<MedalClipRelay.MedalClip.ClipType> dispatchClipEvent = MedalClipDispatcher.DispatchClipEvent;
		if (dispatchClipEvent == null)
		{
			return;
		}
		dispatchClipEvent(v);
	}
}
