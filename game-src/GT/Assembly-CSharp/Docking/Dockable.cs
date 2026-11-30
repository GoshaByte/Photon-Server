using System;
using UnityEngine;

namespace Docking
{
	public class Dockable : MonoBehaviour
	{
		protected virtual void OnTriggerEnter(Collider other)
		{
			this.potentialDock = other.GetComponent<Dock>();
		}

		protected virtual void OnTriggerExit(Collider other)
		{
			if (this.potentialDock != null && this.potentialDock.transform == other.transform)
			{
				this.potentialDock = null;
			}
		}

		public virtual void Dock()
		{
			if (this.potentialDock == null)
			{
				return;
			}
			base.transform.position = this.potentialDock.transform.position;
			base.transform.rotation = this.potentialDock.transform.rotation;
			this.potentialDock.NotifyDocked();
			if (this.potentialDock.Moveable)
			{
				this.currentDock = this.potentialDock;
				if (this.currentDock.ForceUndockTime > 0f)
				{
					this.undockTime = Time.time + this.currentDock.ForceUndockTime;
				}
			}
			this.potentialDock = null;
		}

		public virtual void UnDock()
		{
			if (this.currentDock != null)
			{
				this.currentDock.NotifyUnDocked();
			}
			this.currentDock = null;
			this.potentialDock = null;
			this.undockTime = 0f;
		}

		private void LateUpdate()
		{
			if (this.currentDock != null)
			{
				base.transform.position = this.currentDock.transform.position;
				if (this.rotate)
				{
					base.transform.rotation = this.currentDock.transform.rotation;
				}
				if (this.undockTime > 0f && this.undockTime < Time.time)
				{
					this.UnDock();
				}
			}
		}

		protected Dock currentDock;

		protected Dock potentialDock;

		private float undockTime;

		protected bool rotate = true;
	}
}
