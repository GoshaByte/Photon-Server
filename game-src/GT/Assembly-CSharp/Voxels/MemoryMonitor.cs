using System;
using UnityEngine;
using UnityEngine.Profiling;

namespace Voxels
{
	public class MemoryMonitor : MonoBehaviour
	{
		private void Update()
		{
			if (Time.time < this.nextLog)
			{
				return;
			}
			this.nextLog = Time.time + this.logInterval;
		}

		private void Collect()
		{
			Profiler.GetMonoUsedSizeLong();
			GC.GetTotalMemory(false);
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.GetTotalMemory(false);
			Profiler.GetMonoUsedSizeLong();
			GC.GetTotalMemory(false);
		}

		public float logInterval = 1f;

		private float nextLog;
	}
}
