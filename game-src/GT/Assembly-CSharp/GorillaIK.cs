using System;
using System.Collections;
using System.Collections.Generic;
using GorillaTagScripts;
using UnityEngine;
using UnityEngine.Android;

public class GorillaIK : MonoBehaviour
{
	private void Awake()
	{
		this.bodyInitialRot = this.bodyBone.localRotation;
		this.myRig = base.GetComponent<VRRig>();
		this.anchorOverrides = base.GetComponentInChildren<VRRigAnchorOverrides>(true);
		this.ResetIKData();
	}

	private void OnEnable()
	{
		GorillaIKMgr.Instance.RegisterIK(this);
		if (this.skeleton == null)
		{
			return;
		}
		GorillaIK.playerIK = this;
	}

	private void OnDisable()
	{
		GorillaIKMgr.Instance.DeregisterIK(this);
		this.ResetIKData();
	}

	public void ResetIKData()
	{
		this.leftElbowDirection = Vector3.zero;
		this.lerpLeftElbowDirection = Vector3.zero;
		this.rightElbowDirection = Vector3.zero;
		this.lerpRightElbowDirection = Vector3.zero;
		this.targetBodyRot = this.bodyInitialRot;
		this.lerpBodyRot = this.targetBodyRot;
		if (this.projectedBodyRotation != null)
		{
			this.projectedBodyRotation.localRotation = this.targetBodyRot;
		}
		this.renderDisplacement = Vector3.zero;
		this.usingUpdatedIK = false;
	}

	public bool CanUpdateIK()
	{
		return this.useUpdatedIKCoroutine == null;
	}

	public void DelayedUpdateIK(bool usingIK)
	{
		if (!this.CanUpdateIK())
		{
			return;
		}
		this.useUpdatedIKCoroutine = base.StartCoroutine(this.DoDelayedUpdateIK(usingIK));
	}

	private IEnumerator DoDelayedUpdateIK(bool usingIK)
	{
		yield return new WaitForSeconds(0.5f);
		this.ResetIKData();
		this.usingUpdatedIK = usingIK;
		yield return new WaitForSeconds(0.5f);
		this.useUpdatedIKCoroutine = null;
		yield break;
	}

	public bool TickRunning { get; set; }

	public void OverrideTargetPos(bool isLeftHand, Vector3 targetWorldPos)
	{
		if (isLeftHand)
		{
			this.hasLeftOverride = true;
			this.leftOverrideWorldPos = targetWorldPos;
			return;
		}
		this.hasRightOverride = true;
		this.rightOverrideWorldPos = targetWorldPos;
	}

	public Vector3 GetShoulderLocalTargetPos_Left(bool updatedIK)
	{
		Vector3 vector = (this.hasLeftOverride ? this.leftOverrideWorldPos : this.targetLeft.position) + this.renderDisplacement;
		if (this.projectedBodyRotation != null && updatedIK)
		{
			return this.projectedLeftShoulderPosition.InverseTransformPoint(vector);
		}
		return this.leftUpperArm.parent.InverseTransformPoint(vector);
	}

	public Vector3 GetShoulderLocalTargetPos_Right(bool updatedIK)
	{
		Vector3 vector = (this.hasRightOverride ? this.rightOverrideWorldPos : this.targetRight.position) + this.renderDisplacement;
		if (this.projectedBodyRotation != null && updatedIK)
		{
			return this.projectedRightShoulderPosition.InverseTransformPoint(vector);
		}
		return this.rightUpperArm.parent.InverseTransformPoint(vector);
	}

	public void ClearOverrides()
	{
		this.hasLeftOverride = false;
		this.hasRightOverride = false;
	}

	public void SkeletonUpdate()
	{
		if (!this.canUseUpdatedIK)
		{
			return;
		}
		bool subscriptionSettingBool = SubscriptionManager.GetSubscriptionSettingBool(SubscriptionManager.SubscriptionFeatures.IOBT);
		if (subscriptionSettingBool != this.skeleton.gameObject.activeSelf)
		{
			this.skeleton.gameObject.SetActive(subscriptionSettingBool);
			this.usingUpdatedIK = subscriptionSettingBool;
			if (this.anchorOverrides != null)
			{
				this.anchorOverrides.EnableChestBodyTracking(subscriptionSettingBool);
			}
			if (!subscriptionSettingBool)
			{
				this.ResetIKData();
			}
			return;
		}
		if (!subscriptionSettingBool)
		{
			return;
		}
		if (this.skeleton == null || this.skeleton.Bones == null || this.skeleton.Bones.Count == 0)
		{
			return;
		}
		if (this.boneXforms[0] == null || this.body == null || this.leftArmUpper == null || this.leftArmLower == null || this.rightArmUpper == null || this.rightArmLower == null)
		{
			foreach (OVRBone ovrbone in this.skeleton.Bones)
			{
				this.boneXforms[(int)ovrbone.Id] = ovrbone.Transform;
			}
			this.body = this.boneXforms[5];
			this.leftArmUpper = this.boneXforms[10];
			this.leftArmLower = this.boneXforms[11];
			this.rightArmUpper = this.boneXforms[15];
			this.rightArmLower = this.boneXforms[16];
			return;
		}
		this.usingUpdatedIK = true;
		if (!this.calibrating)
		{
			this.targetBodyRot = Quaternion.Inverse(this.bodyBone.parent.rotation) * this.skeleton.transform.rotation * this.body.localRotation * this.bodyOffsetRotation * this.leanOffsetRotation;
		}
		else
		{
			this.targetBodyRot = Quaternion.Inverse(this.bodyBone.parent.rotation) * this.skeleton.transform.rotation * this.body.localRotation * this.bodyOffsetRotation;
		}
		this.projectedBodyRotation.localRotation = this.targetBodyRot;
		this.leftElbowDirection = this.projectedLeftShoulderPosition.InverseTransformDirection((this.leftArmLower.position - this.leftArmLower.up * this.biasDistance - this.targetLeft.position).normalized).normalized;
		this.rightElbowDirection = this.projectedRightShoulderPosition.InverseTransformDirection((this.rightArmLower.position + this.rightArmLower.up * this.biasDistance - this.targetRight.position).normalized).normalized;
	}

	[ContextMenu("Calibrate Lean Offset")]
	public void CalibrateLeanOffset()
	{
		if (this.calibrateCoroutine != null)
		{
			return;
		}
		this.calibrateCoroutine = base.StartCoroutine(this.CalibrateLeanOffsetCoroutine());
	}

	private IEnumerator CalibrateLeanOffsetCoroutine()
	{
		this.calibrating = true;
		yield return new WaitForSeconds(1f);
		List<Vector3> vecs = new List<Vector3>();
		int maxTries = 5;
		int num;
		for (int tries = 0; tries < maxTries; tries = num + 1)
		{
			yield return new WaitForSeconds(0.2f);
			vecs.Add(this.projectedBodyRotation.InverseTransformDirection(Vector3.up).normalized);
			num = tries;
		}
		this.leanOffsetRotation = Quaternion.FromToRotation(Vector3.up, this.CalculateAverage(vecs));
		this.SaveLeanOffset();
		this.calibrating = false;
		this.calibrateCoroutine = null;
		yield break;
	}

	[ContextMenu("Reset Lean Offset")]
	public void ResetLeanOffset()
	{
		if (this.calibrateCoroutine != null)
		{
			return;
		}
		this.leanOffsetRotation = Quaternion.identity;
		this.SaveLeanOffset();
	}

	private void LoadLeanOffset()
	{
		if (!PlayerPrefs.HasKey("_GorillaIKLeanOffset_X"))
		{
			return;
		}
		float @float = PlayerPrefs.GetFloat("_GorillaIKLeanOffset_X");
		float float2 = PlayerPrefs.GetFloat("_GorillaIKLeanOffset_Y");
		float float3 = PlayerPrefs.GetFloat("_GorillaIKLeanOffset_Z");
		float float4 = PlayerPrefs.GetFloat("_GorillaIKLeanOffset_W");
		this.leanOffsetRotation = new Quaternion(@float, float2, float3, float4);
	}

	private void SaveLeanOffset()
	{
		PlayerPrefs.SetFloat("_GorillaIKLeanOffset_X", this.leanOffsetRotation.x);
		PlayerPrefs.SetFloat("_GorillaIKLeanOffset_Y", this.leanOffsetRotation.y);
		PlayerPrefs.SetFloat("_GorillaIKLeanOffset_Z", this.leanOffsetRotation.z);
		PlayerPrefs.SetFloat("_GorillaIKLeanOffset_W", this.leanOffsetRotation.w);
		PlayerPrefs.Save();
	}

	private Vector3 CalculateAverage(List<Vector3> vecs)
	{
		if (vecs == null || vecs.Count == 0)
		{
			return Vector3.zero;
		}
		Vector3 vector = Vector3.zero;
		for (int i = 0; i < vecs.Count; i++)
		{
			vector += vecs[i];
		}
		return vector / (float)vecs.Count;
	}

	private Quaternion CalculateAverage(List<Quaternion> quats, int index = 0)
	{
		if (index >= quats.Count - 1)
		{
			return quats[index];
		}
		return Quaternion.Lerp(quats[index], this.CalculateAverage(quats, index + 1), 0.5f);
	}

	private void CheckPermissions()
	{
		if (!Permission.HasUserAuthorizedPermission("com.oculus.permission.BODY_TRACKING"))
		{
			PermissionCallbacks permissionCallbacks = new PermissionCallbacks();
			permissionCallbacks.PermissionGranted += this.PermissionGranted;
			Permission.RequestUserPermission("com.oculus.permission.BODY_TRACKING", permissionCallbacks);
			return;
		}
		this.PermissionGranted("");
	}

	private void PermissionGranted(string permissionName)
	{
		GorillaIKMgr.AddPlayerIK(this);
		this.boneXforms = new Transform[84];
		this.leftElbowDirection = Vector3.zero;
		this.rightElbowDirection = Vector3.zero;
		this.targetBodyRot = this.bodyInitialRot;
		this.canUseUpdatedIK = true;
	}

	private const string LeanOffsetSavePrefsKey = "_GorillaIKLeanOffset";

	public static GorillaIK playerIK;

	public Transform headBone;

	public Transform bodyBone;

	public Transform leftUpperArm;

	public Transform leftLowerArm;

	public Transform leftHand;

	public Transform rightUpperArm;

	public Transform rightLowerArm;

	public Transform rightHand;

	public Transform targetLeft;

	public Transform targetRight;

	public Transform targetHead;

	public Quaternion initialUpperLeft;

	public Quaternion initialLowerLeft;

	public Quaternion initialUpperRight;

	public Quaternion initialLowerRight;

	[NonSerialized]
	public Quaternion targetBodyRot;

	[NonSerialized]
	public Quaternion lerpBodyRot;

	[NonSerialized]
	public Vector3 leftElbowDirection;

	[NonSerialized]
	public Vector3 lerpLeftElbowDirection;

	[NonSerialized]
	public Vector3 rightElbowDirection;

	[NonSerialized]
	public Vector3 lerpRightElbowDirection;

	public bool usingUpdatedIK;

	public bool canUseUpdatedIK;

	private Coroutine useUpdatedIKCoroutine;

	public Quaternion bodyOffsetRotation;

	public Quaternion leanOffsetRotation = Quaternion.identity;

	public OVRSkeleton skeleton;

	private Transform[] boneXforms;

	[NonSerialized]
	public Quaternion bodyInitialRot;

	public Transform projectedBodyRotation;

	public Transform projectedLeftShoulderPosition;

	public Transform projectedRightShoulderPosition;

	[NonSerialized]
	public VRRig myRig;

	public float biasDistance = 0.2f;

	private VRRigAnchorOverrides anchorOverrides;

	private Coroutine calibrateCoroutine;

	private bool calibrating;

	private bool hasLeftOverride;

	private Vector3 leftOverrideWorldPos;

	private bool hasRightOverride;

	private Vector3 rightOverrideWorldPos;

	[NonSerialized]
	public Vector3 renderDisplacement;

	private Transform body;

	private Transform leftArmUpper;

	private Transform leftArmLower;

	private Transform rightArmUpper;

	private Transform rightArmLower;
}
