using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Pool;

namespace Pooling
{
	public class Poolable : MonoBehaviour, IPoolable<Poolable>
	{
		public IObjectPool<Poolable> Pool { get; set; }

		public void OnCreate()
		{
			UnityEvent unityEvent = this.onCreate;
			if (unityEvent == null)
			{
				return;
			}
			unityEvent.Invoke();
		}

		public void OnPreGet()
		{
			UnityEvent unityEvent = this.onPreGet;
			if (unityEvent == null)
			{
				return;
			}
			unityEvent.Invoke();
		}

		public void OnPostGet()
		{
			UnityEvent unityEvent = this.onPostGet;
			if (unityEvent == null)
			{
				return;
			}
			unityEvent.Invoke();
		}

		public void OnRelease()
		{
			UnityEvent unityEvent = this.onRelease;
			if (unityEvent == null)
			{
				return;
			}
			unityEvent.Invoke();
		}

		public UnityEvent onCreate;

		public UnityEvent onPreGet;

		public UnityEvent onPostGet;

		public UnityEvent onRelease;
	}
}
