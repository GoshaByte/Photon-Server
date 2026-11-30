using System;
using System.Threading.Tasks;
using PlayFab;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GorillaNetworking.Store
{
	public class ATM_UI : MonoBehaviour
	{
		public string PurchaseLocation
		{
			get
			{
				return this.purchaseLocation;
			}
		}

		private void Start()
		{
			if (ATM_Manager.instance == null || ATM_Manager.instance.atmUIs.Contains(this))
			{
				return;
			}
			if (!this.memberCodeTitleDataKey.IsNullOrEmpty())
			{
				this.loadMemberCodeFromTitleDate(this.memberCodeTitleDataKey);
				return;
			}
			if (!this.memberCode.IsNullOrEmpty() && this.groupId != null)
			{
				ATM_Manager.instance.AddATM(this, new Tuple<string, string>(this.memberCode, this.groupId.Code));
				return;
			}
			ATM_Manager.instance.AddATM(this, null);
		}

		private async void loadMemberCodeFromTitleDate(string memberCodeTitleDataKey)
		{
			while (PlayFabTitleDataCache.Instance == null)
			{
				await Task.Yield();
			}
			PlayFabTitleDataCache.Instance.GetTitleData(memberCodeTitleDataKey, new Action<string>(this.onTD), new Action<PlayFabError>(this.onTDError), false);
		}

		private void onTD(string result)
		{
			if (result.Contains("$"))
			{
				string[] array = result.Split('$', StringSplitOptions.None);
				ATM_Manager.instance.AddATM(this, new Tuple<string, string>(array[0], array[1]));
				return;
			}
			if (this.groupId != null)
			{
				Debug.LogError(string.Concat(new string[]
				{
					"ATM_UI(",
					AssetUtils.GetGameObjectPath(base.gameObject),
					") :: Title Data missing group code. Using \"",
					result,
					"$",
					this.groupId.Code,
					"\". Expected format: \"<MemberCode>$<GroupCode>\" Got: \"",
					result,
					"\""
				}));
				ATM_Manager.instance.AddATM(this, new Tuple<string, string>(result, this.groupId.Code));
				return;
			}
			Debug.LogError(string.Concat(new string[]
			{
				"ATM_UI(",
				AssetUtils.GetGameObjectPath(base.gameObject),
				") :: Title Data missing group code. No code is set. Expected format: \"<MemberCode>$<GroupCode>\" Got: \"",
				result,
				"\""
			}));
			ATM_Manager.instance.AddATM(this, null);
		}

		private void onTDError(PlayFabError error)
		{
			Debug.LogError(string.Format("ATM_UI({0}) :: PlayFabError :: {1}", AssetUtils.GetGameObjectPath(base.gameObject), error));
			ATM_Manager.instance.AddATM(this, null);
		}

		public void SetCustomMapScene(Scene scene)
		{
			this.customMapScene = scene;
		}

		public bool IsFromCustomMapScene(Scene scene)
		{
			return this.customMapScene == scene;
		}

		internal void SetCreatorCodeTitle(string result)
		{
			if (this.creatorCodeTitle != null)
			{
				this.creatorCodeTitle.text = result;
			}
		}

		internal void SetCreatorCodeField(string v)
		{
			if (this.creatorCodeField != null)
			{
				this.creatorCodeField.text = v;
			}
		}

		internal void HideCreatorCode()
		{
			if (this.creatorCodeObject != null)
			{
				this.creatorCodeObject.SetActive(false);
			}
		}

		internal void ShowCreatorCode()
		{
			if (this.creatorCodeObject != null)
			{
				this.creatorCodeObject.SetActive(true);
			}
		}

		public TMP_Text atmText;

		public TMP_Text[] ATM_RightColumnButtonText;

		public TMP_Text[] ATM_RightColumnArrowText;

		[SerializeField]
		private string purchaseLocation;

		[SerializeField]
		private GameObject creatorCodeObject;

		[SerializeField]
		private TMP_Text creatorCodeTitle;

		[SerializeField]
		private TMP_Text creatorCodeField;

		[SerializeField]
		private string memberCode;

		[SerializeField]
		private NexusGroupId groupId;

		[SerializeField]
		private string memberCodeTitleDataKey;

		private Scene customMapScene;
	}
}
