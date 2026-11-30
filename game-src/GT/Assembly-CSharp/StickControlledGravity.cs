using System;
using GorillaLocomotion;
using GorillaTag.Gravity;
using UnityEngine;
using UnityEngine.XR;

public class StickControlledGravity : MonoBehaviour
{
	private void Start()
	{
		this.zone = base.GetComponent<PersonalGravityZone>();
		if (base.isActiveAndEnabled)
		{
			this.Register();
		}
	}

	private void OnEnable()
	{
		if (this.zone != null)
		{
			this.Register();
		}
	}

	private void OnDisable()
	{
		if (this.zone != null)
		{
			this.Unregister();
		}
	}

	private void Register()
	{
		StickControlledGravity.Instance = this;
		ControllerInputPoller.AddUpdateCallback(new Action(this.OnInputUpdate));
	}

	private void Unregister()
	{
		StickControlledGravity.Instance = null;
		ControllerInputPoller.RemoveUpdateCallback(new Action(this.OnInputUpdate));
	}

	private void OnInputUpdate()
	{
		if (GTPlayerTransform.Instance.GravityZonesCount == 0)
		{
			return;
		}
		Vector2 vector = ControllerInputPoller.Primary2DAxis(this.stickHand);
		if (!this.enableXAxis)
		{
			vector.x = 0f;
		}
		if (vector.magnitude < this.deadzone)
		{
			this.triggered = false;
			return;
		}
		if (this.triggered)
		{
			return;
		}
		this.triggered = true;
		if (this.enableXAxis && PlayerPrefFlags.Check(PlayerPrefFlags.Flag.GRAVDASH_FLIP_X))
		{
			vector.x = -vector.x;
		}
		if (PlayerPrefFlags.Check(PlayerPrefFlags.Flag.GRAVDASH_FLIP_Y))
		{
			vector.y = -vector.y;
		}
		Transform transform = GorillaTagger.Instance.mainCamera.transform;
		Vector3 vector2;
		if (Mathf.Abs(vector.x) > Mathf.Abs(vector.y))
		{
			vector2 = ((vector.x > 0f) ? transform.right : (-transform.right));
		}
		else
		{
			Vector3 vector3 = Vector3.Cross(transform.right, GTPlayerTransform.PhysicsUp);
			vector2 = ((vector.y > 0f) ? vector3 : (-vector3));
		}
		GTPlayerTransform.Instance.SetPersonalGravityDirection(-StickControlledGravity.SnapToAxis(vector2));
	}

	private static Vector3 SnapToAxis(Vector3 v)
	{
		float num = Mathf.Abs(v.x);
		float num2 = Mathf.Abs(v.y);
		float num3 = Mathf.Abs(v.z);
		if (num >= num2 && num >= num3)
		{
			return new Vector3(Mathf.Sign(v.x), 0f, 0f);
		}
		if (num2 >= num3)
		{
			return new Vector3(0f, Mathf.Sign(v.y), 0f);
		}
		return new Vector3(0f, 0f, Mathf.Sign(v.z));
	}

	[SerializeField]
	private float deadzone = 0.5f;

	[SerializeField]
	private XRNode stickHand = XRNode.LeftHand;

	[SerializeField]
	private bool enableXAxis;

	private bool triggered;

	private PersonalGravityZone zone;

	[OnEnterPlay_SetNull]
	public static StickControlledGravity Instance;
}
