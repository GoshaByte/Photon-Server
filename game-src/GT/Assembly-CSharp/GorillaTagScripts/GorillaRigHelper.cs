using System;
using UnityEngine;

namespace GorillaTagScripts
{
	internal struct GorillaRigHelper : IComparable<GorillaRigHelper>
	{
		public bool IsExcluded
		{
			get
			{
				return this.sqrDistance >= float.MaxValue;
			}
		}

		public int CompareTo(GorillaRigHelper other)
		{
			return this.sqrDistance.CompareTo(other.sqrDistance);
		}

		public VRRig rig;

		public Transform rigTransform;

		public CosmeticsThrottler.RigDrawState state;

		public float sqrDistance;

		public bool behindCamera;

		public bool inactive;
	}
}
