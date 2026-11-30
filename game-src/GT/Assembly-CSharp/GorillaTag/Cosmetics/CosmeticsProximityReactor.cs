using System;
using System.Collections.Generic;
using GorillaTag.CosmeticSystem;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace GorillaTag.Cosmetics
{
	public class CosmeticsProximityReactor : MonoBehaviour, ISpawnable
	{
		public bool IsMatched { get; set; }

		private VRRig MyRig { get; set; }

		public VRRig GetOwnerRig()
		{
			return this.MyRig;
		}

		public bool IsSpawned { get; set; }

		public ECosmeticSelectSide CosmeticSelectedSide { get; set; }

		public bool IsBelow
		{
			get
			{
				using (List<CosmeticsProximityReactor.InteractionSetting>.Enumerator enumerator = this.blocks.GetEnumerator())
				{
					while (enumerator.MoveNext())
					{
						if (enumerator.Current.wasBelow)
						{
							return true;
						}
					}
				}
				return false;
			}
		}

		public void OnSpawn(VRRig rig)
		{
			if (this.MyRig == null)
			{
				this.MyRig = rig;
			}
		}

		public void OnDespawn()
		{
		}

		private void Start()
		{
			this.IsMatched = false;
			if (CosmeticsProximityReactorManager.Instance != null)
			{
				CosmeticsProximityReactorManager.Instance.Register(this);
			}
		}

		private void OnEnable()
		{
			if (this.MyRig == null)
			{
				this.MyRig = base.GetComponentInParent<VRRig>();
			}
			if (CosmeticsProximityReactorManager.Instance != null)
			{
				CosmeticsProximityReactorManager.Instance.Register(this);
			}
		}

		private void OnDisable()
		{
			if (CosmeticsProximityReactorManager.Instance)
			{
				CosmeticsProximityReactorManager.Instance.Unregister(this);
			}
		}

		public void ResetProximityState()
		{
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				interactionSetting.wasBelow = false;
				interactionSetting.isMatched = false;
				interactionSetting.lastBelowRig = null;
			}
			this.IsMatched = false;
		}

		public IReadOnlyList<string> GetTypes()
		{
			List<string> sharedKeysCache = CosmeticsProximityReactorManager.SharedKeysCache;
			sharedKeysCache.Clear();
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic)
				{
					if (interactionSetting.interactionKeys != null)
					{
						foreach (string text in interactionSetting.interactionKeys)
						{
							if (!string.IsNullOrEmpty(text) && !sharedKeysCache.Contains(text))
							{
								sharedKeysCache.Add(text);
							}
						}
					}
					if (interactionSetting.listenerKeys != null)
					{
						foreach (string text2 in interactionSetting.listenerKeys)
						{
							if (!string.IsNullOrEmpty(text2) && !sharedKeysCache.Contains(text2))
							{
								sharedKeysCache.Add(text2);
							}
						}
					}
				}
			}
			return sharedKeysCache;
		}

		public bool IsGorillaBody()
		{
			return this.itemKind == CosmeticsProximityReactor.ItemKind.GorillaBody;
		}

		public bool IsCosmeticItem()
		{
			return this.itemKind == CosmeticsProximityReactor.ItemKind.Cosmetic;
		}

		public bool AcceptsAnySource()
		{
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.GorillaBodyToCosmetic && interactionSetting.gorillaBodyMask != CosmeticsProximityReactor.GorillaBodyPart.None)
				{
					return true;
				}
			}
			return false;
		}

		public bool AcceptsThisSource(CosmeticsProximityReactor.GorillaBodyPart kind)
		{
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.GorillaBodyToCosmetic && interactionSetting.AcceptsGorillaBodyPart(kind))
				{
					return true;
				}
			}
			return false;
		}

		public float GetCosmeticPairThresholdWith(CosmeticsProximityReactor other, out bool any)
		{
			any = false;
			float num = float.MaxValue;
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic && interactionSetting.AllowsRig(this.MyRig, other.MyRig))
				{
					foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting2 in other.blocks)
					{
						if (interactionSetting2.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic && interactionSetting2.AllowsRig(other.MyRig, this.MyRig) && interactionSetting.CanTriggerFrom(interactionSetting2))
						{
							any = true;
							if (interactionSetting.proximityThreshold < num)
							{
								num = interactionSetting.proximityThreshold;
							}
						}
					}
				}
			}
			return num;
		}

		public float GetSourceThresholdFor(CosmeticsProximityReactor gorillaBody, out bool any)
		{
			any = false;
			float num = float.MaxValue;
			CosmeticsProximityReactor.GorillaBodyPart gorillaBodyPart = gorillaBody.gorillaBodyParts;
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.GorillaBodyToCosmetic && interactionSetting.AcceptsGorillaBodyPart(gorillaBodyPart) && interactionSetting.AllowsRig(this.MyRig, gorillaBody.MyRig))
				{
					any = true;
					if (interactionSetting.proximityThreshold < num)
					{
						num = interactionSetting.proximityThreshold;
					}
				}
			}
			return num;
		}

		public void OnCosmeticBelowWith(CosmeticsProximityReactor other, Vector3 contact)
		{
			float time = Time.time;
			bool flag = false;
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic && interactionSetting.AllowsRig(this.MyRig, other.MyRig))
				{
					bool flag2 = false;
					foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting2 in other.blocks)
					{
						if (interactionSetting2.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic && interactionSetting2.AllowsRig(other.MyRig, this.MyRig) && interactionSetting.CanTriggerFrom(interactionSetting2))
						{
							flag2 = true;
							break;
						}
					}
					if (flag2)
					{
						interactionSetting.FireBelow(this.MyRig, contact, time, null);
						if (interactionSetting.wasBelow)
						{
							interactionSetting.isMatched = true;
							flag = true;
						}
					}
				}
			}
			if (flag)
			{
				this.IsMatched = true;
			}
		}

		public void WhileCosmeticBelowWith(CosmeticsProximityReactor other, Vector3 contact)
		{
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic && interactionSetting.isMatched && interactionSetting.AllowsRig(this.MyRig, other.MyRig))
				{
					bool flag = false;
					foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting2 in other.blocks)
					{
						if (interactionSetting2.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic && interactionSetting2.AllowsRig(other.MyRig, this.MyRig) && interactionSetting.CanTriggerFrom(interactionSetting2))
						{
							flag = true;
							break;
						}
					}
					if (flag)
					{
						interactionSetting.FireWhile(this.MyRig, contact, null);
					}
				}
			}
		}

		public void OnCosmeticAboveAll()
		{
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic && interactionSetting.isMatched)
				{
					interactionSetting.FireAbove(this.MyRig);
				}
			}
			this.RefreshAggregateMatched();
		}

		public void OnSourceBelow(Vector3 contact, CosmeticsProximityReactor.GorillaBodyPart kind, VRRig sourceRig)
		{
			float time = Time.time;
			bool flag = false;
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.GorillaBodyToCosmetic && interactionSetting.AcceptsGorillaBodyPart(kind) && interactionSetting.AllowsRig(this.MyRig, sourceRig))
				{
					interactionSetting.FireBelow(this.MyRig, contact, time, sourceRig);
					if (interactionSetting.wasBelow)
					{
						interactionSetting.isMatched = true;
						flag = true;
					}
				}
			}
			if (flag)
			{
				this.RefreshAggregateMatched();
			}
		}

		public void WhileSourceBelow(Vector3 contact, CosmeticsProximityReactor.GorillaBodyPart kind, VRRig sourceRig)
		{
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.GorillaBodyToCosmetic && interactionSetting.AcceptsGorillaBodyPart(kind) && interactionSetting.isMatched && interactionSetting.AllowsRig(this.MyRig, sourceRig))
				{
					interactionSetting.FireWhile(this.MyRig, contact, sourceRig);
				}
			}
		}

		public void OnSourceAboveAll()
		{
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.GorillaBodyToCosmetic && interactionSetting.isMatched)
				{
					interactionSetting.FireAbove(this.MyRig);
				}
			}
			this.RefreshAggregateMatched();
		}

		public bool HasAnyCosmeticMatch()
		{
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic && interactionSetting.isMatched)
				{
					return true;
				}
			}
			return false;
		}

		private bool HasAnyGorillaBodyPartMatch()
		{
			foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in this.blocks)
			{
				if (interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.GorillaBodyToCosmetic && interactionSetting.isMatched)
				{
					return true;
				}
			}
			return false;
		}

		public void RefreshAggregateMatched()
		{
			this.IsMatched = this.HasAnyCosmeticMatch() || this.HasAnyGorillaBodyPartMatch();
		}

		[Tooltip("Is this object a Cosmetic or a gorilla body part like hand? (gorilla body slot is reserved for Gorilla Player Networked)")]
		public CosmeticsProximityReactor.ItemKind itemKind;

		[FormerlySerializedAs("sourceKinds")]
		public CosmeticsProximityReactor.GorillaBodyPart gorillaBodyParts;

		public List<CosmeticsProximityReactor.InteractionSetting> blocks = new List<CosmeticsProximityReactor.InteractionSetting>();

		[Tooltip("If enabled, this cosmetic ignores other instances that share the same PlayFabID.")]
		public bool ignoreSameCosmeticInstances;

		public string PlayFabID = "";

		[Tooltip("If collider is not assigned, we will use the position of this object to find the distance between two cosmetic/body part")]
		public Collider collider;

		private RubberDuckEvents _events;

		public enum ItemKind
		{
			Cosmetic,
			GorillaBody
		}

		[Flags]
		public enum GorillaBodyPart
		{
			None = 0,
			HandLeft = 1,
			HandRight = 2,
			Mouth = 4
		}

		public enum InteractionMode
		{
			CosmeticToCosmetic,
			CosmeticToEnvironment,
			GorillaBodyToCosmetic
		}

		public enum TargetType
		{
			Owner,
			Others,
			All
		}

		[Serializable]
		public class InteractionSetting
		{
			public bool IsCosmeticToCosmetic()
			{
				return this.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic;
			}

			public bool IsCosmeticToEnvironment()
			{
				return this.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToEnvironment;
			}

			public bool IsGorillaBodyToCosmetic()
			{
				return this.mode == CosmeticsProximityReactor.InteractionMode.GorillaBodyToCosmetic;
			}

			public bool AcceptsGorillaBodyPart(CosmeticsProximityReactor.GorillaBodyPart kind)
			{
				return this.mode == CosmeticsProximityReactor.InteractionMode.GorillaBodyToCosmetic && (this.gorillaBodyMask & kind) > CosmeticsProximityReactor.GorillaBodyPart.None;
			}

			public bool CanTriggerFrom(CosmeticsProximityReactor.InteractionSetting other)
			{
				if (this.mode != CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic || other == null || other.mode != CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic)
				{
					return false;
				}
				if (other.interactionKeys == null || other.interactionKeys.Count == 0)
				{
					return false;
				}
				if (this.ignoreKeys != null && this.ignoreKeys.Count > 0)
				{
					foreach (string text in other.interactionKeys)
					{
						if (!string.IsNullOrEmpty(text) && this.ignoreKeys.Contains(text))
						{
							return false;
						}
					}
				}
				foreach (string text2 in other.interactionKeys)
				{
					if (!string.IsNullOrEmpty(text2))
					{
						if (this.interactionKeys != null && this.interactionKeys.Contains(text2))
						{
							return true;
						}
						if (this.listenerKeys != null && this.listenerKeys.Contains(text2))
						{
							return true;
						}
					}
				}
				return false;
			}

			public bool CanPlay(float now)
			{
				return now - this.lastEffectTime >= this.cooldownTime;
			}

			public void FireBelow(VRRig rig, Vector3 contact, float now, VRRig sourceRig = null)
			{
				if (!this.wasBelow && this.CanPlay(now))
				{
					if (rig != null && rig.isLocal)
					{
						UnityEvent<Vector3> unityEvent = this.onBelowLocal;
						if (unityEvent != null)
						{
							unityEvent.Invoke(contact);
						}
					}
					UnityEvent<Vector3> unityEvent2 = this.onBelowShared;
					if (unityEvent2 != null)
					{
						unityEvent2.Invoke(contact);
					}
					if (sourceRig != null)
					{
						this.lastBelowRig = sourceRig;
						if (rig != null && rig.isLocal)
						{
							UnityEvent<VRRig> unityEvent3 = this.onBelowRigLocal;
							if (unityEvent3 != null)
							{
								unityEvent3.Invoke(sourceRig);
							}
						}
						UnityEvent<VRRig> unityEvent4 = this.onBelowRigShared;
						if (unityEvent4 != null)
						{
							unityEvent4.Invoke(sourceRig);
						}
					}
					this.wasBelow = true;
					this.lastEffectTime = now;
				}
			}

			public void FireWhile(VRRig rig, Vector3 contact, VRRig sourceRig = null)
			{
				if (rig != null && rig.isLocal)
				{
					UnityEvent<Vector3> unityEvent = this.whileBelowLocal;
					if (unityEvent != null)
					{
						unityEvent.Invoke(contact);
					}
				}
				UnityEvent<Vector3> unityEvent2 = this.whileBelowShared;
				if (unityEvent2 != null)
				{
					unityEvent2.Invoke(contact);
				}
				if (sourceRig != null)
				{
					this.lastBelowRig = sourceRig;
					if (rig != null && rig.isLocal)
					{
						UnityEvent<VRRig> unityEvent3 = this.whileBelowRigLocal;
						if (unityEvent3 != null)
						{
							unityEvent3.Invoke(sourceRig);
						}
					}
					UnityEvent<VRRig> unityEvent4 = this.whileBelowRigShared;
					if (unityEvent4 == null)
					{
						return;
					}
					unityEvent4.Invoke(sourceRig);
				}
			}

			public void FireAbove(VRRig rig)
			{
				if (this.wasBelow)
				{
					if (rig != null && rig.isLocal)
					{
						UnityEvent unityEvent = this.onAboveLocal;
						if (unityEvent != null)
						{
							unityEvent.Invoke();
						}
					}
					UnityEvent unityEvent2 = this.onAboveShared;
					if (unityEvent2 != null)
					{
						unityEvent2.Invoke();
					}
					if (this.lastBelowRig != null)
					{
						if (rig != null && rig.isLocal)
						{
							UnityEvent<VRRig> unityEvent3 = this.onAboveRigLocal;
							if (unityEvent3 != null)
							{
								unityEvent3.Invoke(this.lastBelowRig);
							}
						}
						UnityEvent<VRRig> unityEvent4 = this.onAboveRigShared;
						if (unityEvent4 != null)
						{
							unityEvent4.Invoke(this.lastBelowRig);
						}
					}
					this.lastBelowRig = null;
					this.wasBelow = false;
					this.isMatched = false;
				}
			}

			public bool AllowsRig(VRRig myRig, VRRig otherRig)
			{
				if (myRig == null || otherRig == null)
				{
					return true;
				}
				switch (this.targetType)
				{
				case CosmeticsProximityReactor.TargetType.Owner:
					return myRig == otherRig;
				case CosmeticsProximityReactor.TargetType.Others:
					return myRig != otherRig;
				}
				return true;
			}

			[Tooltip("Determines what type of interaction this block handles.\n• CosmeticToCosmetic: triggers when two cosmetics with matching keys are nearby.\n• CosmeticToEnvironment: broadcasts keys that EnvironmentProximityReactor objects listen for. Use this to mark a cosmetic as a trigger for scene objects.\n• GorillaBodyToCosmetic: triggers when a Gorilla body part (hand, head, etc.) is near this cosmetic.")]
			public CosmeticsProximityReactor.InteractionMode mode;

			[Tooltip("Keys this block broadcasts. Other cosmetics or environment objects whose Key list or Listener list contain a matching key can react to this block.")]
			public List<string> interactionKeys = new List<string>();

			[Tooltip("If the other side is broadcasting any of these keys, this block will not fire, even if another key matches.")]
			public List<string> ignoreKeys = new List<string>();

			[Tooltip("Keys this block silently listens for. When the other side broadcasts one of these keys, this block fires. Listener keys are never broadcast outward, so two Listener-only objects will never trigger each other.")]
			public List<string> listenerKeys = new List<string>();

			[Tooltip("Specifies which Gorilla body parts (e.g., Hands, Head) can trigger this interaction.\nUse this when the Mode is set to GorillaBodyToCosmetic.")]
			public CosmeticsProximityReactor.GorillaBodyPart gorillaBodyMask;

			[Tooltip("The distance threshold (in meters) for triggering the interaction.\nIf another object enters this range, the OnBelow and WhileBelow events are fired.")]
			public float proximityThreshold = 0.15f;

			[Tooltip("Minimum time (in seconds) between consecutive triggers for this interaction block.\nPrevents rapid re-triggering when objects remain within proximity.")]
			[SerializeField]
			private float cooldownTime = 0.5f;

			[Tooltip("Who is allowed to trigger this block (if gorilla body part is selected).\n• Owner: only this cosmetic's own rig/body can trigger this.\n• Others: only other players' rigs/bodies can trigger this.\n• All: anyone can trigger.\n\nNote: everyone will still be able to see the result when it triggers.")]
			public CosmeticsProximityReactor.TargetType targetType = CosmeticsProximityReactor.TargetType.All;

			public UnityEvent<Vector3> onBelowLocal;

			[Tooltip("Same as OnBelow Local, but invoked with the rig that owns the Gorilla body part in range.")]
			public UnityEvent<VRRig> onBelowRigLocal;

			public UnityEvent<Vector3> onBelowShared;

			[Tooltip("Same as OnBelow Shared, but invoked with the rig that owns the Gorilla body part in range.")]
			public UnityEvent<VRRig> onBelowRigShared;

			public UnityEvent<Vector3> whileBelowLocal;

			[Tooltip("Same as WhileBelow Local, but invoked with the rig that owns the Gorilla body part in range.")]
			public UnityEvent<VRRig> whileBelowRigLocal;

			public UnityEvent<Vector3> whileBelowShared;

			[Tooltip("Same as WhileBelow Shared, but invoked with the rig that owns the Gorilla body part in range.")]
			public UnityEvent<VRRig> whileBelowRigShared;

			public UnityEvent onAboveLocal;

			[Tooltip("Same as OnAbove Local, but invoked with the last rig that was in range.")]
			public UnityEvent<VRRig> onAboveRigLocal;

			public UnityEvent onAboveShared;

			[Tooltip("Same as OnAbove Shared, but invoked with the last rig that was in range.")]
			public UnityEvent<VRRig> onAboveRigShared;

			[NonSerialized]
			public bool wasBelow;

			[NonSerialized]
			public bool isMatched;

			[NonSerialized]
			public float lastEffectTime = -9999f;

			[NonSerialized]
			public VRRig lastBelowRig;
		}
	}
}
