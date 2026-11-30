using System;
using Photon.Pun;
using UnityEngine;

namespace GorillaNetworking
{
	public class SubCosmeticCycleController : MonoBehaviour
	{
		private CosmeticCollectionDisplay Display
		{
			get
			{
				if (this.display == null)
				{
					this.display = base.GetComponentInChildren<CosmeticCollectionDisplay>();
				}
				return this.display;
			}
		}

		public CosmeticsController.CosmeticItem? ActiveCollectable
		{
			get
			{
				CosmeticCollectionDisplay cosmeticCollectionDisplay = this.Display;
				if (cosmeticCollectionDisplay == null)
				{
					return null;
				}
				return cosmeticCollectionDisplay.ActiveCollectable;
			}
		}

		public int ActiveIndex
		{
			get
			{
				CosmeticCollectionDisplay cosmeticCollectionDisplay = this.Display;
				if (cosmeticCollectionDisplay == null)
				{
					return 0;
				}
				return cosmeticCollectionDisplay.ActiveIndex;
			}
		}

		public int Count
		{
			get
			{
				CosmeticCollectionDisplay cosmeticCollectionDisplay = this.Display;
				if (cosmeticCollectionDisplay == null)
				{
					return 0;
				}
				return cosmeticCollectionDisplay.Count;
			}
		}

		private bool HasAuthority
		{
			get
			{
				return this.Display != null && this.Display.IsLocal;
			}
		}

		public string GetAppliedCosmeticID()
		{
			CosmeticsController.CosmeticItem? cosmeticItem;
			return ((this.ActiveCollectable != null) ? cosmeticItem.GetValueOrDefault().appliedCosmeticPlayFabID : null) ?? string.Empty;
		}

		public void CycleForward()
		{
			if (!this.HasAuthority || this.Display.Count <= 1)
			{
				return;
			}
			int num = (this.Display.ActiveIndex + 1) % this.Display.Count;
			this.Display.SetActiveIndex(num);
			this.SendStateRPC();
		}

		public void CycleBackward()
		{
			if (!this.HasAuthority || this.Display.Count <= 1)
			{
				return;
			}
			int num = (this.Display.ActiveIndex - 1 + this.Display.Count) % this.Display.Count;
			this.Display.SetActiveIndex(num);
			this.SendStateRPC();
		}

		public void CycleRandom()
		{
			if (!this.HasAuthority || this.Display.Count <= 1)
			{
				return;
			}
			int num;
			do
			{
				num = Random.Range(0, this.Display.Count);
			}
			while (num == this.Display.ActiveIndex);
			this.Display.SetActiveIndex(num);
			this.SendStateRPC();
		}

		public void SetIndex(int index)
		{
			if (!this.HasAuthority)
			{
				return;
			}
			this.Display.SetActiveIndex(index);
			this.SendStateRPC();
		}

		public void SetDisplayVisible(bool visible)
		{
			CosmeticCollectionDisplay cosmeticCollectionDisplay = this.Display;
			if (cosmeticCollectionDisplay == null)
			{
				return;
			}
			cosmeticCollectionDisplay.SetVisible(visible);
		}

		public void Equip(int canonicalIndex)
		{
			if (!this.HasAuthority)
			{
				return;
			}
			if (this.Display.SetEquippedAtCanonical(canonicalIndex, true))
			{
				this.SendStateRPC();
			}
		}

		public void Unequip(int canonicalIndex)
		{
			if (!this.HasAuthority)
			{
				return;
			}
			if (this.Display.SetEquippedAtCanonical(canonicalIndex, false))
			{
				this.SendStateRPC();
			}
		}

		public void EquipActive()
		{
			if (!this.HasAuthority)
			{
				return;
			}
			int activeCanonicalIndex = this.Display.ActiveCanonicalIndex;
			if (activeCanonicalIndex >= 0 && this.Display.SetEquippedAtCanonical(activeCanonicalIndex, true))
			{
				this.SendStateRPC();
			}
		}

		public void UnequipActive()
		{
			if (!this.HasAuthority)
			{
				return;
			}
			int activeCanonicalIndex = this.Display.ActiveCanonicalIndex;
			if (activeCanonicalIndex >= 0 && this.Display.SetEquippedAtCanonical(activeCanonicalIndex, false))
			{
				this.SendStateRPC();
			}
		}

		public void EquipAll()
		{
			if (!this.HasAuthority)
			{
				return;
			}
			this.Display.SetVisibleMask(-1);
			this.SendStateRPC();
		}

		public void UnequipAll()
		{
			if (!this.HasAuthority)
			{
				return;
			}
			this.Display.SetVisibleMask(0);
			this.SendStateRPC();
		}

		public bool IsEquipped(int canonicalIndex)
		{
			return this.Display != null && this.Display.IsEquippedAtCanonical(canonicalIndex);
		}

		public void BroadcastSignal(int signal)
		{
			if (!this.HasAuthority)
			{
				return;
			}
			this.BroadcastSignalLocal(signal);
			this.SendBroadcastSignalRPC(signal);
		}

		public void ReceiveNetworkSignal(int signal)
		{
			if (!this.receiveSignalLimiter.CheckCallTime(Time.time))
			{
				return;
			}
			this.BroadcastSignalLocal(signal);
		}

		public void BroadcastSignalLocal(int signal)
		{
			SubCosmeticSignalReceiver[] componentsInChildren = base.GetComponentsInChildren<SubCosmeticSignalReceiver>(true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				if (componentsInChildren[i] != null)
				{
					componentsInChildren[i].ReceiveSignal(signal);
				}
			}
		}

		private void SendBroadcastSignalRPC(int signal)
		{
			if (!this.syncBroadcastOverNetwork)
			{
				return;
			}
			if (this.Display == null || !this.Display.IsLocal)
			{
				return;
			}
			CosmeticCollectionDisplay cosmeticCollectionDisplay = this.Display;
			string text = ((cosmeticCollectionDisplay != null) ? cosmeticCollectionDisplay.ParentPlayFabID : null);
			if (string.IsNullOrEmpty(text) || text.Length < 5)
			{
				return;
			}
			if (!NetworkSystem.Instance.InRoom)
			{
				return;
			}
			int num = (int)(text[0] - 'A' + '\u001a' * (text[1] - 'A' + '\u001a' * (text[2] - 'A' + '\u001a' * (text[3] - 'A' + '\u001a' * (text[4] - 'A')))));
			GorillaTagger.Instance.myVRRig.SendRPC("RPC_BroadcastSubCosmeticSignal", RpcTarget.Others, new object[] { new int[] { num, signal } });
		}

		private void SendStateRPC()
		{
			if (!this.syncCycleOverNetwork)
			{
				return;
			}
			if (this.Display == null || !this.Display.IsLocal)
			{
				return;
			}
			CosmeticCollectionDisplay cosmeticCollectionDisplay = this.Display;
			string text = ((cosmeticCollectionDisplay != null) ? cosmeticCollectionDisplay.ParentPlayFabID : null);
			if (string.IsNullOrEmpty(text) || text.Length < 5)
			{
				return;
			}
			if (!NetworkSystem.Instance.InRoom)
			{
				return;
			}
			int num = this.Display.ActiveIndex;
			CosmeticsController.CosmeticItem? activeCollectable = this.Display.ActiveCollectable;
			if (activeCollectable != null && CosmeticsController.hasInstance)
			{
				int canonicalCollectableIndex = CosmeticsController.instance.GetCanonicalCollectableIndex(text, activeCollectable.Value.itemName);
				if (canonicalCollectableIndex >= 0)
				{
					num = canonicalCollectableIndex;
				}
			}
			int visibleMask = this.Display.VisibleMask;
			int num2 = (int)(text[0] - 'A' + '\u001a' * (text[1] - 'A' + '\u001a' * (text[2] - 'A' + '\u001a' * (text[3] - 'A' + '\u001a' * (text[4] - 'A')))));
			GorillaTagger.Instance.myVRRig.SendRPC("RPC_SetCollectionCycleIndex", RpcTarget.Others, new object[] { new int[] { num2, num, visibleMask } });
		}

		[SerializeField]
		private bool syncCycleOverNetwork = true;

		[SerializeField]
		private bool syncBroadcastOverNetwork = true;

		private CosmeticCollectionDisplay display;

		private readonly CallLimiter receiveSignalLimiter = new CallLimiter(10, 1f, 0.5f);
	}
}
