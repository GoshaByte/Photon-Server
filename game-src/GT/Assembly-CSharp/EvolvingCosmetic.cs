using System;
using DefaultNamespace;
using GorillaExtensions;
using GorillaLocomotion;
using GorillaNetworking;
using GorillaTag.CosmeticSystem;
using GorillaTagScripts;
using UnityEngine;
using UnityEngine.Events;

public class EvolvingCosmetic : MonoBehaviour, ICosmeticStateSync
{
	public int StateValue
	{
		get
		{
			return this.SelectedObjectIndex;
		}
	}

	public int SelectedObjectIndex { get; private set; } = -1;

	public string PlayfabId
	{
		get
		{
			return base.gameObject.name;
		}
	}

	private void Awake()
	{
		int num;
		if (EvolvingCosmeticSaveData.Instance.SelectedIndices.TryGetValue(this.PlayfabId, out num) && this.IsIndexAvailable(num))
		{
			this.SelectedObjectIndex = num;
			this.ActivateSelectedIndex();
		}
	}

	private void OnEnable()
	{
		if (this.m_parentRig == null)
		{
			VRRig vrrig = base.GetComponentInParent<VRRig>();
			if (vrrig == null)
			{
				if (base.GetComponentInParent<GTPlayer>() == null)
				{
					return;
				}
				vrrig = VRRig.LocalRig;
			}
			this.m_parentRig = vrrig;
		}
		if (this.m_parentRig == null)
		{
			return;
		}
		if (this.m_parentRig.isLocal)
		{
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Remove(SubscriptionManager.OnLocalSubscriptionData, new Action(this.UpdateDaysAccrued));
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Combine(SubscriptionManager.OnLocalSubscriptionData, new Action(this.UpdateDaysAccrued));
		}
		this._daysAccrued = new int?(0);
		this.UnselectAll();
		this.m_parentRig.reliableState.RegisterCosmeticStateSyncTarget(this.GetStateSyncSlot(), this);
		this.UpdateDaysAccrued();
	}

	private void UpdateDaysAccrued()
	{
		SubscriptionManager.SubscriptionDetails subscriptionDetails = SubscriptionManager.GetSubscriptionDetails(this.m_parentRig);
		switch (this.ageRule)
		{
		case EvolvingCosmetic.SubscriptionAgeRule.ItemAge:
			this._daysAccrued = new int?(this.m_parentRig.CheckCosmeticAge(base.name));
			break;
		case EvolvingCosmetic.SubscriptionAgeRule.MinItemSubscriptionAge:
			this._daysAccrued = new int?(Mathf.Min(subscriptionDetails.daysAccrued, this.m_parentRig.CheckCosmeticAge(base.name)));
			break;
		case EvolvingCosmetic.SubscriptionAgeRule.SubscriptionAge:
			this._daysAccrued = new int?(subscriptionDetails.daysAccrued);
			break;
		case EvolvingCosmetic.SubscriptionAgeRule.MinItemSubscriptionAgeActive:
			if (subscriptionDetails.active)
			{
				this._daysAccrued = new int?(Mathf.Min(subscriptionDetails.daysAccrued, this.m_parentRig.CheckCosmeticAge(base.name)));
			}
			break;
		case EvolvingCosmetic.SubscriptionAgeRule.SubscriptionAgeActive:
			if (subscriptionDetails.active)
			{
				this._daysAccrued = new int?(subscriptionDetails.daysAccrued);
			}
			break;
		}
		if (this._daysAccrued == null)
		{
			Debug.LogError("_daysAccrued was not set by end of OnEnable.");
			return;
		}
		int value = this._daysAccrued.Value;
		this.SelectedObjectIndex = this.FindAgeAwareIndex(value);
		this.ActivateSelectedIndex();
		UnityEvent<int> dispatchDaysOnEnable = this.DispatchDaysOnEnable;
		if (dispatchDaysOnEnable != null)
		{
			dispatchDaysOnEnable.Invoke(Mathf.Min(value, this.capDays));
		}
		if (this.maxDays > 0)
		{
			UnityEvent<float> dispatchDaysOnEnableNormalized = this.DispatchDaysOnEnableNormalized;
			if (dispatchDaysOnEnableNormalized == null)
			{
				return;
			}
			dispatchDaysOnEnableNormalized.Invoke(Mathf.Min((float)value / (float)this.maxDays, 1f) * (float)this.multiplier);
		}
	}

	private int FindAgeAwareIndex(int daysAccrued)
	{
		if (this.ageAwareGameObjects.Length == 0)
		{
			return -1;
		}
		if (this.ageAwareGameObjects[0].minActiveDays > daysAccrued)
		{
			return -1;
		}
		for (int i = 0; i < this.ageAwareGameObjects.Length; i++)
		{
			if (daysAccrued <= this.ageAwareGameObjects[i].maxActiveDays)
			{
				return i;
			}
		}
		return this.ageAwareGameObjects.Length - 1;
	}

	private void OnDisable()
	{
		if (this.m_parentRig.IsNull())
		{
			return;
		}
		if (this.m_parentRig.isLocal)
		{
			SubscriptionManager.OnLocalSubscriptionData = (Action)Delegate.Remove(SubscriptionManager.OnLocalSubscriptionData, new Action(this.UpdateDaysAccrued));
		}
		this.m_parentRig.reliableState.UnRegisterCosmeticStateSyncTarget(this.GetStateSyncSlot(), this);
	}

	private void ActivateSelectedIndex()
	{
		if (this.SelectedObjectIndex < 0)
		{
			this.UnselectAll();
			return;
		}
		if (!this.IsSelectedIndexAvailable())
		{
			return;
		}
		for (int i = 0; i < this.ageAwareGameObjects.Length; i++)
		{
			this.ageAwareGameObjects[i].gameObject.SetActive(i == this.SelectedObjectIndex);
		}
	}

	private bool IsSelectedIndexAvailable()
	{
		return this.IsIndexAvailable(this.SelectedObjectIndex);
	}

	private bool IsIndexAvailable(int index)
	{
		if (index < 0 || index >= this.ageAwareGameObjects.Length)
		{
			return false;
		}
		EvolvingCosmetic.AgeAwareGameObject ageAwareGameObject = this.ageAwareGameObjects[index];
		return this._daysAccrued.GetValueOrDefault() >= ageAwareGameObject.minActiveDays;
	}

	public void GoBack()
	{
		if (!this.CanGoBack())
		{
			return;
		}
		int selectedObjectIndex = this.SelectedObjectIndex;
		this.SelectedObjectIndex = selectedObjectIndex - 1;
		this.ActivateSelectedIndex();
	}

	public void GoForward()
	{
		if (!this.CanGoForward())
		{
			return;
		}
		int selectedObjectIndex = this.SelectedObjectIndex;
		this.SelectedObjectIndex = selectedObjectIndex + 1;
		this.ActivateSelectedIndex();
	}

	public void MatchStage(EvolvingCosmetic other)
	{
		while (this.SelectedObjectIndex > other.SelectedObjectIndex)
		{
			int num;
			if (!this.CanGoBack())
			{
				IL_0042:
				while (this.SelectedObjectIndex < other.SelectedObjectIndex && this.CanGoForward())
				{
					num = this.SelectedObjectIndex;
					this.SelectedObjectIndex = num + 1;
				}
				this.ActivateSelectedIndex();
				return;
			}
			num = this.SelectedObjectIndex;
			this.SelectedObjectIndex = num - 1;
		}
		goto IL_0042;
	}

	private void UnselectAll()
	{
		this.SelectedObjectIndex = -1;
		EvolvingCosmetic.AgeAwareGameObject[] array = this.ageAwareGameObjects;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].gameObject.SetActive(false);
		}
	}

	public bool CanGoBack()
	{
		return this.IsIndexAvailable(this.SelectedObjectIndex - 1);
	}

	public bool CanGoForward()
	{
		return this.IsIndexAvailable(this.SelectedObjectIndex + 1);
	}

	public void OnStateUpdate(int state)
	{
		if (!this.IsIndexAvailable(state))
		{
			return;
		}
		this.SelectedObjectIndex = state;
		this.ActivateSelectedIndex();
	}

	private VRRigReliableState.StateSyncSlots GetStateSyncSlot()
	{
		CosmeticSO cosmeticSOFromDisplayName = CosmeticsController.instance.GetCosmeticSOFromDisplayName(this.PlayfabId);
		CosmeticsController.CosmeticCategory value = cosmeticSOFromDisplayName.info.category.Value;
		if (value <= CosmeticsController.CosmeticCategory.Face)
		{
			if (value == CosmeticsController.CosmeticCategory.Hat)
			{
				return VRRigReliableState.StateSyncSlots.Hat;
			}
			if (value == CosmeticsController.CosmeticCategory.Face)
			{
				return VRRigReliableState.StateSyncSlots.Face;
			}
		}
		else
		{
			if (value == CosmeticsController.CosmeticCategory.Shirt)
			{
				return VRRigReliableState.StateSyncSlots.Shirt;
			}
			if (value == CosmeticsController.CosmeticCategory.Pants)
			{
				return VRRigReliableState.StateSyncSlots.Pants;
			}
		}
		throw new Exception(string.Format("Unhandled CosmeticCategory {0}", cosmeticSOFromDisplayName.info.category.Value));
	}

	[SerializeField]
	private EvolvingCosmetic.SubscriptionAgeRule ageRule;

	[SerializeField]
	private EvolvingCosmetic.AgeAwareGameObject[] ageAwareGameObjects;

	[SerializeField]
	private int capDays = 1;

	[SerializeField]
	private UnityEvent<int> DispatchDaysOnEnable;

	[SerializeField]
	private int maxDays = 1;

	[SerializeField]
	private int multiplier = 1;

	[SerializeField]
	private UnityEvent<float> DispatchDaysOnEnableNormalized;

	private int? _daysAccrued;

	private VRRig m_parentRig;

	private enum SubscriptionAgeRule
	{
		ItemAge,
		MinItemSubscriptionAge,
		SubscriptionAge,
		MinItemSubscriptionAgeActive,
		SubscriptionAgeActive
	}

	[Serializable]
	private struct AgeAwareGameObject
	{
		public GameObject gameObject;

		public int minActiveDays;

		public int maxActiveDays;

		public bool requireCurrentSubscription;
	}
}
