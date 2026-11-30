using System;
using UnityEngine;
using UnityEngine.Pool;

namespace Pooling
{
	public class PoolableFX : MonoBehaviour, IPoolable<PoolableFX>
	{
		public IObjectPool<PoolableFX> Pool { get; set; }

		private void Reset()
		{
			this.particles = base.GetComponent<ParticleSystem>();
			if (this.particles)
			{
				ParticleSystem.MainModule main = this.particles.main;
				main.playOnAwake = false;
				main.stopAction = ParticleSystemStopAction.Callback;
			}
		}

		public void Stop()
		{
			this.particles.Stop();
		}

		public void OnCreate()
		{
		}

		public void OnPreGet()
		{
		}

		public void OnPostGet()
		{
			if (this.particles)
			{
				this.particles.Play();
			}
		}

		public void OnRelease()
		{
		}

		private void OnParticleSystemStopped()
		{
			this.Release<PoolableFX>();
		}

		[SerializeField]
		private ParticleSystem particles;
	}
}
