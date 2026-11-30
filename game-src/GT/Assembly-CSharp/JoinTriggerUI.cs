using System;
using GorillaNetworking;
using TMPro;
using UnityEngine;

public class JoinTriggerUI : MonoBehaviour
{
	public bool HasFriendCollider
	{
		get
		{
			return this.friendColliderResolved;
		}
	}

	public GorillaFriendCollider FriendJoinCollider
	{
		get
		{
			return this.friendCollider;
		}
	}

	private void Awake()
	{
		this.friendColliderResolved = this.friendColliderRef.TryResolve<GorillaFriendCollider>(out this.friendCollider) && this.friendCollider != null;
		this.joinTriggerResolved = this.joinTriggerRef.TryResolve<GorillaNetworkJoinTrigger>(out this.joinTrigger) && this.joinTrigger != null;
	}

	private void Start()
	{
		this.hasStarted = true;
		this.OnEnable();
	}

	private void OnEnable()
	{
		if (this.hasStarted && this.IsValid())
		{
			this.joinTrigger.RegisterUI(this);
			if (this.friendColliderResolved)
			{
				this.friendCollider.RegisterUI(this);
			}
		}
	}

	private void OnDisable()
	{
		if (this.IsValid())
		{
			this.joinTrigger.UnregisterUI(this);
			if (this.friendColliderResolved)
			{
				this.friendCollider.UnregisterUI();
			}
		}
	}

	public void TriggerUpdateUI()
	{
		if (this.IsValid())
		{
			this.joinTrigger.UpdateUI();
		}
	}

	public void SetState(JoinTriggerVisualState state, Func<string> oldZone, Func<string> newZone, Func<string> oldGameMode, Func<string> newGameMode)
	{
		switch (state)
		{
		case JoinTriggerVisualState.ConnectionError:
			this.milestoneRenderer.sharedMaterial = this.template.Milestone_Error;
			this.screenBGRenderer.sharedMaterial = this.template.ScreenBG_Error;
			this.screenText.text = (this.template.showFullErrorMessages ? GorillaScoreboardTotalUpdater.instance.offlineTextErrorString : this.template.ScreenText_Error);
			return;
		case JoinTriggerVisualState.AlreadyInRoom:
			this.milestoneRenderer.sharedMaterial = this.template.Milestone_AlreadyInRoom;
			this.screenBGRenderer.sharedMaterial = this.template.ScreenBG_AlreadyInRoom;
			this.screenText.text = this.template.ScreenText_AlreadyInRoom.GetText(oldZone, newZone, oldGameMode, newGameMode);
			return;
		case JoinTriggerVisualState.InPrivateRoom:
			this.milestoneRenderer.sharedMaterial = this.template.Milestone_InPrivateRoom;
			this.screenBGRenderer.sharedMaterial = this.template.ScreenBG_InPrivateRoom;
			this.screenText.text = this.template.ScreenText_InPrivateRoom.GetText(oldZone, newZone, oldGameMode, newGameMode);
			return;
		case JoinTriggerVisualState.NotConnectedSoloJoin:
			this.milestoneRenderer.sharedMaterial = this.template.Milestone_NotConnectedSoloJoin;
			this.screenBGRenderer.sharedMaterial = this.template.ScreenBG_NotConnectedSoloJoin;
			this.screenText.text = this.template.ScreenText_NotConnectedSoloJoin.GetText(oldZone, newZone, oldGameMode, newGameMode);
			return;
		case JoinTriggerVisualState.LeaveRoomAndSoloJoin:
			this.milestoneRenderer.sharedMaterial = this.template.Milestone_LeaveRoomAndSoloJoin;
			this.screenBGRenderer.sharedMaterial = this.template.ScreenBG_LeaveRoomAndSoloJoin;
			this.screenText.text = this.template.ScreenText_LeaveRoomAndSoloJoin.GetText(oldZone, newZone, oldGameMode, newGameMode);
			return;
		case JoinTriggerVisualState.LeaveRoomAndPartyJoin:
			this.milestoneRenderer.sharedMaterial = this.template.Milestone_LeaveRoomAndGroupJoin;
			this.screenBGRenderer.sharedMaterial = this.template.ScreenBG_LeaveRoomAndGroupJoin;
			this.screenText.text = this.template.ScreenText_LeaveRoomAndGroupJoin.GetText(oldZone, newZone, oldGameMode, newGameMode);
			return;
		case JoinTriggerVisualState.AbandonPartyAndSoloJoin:
			this.milestoneRenderer.sharedMaterial = this.template.Milestone_AbandonPartyAndSoloJoin;
			this.screenBGRenderer.sharedMaterial = this.template.ScreenBG_AbandonPartyAndSoloJoin;
			this.screenText.text = this.template.ScreenText_AbandonPartyAndSoloJoin.GetText(oldZone, newZone, oldGameMode, newGameMode);
			return;
		case JoinTriggerVisualState.ChangingGameModeSoloJoin:
			this.milestoneRenderer.sharedMaterial = this.template.Milestone_ChangingGameModeSoloJoin;
			this.screenBGRenderer.sharedMaterial = this.template.ScreenBG_ChangingGameModeSoloJoin;
			this.screenText.text = this.template.ScreenText_ChangingGameModeSoloJoin.GetText(oldZone, newZone, oldGameMode, newGameMode);
			return;
		default:
			return;
		}
	}

	private bool IsValid()
	{
		bool flag = this.joinTriggerResolved;
		return this.joinTriggerResolved;
	}

	[SerializeField]
	private XSceneRef joinTriggerRef;

	private GorillaNetworkJoinTrigger joinTrigger;

	private bool joinTriggerResolved;

	[SerializeField]
	private XSceneRef friendColliderRef;

	private GorillaFriendCollider friendCollider;

	private bool friendColliderResolved;

	[SerializeField]
	private MeshRenderer milestoneRenderer;

	[SerializeField]
	private MeshRenderer screenBGRenderer;

	[SerializeField]
	private TextMeshPro screenText;

	[SerializeField]
	private JoinTriggerUITemplate template;

	private bool hasStarted;
}
