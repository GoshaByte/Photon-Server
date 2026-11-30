using System;
using System.Text;
using GorillaLocomotion;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Valve.VR;

[AddComponentMenu("GorillaTag/KID/Hand Ray Controller")]
public class HandRayController : MonoBehaviour
{
	public static HandRayController Instance
	{
		get
		{
			if (HandRayController.instance == null)
			{
				HandRayController.instance = Object.FindAnyObjectByType<HandRayController>();
				if (HandRayController.instance == null)
				{
					Debug.LogErrorFormat("[KID::UI::HAND_RAY_CONTROLLER] Not found in scene", Array.Empty<object>());
				}
			}
			return HandRayController.instance;
		}
	}

	private void Awake()
	{
		if (HandRayController.instance != null && HandRayController.instance != this)
		{
			Debug.LogErrorFormat(base.gameObject, "[KID::UI::HAND_RAY_CONTROLLER] Duplicate instance of HandRayController", Array.Empty<object>());
			Object.DestroyImmediate(this);
			return;
		}
		HandRayController.instance = this;
	}

	private void Start()
	{
		this._leftHandRay.attachTransform = (this._leftHandRay.rayOriginTransform = this.GetRayOrigin(true));
		this._rightHandRay.attachTransform = (this._rightHandRay.rayOriginTransform = this.GetRayOrigin(false));
		if (this._activationCounter <= 0)
		{
			this._activationCounter = 0;
			this.HideHands();
		}
	}

	private void OnDisable()
	{
		this.DisableHandRays();
	}

	public void EnableHandRays()
	{
		if (this._activationCounter == 0)
		{
			this.ApplySteamTipPose(true);
			this.ApplySteamTipPose(false);
			if (ControllerBehaviour.Instance)
			{
				ControllerBehaviour.Instance.OnAction += this.PostUpdate;
			}
			this.ToggleHands();
		}
		this._activationCounter++;
	}

	public void DisableHandRays()
	{
		if (this._activationCounter <= 0)
		{
			this._activationCounter = 0;
			return;
		}
		this._activationCounter--;
		if (this._activationCounter == 0)
		{
			if (ControllerBehaviour.Instance)
			{
				ControllerBehaviour.Instance.OnAction -= this.PostUpdate;
			}
			this.HideHands();
		}
	}

	public void PulseActiveHandray(float vibrationStrength, float vibrationDuration)
	{
		if (this._activeHandRay == null)
		{
			return;
		}
		this._activeHandRay.SendHapticImpulse(vibrationStrength, vibrationDuration);
	}

	private void PostUpdate()
	{
		if (!this._hasInitialised || !ControllerBehaviour.Instance)
		{
			return;
		}
		if (this.ActiveHand == HandRayController.HandSide.Left)
		{
			if (ControllerBehaviour.Instance.RightButtonDown)
			{
				this.ToggleHands();
			}
			return;
		}
		if (ControllerBehaviour.Instance.LeftButtonDown)
		{
			this.ToggleHands();
		}
	}

	private void ToggleRightHandRay(bool enabled)
	{
		Debug.LogFormat(string.Format("[KID::UI::HAND_RAY_CONTROLLER] RIGHT Hand is: {0}. Setting to: {1}", this._rightHandRay.gameObject.activeInHierarchy, enabled), Array.Empty<object>());
		this._rightHandRay.gameObject.SetActive(enabled);
		if (enabled)
		{
			this._activeHandRay = this._rightHandRay;
		}
	}

	private void ToggleLeftHandRay(bool enabled)
	{
		Debug.LogFormat(string.Format("[KID::UI::HAND_RAY_CONTROLLER] LEFT Hand is: {0}. Setting to: {1}", this._leftHandRay.gameObject.activeInHierarchy, enabled), Array.Empty<object>());
		this._leftHandRay.gameObject.SetActive(enabled);
		if (enabled)
		{
			this._activeHandRay = this._leftHandRay;
		}
	}

	private void InitialiseHands()
	{
		Debug.Log("[KID::UI::HAND_RAY_CONTROLLER] Initialising Hands");
		this.ToggleRightHandRay(this.ActiveHand == HandRayController.HandSide.Right);
		this.ToggleLeftHandRay(this.ActiveHand == HandRayController.HandSide.Left);
		this._hasInitialised = true;
	}

	private void ToggleHands()
	{
		if (!this._hasInitialised)
		{
			this.InitialiseHands();
			return;
		}
		HandRayController.HandSide handSide = ((this.ActiveHand == HandRayController.HandSide.Left) ? HandRayController.HandSide.Right : HandRayController.HandSide.Left);
		Debug.LogFormat(string.Concat(new string[]
		{
			"[KID::UI::HAND_RAY_CONTROLLER] Setting ActiveHand FROM: [",
			this.ActiveHand.ToString(),
			"] TO: [",
			handSide.ToString(),
			"]"
		}), Array.Empty<object>());
		this.ActiveHand = handSide;
		this.ToggleRightHandRay(handSide == HandRayController.HandSide.Right);
		this.ToggleLeftHandRay(handSide == HandRayController.HandSide.Left);
	}

	private void HideHands()
	{
		this.ToggleRightHandRay(false);
		this.ToggleLeftHandRay(false);
		this._hasInitialised = false;
		this._activeHandRay = null;
	}

	private Transform GetRayOrigin(bool isLeftHand)
	{
		Transform transform = ((GTPlayer.Instance != null) ? GTPlayer.Instance.GetControllerTransform(isLeftHand) : null);
		if (transform != null)
		{
			Transform transform2 = new GameObject(isLeftHand ? "KID_SteamRayOrigin_Left" : "KID_SteamRayOrigin_Right").transform;
			transform2.SetParent(transform, false);
			if (isLeftHand)
			{
				this._steamLeftRayOrigin = transform2;
			}
			else
			{
				this._steamRightRayOrigin = transform2;
			}
			this.ApplySteamTipPose(isLeftHand);
			return transform2;
		}
		Debug.LogWarning("[KID::UI::HAND_RAY_CONTROLLER] GTPlayer controller transform unavailable - falling back to gorilla hand for ray origin");
		return (isLeftHand ? KIDHandReference.LeftHand : KIDHandReference.RightHand).transform;
	}

	private void ApplySteamTipPose(bool isLeftHand)
	{
		Transform transform = (isLeftHand ? this._steamLeftRayOrigin : this._steamRightRayOrigin);
		if (transform == null)
		{
			return;
		}
		Vector3 vector;
		Quaternion quaternion;
		if (HandRayController.TryGetSteamTipPose(isLeftHand, out vector, out quaternion))
		{
			transform.localPosition = vector;
			transform.localRotation = quaternion;
			return;
		}
		transform.localPosition = Vector3.zero;
		transform.localRotation = Quaternion.identity;
	}

	private static bool TryGetSteamTipPose(bool isLeftHand, out Vector3 position, out Quaternion rotation)
	{
		position = Vector3.zero;
		rotation = Quaternion.identity;
		CVRSystem system = OpenVR.System;
		CVRRenderModels renderModels = OpenVR.RenderModels;
		CVRInput input = OpenVR.Input;
		if (system == null || renderModels == null || input == null)
		{
			return false;
		}
		uint trackedDeviceIndexForControllerRole = system.GetTrackedDeviceIndexForControllerRole(isLeftHand ? ETrackedControllerRole.LeftHand : ETrackedControllerRole.RightHand);
		if (trackedDeviceIndexForControllerRole == 4294967295U)
		{
			return false;
		}
		ETrackedPropertyError etrackedPropertyError = ETrackedPropertyError.TrackedProp_Success;
		uint stringTrackedDeviceProperty = system.GetStringTrackedDeviceProperty(trackedDeviceIndexForControllerRole, ETrackedDeviceProperty.Prop_RenderModelName_String, null, 0U, ref etrackedPropertyError);
		if (stringTrackedDeviceProperty <= 1U)
		{
			return false;
		}
		StringBuilder stringBuilder = new StringBuilder((int)stringTrackedDeviceProperty);
		system.GetStringTrackedDeviceProperty(trackedDeviceIndexForControllerRole, ETrackedDeviceProperty.Prop_RenderModelName_String, stringBuilder, stringTrackedDeviceProperty, ref etrackedPropertyError);
		if (etrackedPropertyError != ETrackedPropertyError.TrackedProp_Success)
		{
			return false;
		}
		ulong num = 0UL;
		if (input.GetInputSourceHandle(isLeftHand ? "/user/hand/left" : "/user/hand/right", ref num) != EVRInputError.None)
		{
			return false;
		}
		RenderModel_ControllerMode_State_t renderModel_ControllerMode_State_t = default(RenderModel_ControllerMode_State_t);
		RenderModel_ComponentState_t renderModel_ComponentState_t = default(RenderModel_ComponentState_t);
		if (!renderModels.GetComponentStateForDevicePath(stringBuilder.ToString(), "tip", num, ref renderModel_ControllerMode_State_t, ref renderModel_ComponentState_t))
		{
			return false;
		}
		position = renderModel_ComponentState_t.mTrackingToComponentLocal.GetPosition();
		rotation = renderModel_ComponentState_t.mTrackingToComponentLocal.GetRotation();
		return true;
	}

	[OnEnterPlay_SetNull]
	private static HandRayController instance;

	[SerializeField]
	private XRRayInteractor _leftHandRay;

	[SerializeField]
	private XRRayInteractor _rightHandRay;

	private bool _hasInitialised;

	private HandRayController.HandSide ActiveHand = HandRayController.HandSide.Right;

	private XRRayInteractor _activeHandRay;

	private int _activationCounter;

	private Transform _steamLeftRayOrigin;

	private Transform _steamRightRayOrigin;

	private enum HandSide
	{
		Left,
		Right
	}
}
