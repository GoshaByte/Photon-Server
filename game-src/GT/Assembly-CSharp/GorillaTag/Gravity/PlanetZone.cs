using System;
using GT_CustomMapSupportRuntime;
using UnityEngine;

namespace GorillaTag.Gravity
{
	public class PlanetZone : BasicGravityZone
	{
		protected override void Awake()
		{
			base.Awake();
			this.CalculateDependentVars();
		}

		private void CalculateDependentVars()
		{
			this.sqrDistance = this.rotationDistance * this.rotationDistance;
		}

		protected override Vector3 GetGravityVectorAtPoint(in Vector3 worldPosition, in MonkeGravityController controller)
		{
			return worldPosition - base.transform.position;
		}

		protected override float GetGravityStrength(in Vector3 offsetFromGravity)
		{
			if (!this.useGravityCurve)
			{
				return this.gravityStrength;
			}
			AnimationCurve animationCurve = this.gravityCurve;
			Vector3 vector = offsetFromGravity;
			return animationCurve.Evaluate(vector.magnitude);
		}

		protected override bool GetRotationIntent(in Vector3 offsetFromGravity)
		{
			if (this.alwaysRotate)
			{
				return true;
			}
			if (this.rotateTarget)
			{
				Vector3 vector = offsetFromGravity;
				return vector.sqrMagnitude < this.sqrDistance;
			}
			return false;
		}

		public void CopyProperties(PlanetZoneSettings settings)
		{
			base.CopyProperties(settings);
			this.rotationDistance = settings.rotationDistance;
			this.alwaysRotate = settings.alwaysRotate;
			this.useGravityCurve = settings.useGravityCurve;
			this.gravityCurve = settings.gravityCurve;
			this.CalculateDependentVars();
		}

		[Tooltip("how close to the center of the zone to enable rotating the player")]
		[SerializeField]
		protected float rotationDistance;

		[Tooltip("if enabled, always rotates the player")]
		[SerializeField]
		protected bool alwaysRotate = true;

		[Tooltip("if enabled, gravity strength is read from the curve below using distance from the zone's center, instead of the constant gravityStrength")]
		[SerializeField]
		private bool useGravityCurve;

		[Tooltip("Maps distance from the zone's center (x) to gravity strength (y). Negative y pulls toward center, positive y expels.")]
		[SerializeField]
		private AnimationCurve gravityCurve = AnimationCurve.Constant(0f, 1f, -9.81f);

		private float sqrDistance;
	}
}
