using System;
using UnityEngine;

public class FreeHoverboardInstance : MonoBehaviour
{
	public Rigidbody Rigidbody { get; private set; }

	private float AdjustedSphereCastRadius
	{
		get
		{
			return this.sphereCastRadius * base.transform.lossyScale.y;
		}
	}

	private float AdjustedHoverHeight
	{
		get
		{
			return this.hoverHeight * base.transform.lossyScale.y;
		}
	}

	private float AdjustedHoverCastDistance
	{
		get
		{
			return this.hoverCastDistance * base.transform.lossyScale.y;
		}
	}

	public BoardSkinVisual GetOrCreateSkinVisual()
	{
		if (this.skinVisual == null)
		{
			this.skinVisual = new BoardSkinVisual(base.gameObject, this.visualSlot, this.defaultVisualPrefab);
		}
		return this.skinVisual;
	}

	public Color boardColor
	{
		get
		{
			return this.GetOrCreateSkinVisual().Color;
		}
	}

	public int skinActorNumber { get; private set; }

	private void Awake()
	{
		this.Rigidbody = base.GetComponent<Rigidbody>();
		this.Rigidbody.useGravity = false;
		this.GetOrCreateSkinVisual();
	}

	public void SetColor(Color col)
	{
		this.GetOrCreateSkinVisual().SetColor(col);
	}

	public bool IsGrabbableAtScale(float playerScale)
	{
		float x = base.transform.lossyScale.x;
		if (x <= 0f || playerScale <= 0f)
		{
			return false;
		}
		float num = x / playerScale;
		return num <= 1.1f && num >= 0.9090909f;
	}

	public void SetSkinActorNumber(int actorNumber)
	{
		this.skinActorNumber = actorNumber;
		this.GetOrCreateSkinVisual().ApplySkin(FreeHoverboardManager.GetSkinDisplayName(actorNumber));
	}

	public void RevertSkinIfOwnedBy(int actorNumber)
	{
		if (this.skinActorNumber == actorNumber)
		{
			this.SetSkinActorNumber(0);
		}
	}

	private void OnDisable()
	{
		BoardSkinVisual boardSkinVisual = this.skinVisual;
		if (boardSkinVisual == null)
		{
			return;
		}
		boardSkinVisual.Clear();
	}

	private void Update()
	{
		RaycastHit raycastHit;
		if (Physics.SphereCast(new Ray(base.transform.TransformPoint(this.sphereCastCenter), base.transform.TransformVector(Vector3.down)), this.AdjustedSphereCastRadius, out raycastHit, this.AdjustedHoverCastDistance, this.hoverRaycastMask.value))
		{
			this.hasHoverPoint = true;
			this.hoverPoint = raycastHit.point;
			this.hoverNormal = raycastHit.normal;
			return;
		}
		this.hasHoverPoint = false;
	}

	private void FixedUpdate()
	{
		this.Rigidbody.AddForce(Physics.gravity * base.transform.lossyScale.y, ForceMode.Acceleration);
		if (this.hasHoverPoint)
		{
			float num = Vector3.Dot(base.transform.TransformPoint(this.sphereCastCenter) - this.hoverPoint, this.hoverNormal);
			if (num < this.AdjustedHoverHeight)
			{
				this.Rigidbody.position += this.hoverNormal * (this.AdjustedHoverHeight - num);
				this.Rigidbody.linearVelocity = Vector3.ProjectOnPlane(this.Rigidbody.linearVelocity, this.hoverNormal);
				Vector3 vector = Quaternion.Inverse(this.Rigidbody.rotation) * this.Rigidbody.angularVelocity;
				vector.x *= this.avelocityDragWhileHovering;
				vector.z *= this.avelocityDragWhileHovering;
				this.Rigidbody.angularVelocity = this.Rigidbody.rotation * vector;
				this.Rigidbody.rotation = Quaternion.Lerp(this.Rigidbody.rotation, Quaternion.LookRotation(Vector3.ProjectOnPlane(this.Rigidbody.rotation * Vector3.forward, this.hoverNormal), this.hoverNormal), this.hoverRotationLerp);
			}
		}
	}

	public int ownerActorNumber;

	public int boardIndex;

	[SerializeField]
	private Vector3 sphereCastCenter;

	[SerializeField]
	private float sphereCastRadius;

	[SerializeField]
	private LayerMask hoverRaycastMask;

	[SerializeField]
	private float hoverHeight;

	[SerializeField]
	private float hoverCastDistance = 1f;

	[SerializeField]
	private float hoverRotationLerp;

	[SerializeField]
	private float avelocityDragWhileHovering;

	[SerializeField]
	private Transform visualSlot;

	[SerializeField]
	private GameObject defaultVisualPrefab;

	private BoardSkinVisual skinVisual;

	private bool hasHoverPoint;

	private Vector3 hoverPoint;

	private Vector3 hoverNormal;

	private const float MaxGrabScaleRatio = 1.1f;
}
