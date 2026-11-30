using System;
using System.Collections.Generic;
using GorillaLocomotion;
using GorillaNetworking;
using GorillaTagScripts;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class FriendDisplay : MonoBehaviour
{
	public static int ConfiguredVimPageCount { get; private set; } = 0;

	public static int ConfiguredFreeExtraPageCount { get; private set; } = 1;

	private int totalPages
	{
		get
		{
			return 1 + this.freeExtraPageCount + this.vimPageCount;
		}
	}

	public int TotalCapacity
	{
		get
		{
			return 9 + (this.freeExtraPageCount + this.vimPageCount) * 9;
		}
	}

	public int VIMTotalCapacity
	{
		get
		{
			return this.vimPageCount * 9;
		}
	}

	public int FreeExtraTotalCapacity
	{
		get
		{
			return this.freeExtraPageCount * 9;
		}
	}

	public int VimPageCount
	{
		get
		{
			return this.vimPageCount;
		}
	}

	public bool InRemoveMode
	{
		get
		{
			return this.inRemoveMode;
		}
	}

	private void Awake()
	{
		FriendDisplay.ConfiguredVimPageCount = this.vimPageCount;
		FriendDisplay.ConfiguredFreeExtraPageCount = this.freeExtraPageCount;
	}

	private void Start()
	{
		this.InitFriendCards();
		this.InitLocalPlayerCard();
		this.UpdateLocalPlayerPrivacyButtons();
		this.triggerNotifier.TriggerEnterEvent += this.TriggerEntered;
		this.triggerNotifier.TriggerExitEvent += this.TriggerExited;
		NetworkSystem.Instance.OnJoinedRoomEvent += this.OnJoinedRoom;
		SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Combine(SubscriptionManager.OnLocalSubscriptionData, new Action(this.OnLocalSubscriptionChanged));
	}

	private void OnDestroy()
	{
		if (NetworkSystem.Instance != null)
		{
			NetworkSystem.Instance.OnJoinedRoomEvent -= this.OnJoinedRoom;
		}
		if (this.triggerNotifier != null)
		{
			this.triggerNotifier.TriggerEnterEvent -= this.TriggerEntered;
			this.triggerNotifier.TriggerExitEvent -= this.TriggerExited;
		}
		SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Remove(SubscriptionManager.OnLocalSubscriptionData, new Action(this.OnLocalSubscriptionChanged));
	}

	private void OnLocalSubscriptionChanged()
	{
		if (!this.localPlayerAtDisplay)
		{
			return;
		}
		this.GoToFriendPage(this._currentPage);
	}

	public void TriggerEntered(TriggerEventNotifier notifier, Collider other)
	{
		if (other == GTPlayer.Instance.headCollider)
		{
			FriendSystem.Instance.OnFriendListRefresh += this.OnGetFriendsReceived;
			FriendSystem.Instance.RefreshFriendsList();
			this.PopulateLocalPlayerCard();
			this.localPlayerAtDisplay = true;
			if (this.InRemoveMode)
			{
				this.ToggleRemoveFriendMode();
			}
		}
	}

	public void TriggerExited(TriggerEventNotifier notifier, Collider other)
	{
		if (other == GTPlayer.Instance.headCollider)
		{
			FriendSystem.Instance.OnFriendListRefresh -= this.OnGetFriendsReceived;
			this.ClearFriendCards();
			this.ClearLocalPlayerCard();
			this.ClearPageButtons();
			this.localPlayerAtDisplay = false;
			if (this.InRemoveMode)
			{
				this.ToggleRemoveFriendMode();
			}
		}
	}

	private void OnJoinedRoom()
	{
		this.Refresh();
	}

	private void Refresh()
	{
		if (this.localPlayerAtDisplay)
		{
			FriendSystem.Instance.RefreshFriendsList();
			this.PopulateLocalPlayerCard();
		}
	}

	public void LocalPlayerFullyVisiblePress()
	{
		FriendSystem.Instance.SetLocalPlayerPrivacy(FriendSystem.PlayerPrivacy.Visible);
		this.UpdateLocalPlayerPrivacyButtons();
		this.PopulateLocalPlayerCard();
	}

	public void LocalPlayerPublicOnlyPress()
	{
		FriendSystem.Instance.SetLocalPlayerPrivacy(FriendSystem.PlayerPrivacy.PublicOnly);
		this.UpdateLocalPlayerPrivacyButtons();
		this.PopulateLocalPlayerCard();
	}

	public void LocalPlayerFullyHiddenPress()
	{
		FriendSystem.Instance.SetLocalPlayerPrivacy(FriendSystem.PlayerPrivacy.Hidden);
		this.UpdateLocalPlayerPrivacyButtons();
		this.PopulateLocalPlayerCard();
	}

	private void UpdateLocalPlayerPrivacyButtons()
	{
		FriendSystem.PlayerPrivacy localPlayerPrivacy = FriendSystem.Instance.LocalPlayerPrivacy;
		this.SetButtonAppearance(this._localPlayerFullyVisibleButton, localPlayerPrivacy == FriendSystem.PlayerPrivacy.Visible);
		this.SetButtonAppearance(this._localPlayerPublicOnlyButton, localPlayerPrivacy == FriendSystem.PlayerPrivacy.PublicOnly);
		this.SetButtonAppearance(this._localPlayerFullyHiddenButton, localPlayerPrivacy == FriendSystem.PlayerPrivacy.Hidden);
	}

	private void UpdatePageButtons(int selectedPage)
	{
		int count = FriendBackendController.Instance.FriendsList.Count;
		bool flag = SubscriptionManager.IsLocalSubscribed();
		int num = 1 + this.freeExtraPageCount;
		int num2 = 9 + this.freeExtraPageCount * 9;
		bool flag2 = this.freeExtraPageCount > 0;
		int num3 = Mathf.Min(this.totalPages, this.PageButtons.Length);
		if (!flag2)
		{
			for (int i = num; i < num3; i++)
			{
				int num4 = i - num;
				bool flag3 = count > num2 + num4 * 9;
				if (flag || flag3)
				{
					flag2 = true;
					break;
				}
			}
		}
		for (int j = 0; j < this.PageButtons.Length; j++)
		{
			bool flag4;
			if (j >= num3)
			{
				flag4 = false;
			}
			else if (j == 0)
			{
				flag4 = flag2;
			}
			else if (j < num)
			{
				flag4 = true;
			}
			else
			{
				int num5 = j - num;
				bool flag5 = count > num2 + num5 * 9;
				flag4 = flag || flag5;
			}
			if (flag4)
			{
				this.SetPageButtonAppearance(this.PageButtons[j], (j == selectedPage) ? FriendDisplay.ButtonState.Active : FriendDisplay.ButtonState.Default);
			}
			else
			{
				this.HidePageButton(this.PageButtons[j]);
			}
		}
	}

	private void SetButtonAppearance(MeshRenderer buttonRenderer, bool active)
	{
		this.SetButtonAppearance(buttonRenderer, active ? FriendDisplay.ButtonState.Active : FriendDisplay.ButtonState.Default);
	}

	private void SetButtonAppearance(MeshRenderer buttonRenderer, FriendDisplay.ButtonState state)
	{
		Material[] array;
		switch (state)
		{
		case FriendDisplay.ButtonState.Default:
			array = this._buttonDefaultMaterials;
			break;
		case FriendDisplay.ButtonState.Active:
			array = this._buttonActiveMaterials;
			break;
		case FriendDisplay.ButtonState.Alert:
			array = this._buttonAlertMaterials;
			break;
		default:
			throw new ArgumentOutOfRangeException("state", state, null);
		}
		buttonRenderer.sharedMaterials = array;
	}

	private void ClearPageButtons()
	{
		for (int i = 0; i < this.PageButtons.Length; i++)
		{
			this.HidePageButton(this.PageButtons[i]);
		}
	}

	private void HidePageButton(MeshRenderer buttonRenderer)
	{
		buttonRenderer.enabled = false;
		buttonRenderer.GetComponent<BoxCollider>().enabled = false;
		buttonRenderer.transform.localPosition = new Vector3(buttonRenderer.transform.localPosition.x, buttonRenderer.transform.localPosition.y, this.pageButtonInactiveZPos);
	}

	private void SetPageButtonAppearance(MeshRenderer buttonRenderer, FriendDisplay.ButtonState state)
	{
		buttonRenderer.enabled = true;
		buttonRenderer.GetComponent<BoxCollider>().enabled = true;
		Material[] array;
		switch (state)
		{
		case FriendDisplay.ButtonState.Default:
			array = this._pageButtonDefaultMaterials;
			break;
		case FriendDisplay.ButtonState.Active:
			array = this._pageButtonActiveMaterials;
			break;
		case FriendDisplay.ButtonState.Alert:
			array = this._pageButtonAlerttMaterials;
			break;
		default:
			throw new ArgumentOutOfRangeException("state", state, null);
		}
		buttonRenderer.sharedMaterials = array;
		Vector3 localPosition = buttonRenderer.transform.localPosition;
		buttonRenderer.transform.localPosition = new Vector3(localPosition.x, localPosition.y, this.pageButtonActiveZPos);
	}

	public void ToggleRemoveFriendMode()
	{
		this.inRemoveMode = !this.inRemoveMode;
		FriendCard[] array = this.friendCards;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].SetRemoveEnabled(this.inRemoveMode);
		}
		this.SetButtonAppearance(this._removeFriendButton, this.inRemoveMode ? FriendDisplay.ButtonState.Alert : FriendDisplay.ButtonState.Default);
	}

	private void InitFriendCards()
	{
		float num = this.gridWidth / (float)this.gridDimension;
		float num2 = this.gridHeight / (float)this.gridDimension;
		Vector3 right = this.gridRoot.right;
		Vector3 vector = -this.gridRoot.up;
		Vector3 vector2 = this.gridRoot.position - right * (this.gridWidth * 0.5f - num * 0.5f) - vector * (this.gridHeight * 0.5f - num2 * 0.5f);
		int num3 = 0;
		int num4 = 0;
		for (int i = 0; i < this.gridDimension; i++)
		{
			for (int j = 0; j < this.gridDimension; j++)
			{
				FriendCard friendCard = this.friendCards[num4];
				friendCard.gameObject.SetActive(true);
				friendCard.transform.localScale = Vector3.one * (num / friendCard.Width);
				friendCard.transform.position = vector2 + right * num * (float)j + vector * num2 * (float)i;
				friendCard.transform.rotation = this.gridRoot.transform.rotation;
				friendCard.Init(this);
				friendCard.SetButton(this._friendCardButtons[num3++], this._buttonDefaultMaterials, this._buttonActiveMaterials, this._buttonAlertMaterials, this._friendCardButtonText[num4]);
				friendCard.SetEmpty();
				num4++;
			}
		}
	}

	public void RandomizeFriendCards()
	{
		for (int i = 0; i < this.friendCards.Length; i++)
		{
			this.friendCards[i].Randomize();
		}
	}

	private void ClearFriendCards()
	{
		for (int i = 0; i < this.friendCards.Length; i++)
		{
			this.friendCards[i].SetEmpty();
		}
	}

	public void OnGetFriendsReceived(List<FriendBackendController.Friend> friendsList)
	{
		this.UpdateLocalPlayerPrivacyButtons();
		this.PopulateLocalPlayerCard();
		this.GoToFriendPage(this._currentPage);
	}

	public void GoToFriendPage(int currentPage)
	{
		int num = Mathf.Min(this.totalPages, this.PageButtons.Length);
		if (currentPage < 0 || currentPage >= num)
		{
			currentPage = 0;
		}
		this._currentPage = currentPage;
		this.UpdatePageButtons(currentPage);
		for (int i = 0; i < this.friendCards.Length; i++)
		{
			this.friendCards[i].SetEmpty();
		}
		List<FriendBackendController.Friend> friendsList = FriendBackendController.Instance.FriendsList;
		int num2 = currentPage * this.cardsPerPage;
		int num3 = 9 + this.freeExtraPageCount * 9;
		for (int j = 0; j < this.friendCards.Length; j++)
		{
			int num4 = num2 + j;
			bool flag = num4 >= num3;
			if (num4 < friendsList.Count)
			{
				this.friendCards[j].Populate(friendsList[num4], flag);
			}
			else
			{
				this.friendCards[j].SetEmpty(flag);
			}
		}
	}

	private void InitLocalPlayerCard()
	{
		this._localPlayerCard.Init(this);
		this.ClearLocalPlayerCard();
	}

	private void PopulateLocalPlayerCard()
	{
		string text = PhotonNetworkController.Instance.CurrentRoomZone.GetName<GTZone>().ToUpper();
		this._localPlayerCard.SetName(NetworkSystem.Instance.LocalPlayer.NickName.ToUpper());
		if (!PhotonNetwork.InRoom || string.IsNullOrEmpty(NetworkSystem.Instance.RoomName) || NetworkSystem.Instance.RoomName.Length <= 0)
		{
			this._localPlayerCard.SetRoom("OFFLINE");
			this._localPlayerCard.SetZone("");
			return;
		}
		bool flag = GorillaComputer.instance != null && GorillaComputer.instance.IsVStumpRoomName(NetworkSystem.Instance.RoomName);
		bool flag2 = !NetworkSystem.Instance.SessionIsPrivate;
		if (FriendSystem.Instance.LocalPlayerPrivacy == FriendSystem.PlayerPrivacy.Hidden || (FriendSystem.Instance.LocalPlayerPrivacy == FriendSystem.PlayerPrivacy.PublicOnly && !flag2))
		{
			this._localPlayerCard.SetRoom("OFFLINE");
			this._localPlayerCard.SetZone("");
			return;
		}
		if (flag)
		{
			this._localPlayerCard.SetRoom(NetworkSystem.Instance.RoomName.Substring(1).ToUpper());
			this._localPlayerCard.SetZone("CUSTOM");
			return;
		}
		if (!flag2)
		{
			this._localPlayerCard.SetRoom(NetworkSystem.Instance.RoomName.ToUpper());
			this._localPlayerCard.SetZone("PRIVATE");
			return;
		}
		this._localPlayerCard.SetRoom(NetworkSystem.Instance.RoomName.ToUpper());
		this._localPlayerCard.SetZone(text);
	}

	private void ClearLocalPlayerCard()
	{
		this._localPlayerCard.SetEmpty();
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.white;
		float num = this.gridWidth * 0.5f;
		float num2 = this.gridHeight * 0.5f;
		float num3 = num;
		float num4 = num2;
		Vector3 vector = this.gridRoot.position + this.gridRoot.rotation * new Vector3(-num3, num4, 0f);
		Vector3 vector2 = this.gridRoot.position + this.gridRoot.rotation * new Vector3(num3, num4, 0f);
		Vector3 vector3 = this.gridRoot.position + this.gridRoot.rotation * new Vector3(-num3, -num4, 0f);
		Vector3 vector4 = this.gridRoot.position + this.gridRoot.rotation * new Vector3(num3, -num4, 0f);
		for (int i = 0; i <= this.gridDimension; i++)
		{
			float num5 = (float)i / (float)this.gridDimension;
			Vector3 vector5 = Vector3.Lerp(vector, vector2, num5);
			Vector3 vector6 = Vector3.Lerp(vector3, vector4, num5);
			Gizmos.DrawLine(vector5, vector6);
			Vector3 vector7 = Vector3.Lerp(vector, vector3, num5);
			Vector3 vector8 = Vector3.Lerp(vector2, vector4, num5);
			Gizmos.DrawLine(vector7, vector8);
		}
	}

	[FormerlySerializedAs("gridCenter")]
	[SerializeField]
	private FriendCard[] friendCards = new FriendCard[9];

	[SerializeField]
	private Transform gridRoot;

	[SerializeField]
	private float gridWidth = 2f;

	[SerializeField]
	private float gridHeight = 1f;

	[SerializeField]
	private int gridDimension = 3;

	[SerializeField]
	private TriggerEventNotifier triggerNotifier;

	[FormerlySerializedAs("_joinButtons")]
	[Header("Buttons")]
	[SerializeField]
	private GorillaPressableDelayButton[] _friendCardButtons;

	[SerializeField]
	private TextMeshProUGUI[] _friendCardButtonText;

	[SerializeField]
	private MeshRenderer _localPlayerFullyVisibleButton;

	[SerializeField]
	private MeshRenderer _localPlayerPublicOnlyButton;

	[SerializeField]
	private MeshRenderer _localPlayerFullyHiddenButton;

	[SerializeField]
	private MeshRenderer _removeFriendButton;

	[SerializeField]
	private FriendCard _localPlayerCard;

	[SerializeField]
	private MeshRenderer[] PageButtons;

	[SerializeField]
	private Material[] _buttonDefaultMaterials;

	[SerializeField]
	private Material[] _buttonActiveMaterials;

	[SerializeField]
	private Material[] _buttonAlertMaterials;

	[SerializeField]
	private Material[] _pageButtonDefaultMaterials;

	[SerializeField]
	private Material[] _pageButtonActiveMaterials;

	[SerializeField]
	private Material[] _pageButtonAlerttMaterials;

	public const int PageCapacity = 9;

	public const int VIMPageCapacity = 9;

	[SerializeField]
	private int freeExtraPageCount = 1;

	[SerializeField]
	private int vimPageCount;

	private int cardsPerPage = 9;

	[SerializeField]
	private float pageButtonInactiveZPos;

	[SerializeField]
	private float pageButtonActiveZPos;

	private MeshRenderer[] _joinButtonRenderers;

	private bool inRemoveMode;

	private bool localPlayerAtDisplay;

	private int _currentPage;

	public enum ButtonState
	{
		Default,
		Active,
		Alert
	}
}
