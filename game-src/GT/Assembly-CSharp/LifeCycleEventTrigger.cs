using System;
using UnityEngine;
using UnityEngine.Events;

public class LifeCycleEventTrigger : MonoBehaviour
{
	private void Awake()
	{
		UnityEvent onAwake = this._onAwake;
		if (onAwake == null)
		{
			return;
		}
		onAwake.Invoke();
	}

	private void Start()
	{
		UnityEvent onStart = this._onStart;
		if (onStart == null)
		{
			return;
		}
		onStart.Invoke();
	}

	private void OnEnable()
	{
		UnityEvent onEnable = this._onEnable;
		if (onEnable == null)
		{
			return;
		}
		onEnable.Invoke();
	}

	private void OnDisable()
	{
		UnityEvent onDisable = this._onDisable;
		if (onDisable == null)
		{
			return;
		}
		onDisable.Invoke();
	}

	private void OnDestroy()
	{
		UnityEvent onDestroy = this._onDestroy;
		if (onDestroy == null)
		{
			return;
		}
		onDestroy.Invoke();
	}

	private string AwakeGroupTitle
	{
		get
		{
			return string.Format("Awake ({0})", this._onAwake.GetPersistentEventCount());
		}
	}

	private string StartGroupTitle
	{
		get
		{
			return string.Format("Start ({0})", this._onStart.GetPersistentEventCount());
		}
	}

	private string EnableGroupTitle
	{
		get
		{
			return string.Format("Enable ({0})", this._onEnable.GetPersistentEventCount());
		}
	}

	private string DisableGroupTitle
	{
		get
		{
			return string.Format("Disable ({0})", this._onDisable.GetPersistentEventCount());
		}
	}

	private string DestroyGroupTitle
	{
		get
		{
			return string.Format("Destroy ({0})", this._onDestroy.GetPersistentEventCount());
		}
	}

	[SerializeField]
	private UnityEvent _onAwake;

	[SerializeField]
	private UnityEvent _onStart;

	[SerializeField]
	private UnityEvent _onEnable;

	[SerializeField]
	private UnityEvent _onDisable;

	[SerializeField]
	private UnityEvent _onDestroy;
}
