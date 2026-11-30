using System;
using UnityEngine;

namespace GorillaTag
{
	public class SimpleAABB : MonoBehaviour
	{
		private void Awake()
		{
			this.m_bounds = new Bounds(this.m_center, this.m_size);
		}

		public bool IsInBounds(Vector3 point)
		{
			Vector3 vector = base.transform.InverseTransformPoint(point);
			return this.m_bounds.Contains(vector);
		}

		[SerializeField]
		private Vector3 m_center;

		[SerializeField]
		private Vector3 m_size;

		private Bounds m_bounds;
	}
}
