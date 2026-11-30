using System;
using UnityEngine;

namespace GorillaTag.Gravity
{
	public class SplinePlanetZone : PlanetZone
	{
		protected override Vector3 GetGravityVectorAtPoint(in Vector3 worldPosition, in MonkeGravityController controller)
		{
			Vector3 vector;
			float closestEvaluationOnSpline = this.spline.GetClosestEvaluationOnSpline(worldPosition, out vector);
			Vector3 vector2 = this.spline.Evaluate(closestEvaluationOnSpline);
			return worldPosition - vector2;
		}

		[SerializeField]
		private CatmullRomSpline spline;
	}
}
