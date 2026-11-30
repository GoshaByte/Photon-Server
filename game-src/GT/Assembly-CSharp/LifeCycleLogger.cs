using System;
using UnityEngine;

public class LifeCycleLogger : MonoBehaviour
{
	private void Awake()
	{
		PersistLog.Log(string.Format("[AC][F{0}] {1} Awake", Time.frameCount, base.name));
	}

	private void Start()
	{
		PersistLog.Log(string.Format("[AC][F{0}] {1} Start", Time.frameCount, base.name));
	}

	private void OnEnable()
	{
		PersistLog.Log(string.Format("[AC][F{0}] {1} Enable", Time.frameCount, base.name));
	}

	private void OnDisable()
	{
		PersistLog.Log(string.Format("[AC][F{0}] {1} Disable", Time.frameCount, base.name));
	}

	private void OnDestroy()
	{
		PersistLog.Log(string.Format("[AC][F{0}] {1} OnDestroy", Time.frameCount, base.name));
	}
}
