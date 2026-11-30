using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTag.Cosmetics
{
	public class EnvironmentProximityReactor : MonoBehaviour
	{
		private void OnEnable()
		{
			if (!this.useStaticId)
			{
				this.CalculateId(false);
			}
			EnvironmentProximityReactorManager.Register(this);
		}

		private void OnDisable()
		{
			EnvironmentProximityReactorManager.Unregister(this);
			this.ResetBlockState();
		}

		private void Update()
		{
			if (CosmeticsProximityReactorManager.Instance == null)
			{
				return;
			}
			NetworkSystem instance = NetworkSystem.Instance;
			int? num;
			if (instance == null)
			{
				num = null;
			}
			else
			{
				NetPlayer localPlayer = instance.LocalPlayer;
				num = ((localPlayer != null) ? new int?(localPlayer.ActorNumber) : null);
			}
			int num2 = num ?? (-1);
			IReadOnlyList<CosmeticsProximityReactor> cosmetics = CosmeticsProximityReactorManager.Instance.Cosmetics;
			float time = Time.time;
			for (int i = 0; i < this.blocks.Count; i++)
			{
				EnvironmentProximityReactor.InteractionBlock interactionBlock = this.blocks[i];
				bool flag = false;
				Vector3 vector = base.transform.position;
				for (int j = 0; j < cosmetics.Count; j++)
				{
					CosmeticsProximityReactor cosmeticsProximityReactor = cosmetics[j];
					if (!(cosmeticsProximityReactor == null))
					{
						VRRig ownerRig = cosmeticsProximityReactor.GetOwnerRig();
						Vector3 vector2;
						if (!(ownerRig == null) && ownerRig.isLocal && interactionBlock.CanTriggerFrom(cosmeticsProximityReactor) && this.AreWithinThreshold(cosmeticsProximityReactor, interactionBlock.proximityThreshold, out vector2))
						{
							flag = true;
							vector = vector2;
							break;
						}
					}
				}
				if (flag)
				{
					if (!interactionBlock.wasBelow && interactionBlock.CanPlay(time))
					{
						interactionBlock.wasBelow = true;
						interactionBlock.lastTriggerTime = time;
						UnityEvent<Vector3> onBelowLocal = interactionBlock.onBelowLocal;
						if (onBelowLocal != null)
						{
							onBelowLocal.Invoke(vector);
						}
						if (interactionBlock.activeSharedActors.Count == 0)
						{
							UnityEvent<Vector3> onBelowShared = interactionBlock.onBelowShared;
							if (onBelowShared != null)
							{
								onBelowShared.Invoke(vector);
							}
						}
						interactionBlock.localActorInSet = num2;
						interactionBlock.activeSharedActors.Add(num2);
						EnvironmentProximityReactorManager instance2 = EnvironmentProximityReactorManager.Instance;
						if (instance2 != null)
						{
							instance2.BroadcastProximityState(this.reactorId, i, true);
						}
					}
					else if (interactionBlock.wasBelow)
					{
						UnityEvent<Vector3> whileBelowLocal = interactionBlock.whileBelowLocal;
						if (whileBelowLocal != null)
						{
							whileBelowLocal.Invoke(vector);
						}
						UnityEvent<Vector3> whileBelowShared = interactionBlock.whileBelowShared;
						if (whileBelowShared != null)
						{
							whileBelowShared.Invoke(vector);
						}
					}
				}
				else if (interactionBlock.wasBelow)
				{
					interactionBlock.wasBelow = false;
					UnityEvent onAboveLocal = interactionBlock.onAboveLocal;
					if (onAboveLocal != null)
					{
						onAboveLocal.Invoke();
					}
					interactionBlock.activeSharedActors.Remove(interactionBlock.localActorInSet);
					if (interactionBlock.activeSharedActors.Count == 0)
					{
						UnityEvent onAboveShared = interactionBlock.onAboveShared;
						if (onAboveShared != null)
						{
							onAboveShared.Invoke();
						}
					}
					EnvironmentProximityReactorManager instance3 = EnvironmentProximityReactorManager.Instance;
					if (instance3 != null)
					{
						instance3.BroadcastProximityState(this.reactorId, i, false);
					}
				}
				if (interactionBlock.activeSharedActors.Count > 0 && !interactionBlock.wasBelow)
				{
					UnityEvent<Vector3> whileBelowShared2 = interactionBlock.whileBelowShared;
					if (whileBelowShared2 != null)
					{
						whileBelowShared2.Invoke(base.transform.position);
					}
				}
			}
		}

		public void SyncStateTo(NetPlayer newPlayer, EnvironmentProximityReactorManager manager)
		{
			for (int i = 0; i < this.blocks.Count; i++)
			{
				if (this.blocks[i].wasBelow)
				{
					manager.BroadcastProximityStateTo(newPlayer, this.reactorId, i, true);
				}
			}
		}

		public void ClearRemoteActors()
		{
			foreach (EnvironmentProximityReactor.InteractionBlock interactionBlock in this.blocks)
			{
				bool flag = interactionBlock.wasBelow && interactionBlock.activeSharedActors.Contains(interactionBlock.localActorInSet);
				bool flag2 = interactionBlock.activeSharedActors.Count > 0;
				interactionBlock.activeSharedActors.Clear();
				if (flag)
				{
					interactionBlock.activeSharedActors.Add(interactionBlock.localActorInSet);
				}
				else if (flag2)
				{
					UnityEvent onAboveShared = interactionBlock.onAboveShared;
					if (onAboveShared != null)
					{
						onAboveShared.Invoke();
					}
				}
			}
		}

		public void RemoveSharedActor(int actorNumber)
		{
			for (int i = 0; i < this.blocks.Count; i++)
			{
				EnvironmentProximityReactor.InteractionBlock interactionBlock = this.blocks[i];
				if (interactionBlock.activeSharedActors.Remove(actorNumber) && interactionBlock.activeSharedActors.Count == 0)
				{
					UnityEvent onAboveShared = interactionBlock.onAboveShared;
					if (onAboveShared != null)
					{
						onAboveShared.Invoke();
					}
				}
			}
		}

		public void ApplySharedProximity(int blockIndex, bool isBelow, int senderActorNumber)
		{
			if (blockIndex < 0 || blockIndex >= this.blocks.Count)
			{
				return;
			}
			EnvironmentProximityReactor.InteractionBlock interactionBlock = this.blocks[blockIndex];
			if (isBelow)
			{
				bool flag = interactionBlock.activeSharedActors.Count == 0;
				interactionBlock.activeSharedActors.Add(senderActorNumber);
				if (flag)
				{
					UnityEvent<Vector3> onBelowShared = interactionBlock.onBelowShared;
					if (onBelowShared == null)
					{
						return;
					}
					onBelowShared.Invoke(base.transform.position);
					return;
				}
			}
			else if (interactionBlock.activeSharedActors.Remove(senderActorNumber) && interactionBlock.activeSharedActors.Count == 0)
			{
				UnityEvent onAboveShared = interactionBlock.onAboveShared;
				if (onAboveShared == null)
				{
					return;
				}
				onAboveShared.Invoke();
			}
		}

		private bool AreWithinThreshold(CosmeticsProximityReactor cosmetic, float threshold, out Vector3 contactPoint)
		{
			Vector3 vector = ((cosmetic.collider == null) ? cosmetic.transform.position : cosmetic.collider.ClosestPoint(base.transform.position));
			Vector3 vector2 = ((this.proximityCollider == null) ? base.transform.position : this.proximityCollider.ClosestPoint(vector));
			contactPoint = (vector + vector2) * 0.5f;
			return Vector3.Distance(vector, vector2) <= threshold;
		}

		private void CalculateId(bool force = false)
		{
			Transform transform = base.transform;
			int hashCode = TransformUtils.ComputePathHash(transform).ToId128().GetHashCode();
			int staticHash = base.GetType().Name.GetStaticHash();
			int hashCode2 = transform.position.QuantizedId128().GetHashCode();
			int num = StaticHash.Compute(hashCode, staticHash, hashCode2);
			if (this.useStaticId)
			{
				if (string.IsNullOrEmpty(this.staticId) || force)
				{
					int instanceID = transform.GetInstanceID();
					int num2 = StaticHash.Compute(num, instanceID);
					this.staticId = string.Format("#ID_{0:X8}", num2);
				}
				this.reactorId = this.staticId.GetStaticHash();
				return;
			}
			this.reactorId = (Application.isPlaying ? num : 0);
		}

		private void ResetBlockState()
		{
			foreach (EnvironmentProximityReactor.InteractionBlock interactionBlock in this.blocks)
			{
				interactionBlock.wasBelow = false;
				interactionBlock.activeSharedActors.Clear();
				interactionBlock.localActorInSet = int.MinValue;
				interactionBlock.lastTriggerTime = -9999f;
			}
		}

		private void EdRecalculateId()
		{
			this.CalculateId(true);
		}

		public List<EnvironmentProximityReactor.InteractionBlock> blocks = new List<EnvironmentProximityReactor.InteractionBlock>();

		[Tooltip("Optional collider for precise proximity measurement. If unassigned, the transform position is used.")]
		public Collider proximityCollider;

		public int reactorId;

		public string staticId;

		[Tooltip("Leave off for most objects- the ID is computed automatically from the hierarchy path, type name, and world position, so no manual setup is needed.\n\nEnable only if this object is expected to move or be renamed in the editor after the ID has already been referenced elsewhere When enabled, the ID is pinned to the Static ID string above so it stays stable across repositions. Hit Recalculate once to generate it, then leave it alone.")]
		public bool useStaticId;

		[Serializable]
		public class InteractionBlock
		{
			public bool CanTriggerFrom(CosmeticsProximityReactor cosmetic)
			{
				foreach (CosmeticsProximityReactor.InteractionSetting interactionSetting in cosmetic.blocks)
				{
					if ((interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToCosmetic || interactionSetting.mode == CosmeticsProximityReactor.InteractionMode.CosmeticToEnvironment) && interactionSetting.interactionKeys != null && interactionSetting.interactionKeys.Count != 0)
					{
						if (this.ignoreKeys != null && this.ignoreKeys.Count > 0)
						{
							bool flag = false;
							foreach (string text in interactionSetting.interactionKeys)
							{
								if (!string.IsNullOrEmpty(text) && this.ignoreKeys.Contains(text))
								{
									flag = true;
									break;
								}
							}
							if (flag)
							{
								continue;
							}
						}
						foreach (string text2 in interactionSetting.interactionKeys)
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
					}
				}
				return false;
			}

			public bool CanPlay(float now)
			{
				return now - this.lastTriggerTime >= this.cooldownTime;
			}

			[Tooltip("Keys this block broadcasts. Cosmetics whose Key List or Listener List contains a matching key can trigger this block.")]
			public List<string> interactionKeys = new List<string>();

			[Tooltip("If the cosmetic broadcasts any of these keys this block will not fire, even if another key matches.")]
			public List<string> ignoreKeys = new List<string>();

			[Tooltip("React when a cosmetic broadcasts one of these keys. Listener keys are never broadcast outward, so two Listener-only objects will never trigger each other.")]
			public List<string> listenerKeys = new List<string>();

			[Tooltip("Distance (m) at which a cosmetic triggers this block.")]
			public float proximityThreshold = 0.3f;

			[Tooltip("Minimum seconds between consecutive OnBelow triggers for this block.")]
			[SerializeField]
			private float cooldownTime = 0.5f;

			[Tooltip("Fires immediately on the client whose cosmetic crossed below the threshold. Local-only")]
			public UnityEvent<Vector3> onBelowLocal;

			[Tooltip("Fires on aLL clients when any player's cosmetic crosses below the threshold.")]
			public UnityEvent<Vector3> onBelowShared;

			[Tooltip("Fires every frame on the triggering client while the cosmetic remains below the threshold. Local-only")]
			public UnityEvent<Vector3> whileBelowLocal;

			[Tooltip("Fires every frame on ALL clients while any player's cosmetic remains below the threshold.")]
			public UnityEvent<Vector3> whileBelowShared;

			[Tooltip("Fires on the triggering client when the cosmetic goes back above the threshold.")]
			public UnityEvent onAboveLocal;

			[Tooltip("Fires on aLL clients when the cosmetic goes back above the threshold.")]
			public UnityEvent onAboveShared;

			[NonSerialized]
			public bool wasBelow;

			[NonSerialized]
			public readonly HashSet<int> activeSharedActors = new HashSet<int>();

			[NonSerialized]
			public int localActorInSet = int.MinValue;

			[NonSerialized]
			public float lastTriggerTime = -9999f;
		}
	}
}
