using System;
using UnityEngine;
using UnityEngine.Events;

namespace Docking
{
	public class Dock : MonoBehaviour
	{
		public bool Moveable
		{
			get
			{
				return this.moveable;
			}
		}

		public float ForceUndockTime
		{
			get
			{
				return this.forceUndockTime;
			}
		}

		public void NotifyDocked()
		{
			UnityEvent onDock = this.OnDock;
			if (onDock == null)
			{
				return;
			}
			onDock.Invoke();
		}

		public void NotifyUnDocked()
		{
			UnityEvent onUnDock = this.OnUnDock;
			if (onUnDock == null)
			{
				return;
			}
			onUnDock.Invoke();
		}

		[SerializeField]
		protected bool moveable;

		[SerializeField]
		protected float forceUndockTime;

		[SerializeField]
		protected UnityEvent OnDock;

		[SerializeField]
		protected UnityEvent OnUnDock;
	}
}
