using System;
using UnityEngine;

namespace GorillaTag.Gravity
{
	public class GravityZoneProxy : MonoBehaviour
	{
		private void OnTriggerEnter(Collider other)
		{
			this.DoBehaviour(this.OnEnter, other);
		}

		private void OnTriggerExit(Collider other)
		{
			this.DoBehaviour(this.OnExit, other);
		}

		private void DoBehaviour(GravityZoneProxy.ProxyBehaviour behaviour, Collider other)
		{
			if (this.zone == null)
			{
				return;
			}
			ValueTuple<bool, MonkeGravityController> monkeGravityController = MonkeGravityManager.GetMonkeGravityController(other);
			if (!monkeGravityController.Item1)
			{
				return;
			}
			this.ApplyBehaviour(behaviour, monkeGravityController.Item2);
		}

		private void ApplyBehaviour(GravityZoneProxy.ProxyBehaviour behaviour, MonkeGravityController target)
		{
			if (this.zone == null)
			{
				return;
			}
			switch (behaviour)
			{
			case GravityZoneProxy.ProxyBehaviour.None:
				break;
			case GravityZoneProxy.ProxyBehaviour.EnterZone:
				this.zone.AddTarget(target, this.delay);
				return;
			case GravityZoneProxy.ProxyBehaviour.ExitZone:
				this.zone.RemoveTarget(target, this.delay);
				break;
			default:
				return;
			}
		}

		[SerializeField]
		private BasicGravityZone zone;

		[SerializeField]
		private GravityZoneProxy.ProxyBehaviour OnEnter = GravityZoneProxy.ProxyBehaviour.EnterZone;

		[SerializeField]
		private GravityZoneProxy.ProxyBehaviour OnExit = GravityZoneProxy.ProxyBehaviour.ExitZone;

		[SerializeField]
		private float delay;

		public enum ProxyBehaviour
		{
			None,
			EnterZone,
			ExitZone
		}
	}
}
