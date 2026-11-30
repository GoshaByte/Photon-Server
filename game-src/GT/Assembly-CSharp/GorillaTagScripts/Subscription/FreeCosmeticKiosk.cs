using System;
using System.Collections;
using GorillaNetworking;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.Subscription
{
	public class FreeCosmeticKiosk : MonoBehaviourPun
	{
		private bool VimRequirementMet
		{
			get
			{
				return !this._vimRequired || SubscriptionManager.IsLocalSubscribed();
			}
		}

		private bool HasBeenClaimed
		{
			get
			{
				return CosmeticsController.instance.IsOwnedByPlayFabID(this._playfabId);
			}
		}

		private void OnEnable()
		{
			if (!this._initialized)
			{
				base.StartCoroutine(this.InitializeCoroutine());
			}
		}

		private void OnDisable()
		{
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Remove(SubscriptionManager.OnLocalSubscriptionData, new Action(this.UpdateState));
			CosmeticsController instance = CosmeticsController.instance;
			instance.OnCosmeticsUpdated = (Action)Delegate.Remove(instance.OnCosmeticsUpdated, new Action(this.UpdateState));
		}

		private IEnumerator InitializeCoroutine()
		{
			while (CosmeticsController.instance == null || !CosmeticsController.instance.allCosmeticsDict_isInitialized)
			{
				yield return null;
			}
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Combine(SubscriptionManager.OnLocalSubscriptionData, new Action(this.UpdateState));
			CosmeticsController instance = CosmeticsController.instance;
			instance.OnCosmeticsUpdated = (Action)Delegate.Combine(instance.OnCosmeticsUpdated, new Action(this.UpdateState));
			if (!CosmeticsController.instance.allCosmeticsDict.TryGetValue(this._playfabId, out this._cosmeticItem))
			{
				Debug.LogError("No cosmetic found with playfab ID \"" + this._playfabId + "\".");
				Object.Destroy(this);
				yield break;
			}
			this.UpdateState();
			this._initialized = true;
			yield break;
		}

		public void OnHandScan(NetPlayer player)
		{
			if (!player.IsLocal || this.HasBeenClaimed || !this.VimRequirementMet || GorillaServer.Instance == null)
			{
				return;
			}
			GorillaServer.Instance.ClaimItem(this._playfabId, delegate(GorillaServer.ClaimItemResponse response)
			{
				this.OnSuccessfulRedeem(response, player);
			}, delegate(string error)
			{
				Debug.LogError(error.ToString());
			});
		}

		private void OnSuccessfulRedeem(GorillaServer.ClaimItemResponse response, NetPlayer player)
		{
			if (response.granted)
			{
				CosmeticsController.instance.UnlockItem(this._playfabId, false);
				CosmeticsController.instance.UpdateMyCosmetics();
				GorillaTagger.Instance.offlineVRRig.AddCosmetic(this._playfabId, 0);
				CosmeticsController.CosmeticItem itemFromDict = CosmeticsController.instance.GetItemFromDict(this._playfabId);
				if (itemFromDict.bundledItems != null)
				{
					foreach (string text in itemFromDict.bundledItems)
					{
						GorillaTagger.Instance.offlineVRRig.AddCosmetic(text, 0);
					}
				}
				CosmeticsController.instance.RefreshWardrobesAfterUnlockChange();
				this.TriggerCelebration(player);
				this.UpdateState(true);
			}
		}

		private void UpdateState()
		{
			this.UpdateState(false);
		}

		private void UpdateState(bool cosmeticGranted)
		{
			if (this._vimLogo != null)
			{
				this._vimLogo.SetActive(this._vimRequired);
			}
			this._claimLabel.text = ((this.HasBeenClaimed || cosmeticGranted) ? this._alreadyClaimedText : (this.VimRequirementMet ? this._toBeClaimedText : this._unclaimableText));
			this._nameLabel.text = this._cosmeticItem.overrideDisplayName;
		}

		private void UpdateState(NetPlayer _)
		{
			this.UpdateState();
		}

		[ContextMenu("Trigger Celebration")]
		private void TestTriggerCelebration()
		{
			this.TriggerCelebration(PhotonNetwork.LocalPlayer);
		}

		public void TriggerCelebration(NetPlayer redeemingPlayer)
		{
			if (!PhotonNetwork.InRoom)
			{
				return;
			}
			base.photonView.RPC("ActivateClaimVFX", RpcTarget.All, Array.Empty<object>());
		}

		[PunRPC]
		private void ActivateClaimVFX(PhotonMessageInfo info)
		{
			MonkeAgent.IncrementRPCCall(info, "ActivateClaimVFX");
			NetPlayer player = NetworkSystem.Instance.GetPlayer(info.Sender);
			RigContainer rigContainer;
			if (!VRRigCache.Instance.TryGetVrrig(player, out rigContainer))
			{
				return;
			}
			if (!rigContainer.Rig.fxSettings.callSettings[26].CallLimitSettings.CheckCallTime(Time.unscaledTime))
			{
				return;
			}
			UnityEvent onCosmeticRedeemed = this.OnCosmeticRedeemed;
			if (onCosmeticRedeemed == null)
			{
				return;
			}
			onCosmeticRedeemed.Invoke();
		}

		private void PlayClaimFX()
		{
			UnityEvent onCosmeticRedeemed = this.OnCosmeticRedeemed;
			if (onCosmeticRedeemed == null)
			{
				return;
			}
			onCosmeticRedeemed.Invoke();
		}

		[SerializeField]
		private bool _vimRequired = true;

		[SerializeField]
		private string _playfabId;

		[SerializeField]
		private string _toBeClaimedText = "HOLD TO CLAIM";

		[SerializeField]
		private string _alreadyClaimedText = "ALREADY CLAIMED";

		[SerializeField]
		private string _unclaimableText = "CANNOT CLAIM";

		[SerializeField]
		private TMP_Text _claimLabel;

		[SerializeField]
		private TMP_Text _nameLabel;

		[SerializeField]
		private GameObject _vimLogo;

		public UnityEvent OnCosmeticRedeemed;

		private CosmeticsController.CosmeticItem _cosmeticItem;

		private bool _initialized;
	}
}
