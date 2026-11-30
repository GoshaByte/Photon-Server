using System;
using System.Collections.Generic;
using GorillaLocomotion;
using GorillaLocomotion.Climbing;
using UnityEngine;

[AddComponentMenu("GorillaTag/Seasonal/Tentacle Tracker")]
public class TentacleTracker : MonoBehaviour
{
	public VRRig currentTargetRig { get; private set; }

	private void OnEnable()
	{
		this.tracking = true;
		this.testTriggersRemaining.Clear();
		this.testTriggersRemaining.AddRange(this.testTriggers);
		this.currentTargetRig = null;
		this.currentTargetIsLocal = false;
	}

	public void BeginGrab(VRRig targetRig, bool isLocalPlayer)
	{
		if (targetRig == null)
		{
			return;
		}
		base.gameObject.SetActive(true);
		this.tracking = true;
		this.currentTargetRig = targetRig;
		this.currentTargetIsLocal = isLocalPlayer;
		this.testTriggersRemaining.Clear();
		this.testTriggersRemaining.AddRange(this.testTriggers);
	}

	public void Anim_OnReachEnded()
	{
		this.animator.SetTrigger(this.testTriggersRemaining[0]);
		this.testTriggersRemaining.RemoveAt(0);
		if (this.currentTargetIsLocal)
		{
			GTPlayer.Instance.BeginClimbing(this.climbable, EquipmentInteractor.instance.BodyClimber, null);
			EquipmentInteractor.instance.BodyClimber.SetCanRelease(false);
			this.tracking = false;
		}
	}

	private void Update()
	{
		if (!this.tracking)
		{
			return;
		}
		Vector3 vector = ((this.currentTargetRig != null && !this.currentTargetIsLocal) ? this.currentTargetRig.head.rigTarget.position : GTPlayer.Instance.mainCamera.transform.position);
		Vector3 vector2 = vector - this.anchorPoint.position;
		float magnitude = vector2.magnitude;
		if (magnitude < 0.001f)
		{
			return;
		}
		Vector3 vector3 = vector2 / magnitude;
		Vector3 normalized = (this.playerRefPoint.localPosition - this.anchorRefPoint.localPosition).normalized;
		base.transform.rotation = Quaternion.LookRotation(vector3) * Quaternion.Inverse(Quaternion.LookRotation(normalized));
		base.transform.position += vector - this.playerRefPoint.position;
	}

	public void TestDrop()
	{
		if (this.currentTargetRig == null || this.currentTargetIsLocal)
		{
			EquipmentInteractor.instance.BodyClimber.SetCanRelease(true);
			GTPlayer.Instance.EndClimbing(EquipmentInteractor.instance.BodyClimber, false, false);
		}
		this.currentTargetRig = null;
		this.currentTargetIsLocal = false;
		this.tracking = true;
	}

	public void TestDisappear()
	{
		base.gameObject.SetActive(false);
	}

	[SerializeField]
	private Transform anchorPoint;

	[SerializeField]
	private Transform anchorRefPoint;

	[SerializeField]
	private Transform playerRefPoint;

	[SerializeField]
	private Animator animator;

	[SerializeField]
	private GorillaClimbable climbable;

	[SerializeField]
	private string[] testTriggers;

	private List<string> testTriggersRemaining = new List<string>();

	private bool tracking = true;

	private bool currentTargetIsLocal;
}
