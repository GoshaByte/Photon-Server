using System;
using UnityEngine;

namespace com.AnotherAxiom.MonkeArcade.Joust
{
	public class JoustPlayer : MonoBehaviour
	{
		public float HorizontalSpeed
		{
			get
			{
				return this.HSpeed;
			}
			set
			{
				this.HSpeed = value;
			}
		}

		private void LateUpdate()
		{
			this.velocity.x = this.HSpeed * 0.001f;
			if (this.flap)
			{
				this.velocity.y = Mathf.Min(this.velocity.y + 0.0005f, 0.0005f);
				this.flap = false;
			}
			else
			{
				this.velocity.y = Mathf.Max(this.velocity.y - Time.deltaTime * 0.0001f, -0.001f);
				ContactFilter2D contactFilter2D = default(ContactFilter2D);
				contactFilter2D.SetLayerMask(-5);
				contactFilter2D.useTriggers = Physics2D.queriesHitTriggers;
				int num = Physics2D.Raycast(base.transform.position, this.velocity.normalized, contactFilter2D, this.raycastHitResults, this.velocity.magnitude);
				int i = 0;
				while (i < num)
				{
					JoustTerrain joustTerrain;
					if (this.raycastHitResults[i].collider.TryGetComponent<JoustTerrain>(out joustTerrain))
					{
						this.velocity.y = 0f;
						if (joustTerrain.transform.localPosition.y < base.transform.localPosition.y)
						{
							base.transform.localPosition = new Vector2(base.transform.localPosition.x, joustTerrain.transform.localPosition.y + this.raycastHitResults[i].collider.bounds.size.y);
							break;
						}
						break;
					}
					else
					{
						i++;
					}
				}
			}
			base.transform.Translate(this.velocity);
			if ((double)Mathf.Abs(base.transform.localPosition.x) > 4.5)
			{
				base.transform.localPosition = new Vector3(base.transform.localPosition.x * -0.95f, base.transform.localPosition.y);
			}
		}

		public void Flap()
		{
			this.flap = true;
		}

		private Vector2 velocity;

		private RaycastHit2D[] raycastHitResults = new RaycastHit2D[8];

		private float HSpeed;

		private bool flap;
	}
}
