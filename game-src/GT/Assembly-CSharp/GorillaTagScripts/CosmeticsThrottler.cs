using System;
using GorillaNetworking;
using UnityEngine;

namespace GorillaTagScripts
{
	public class CosmeticsThrottler : MonoBehaviour, IGorillaSliceableSimple
	{
		private bool IsThrottling
		{
			get
			{
				return this.ForceThrottle || this._throttleActive;
			}
		}

		private void Awake()
		{
			this.BuildToggleSlotMask();
			if (this.ToggleSlots == null || this.ToggleSlots.Length == 0)
			{
				Debug.LogWarning("CosmeticsThrottler on '" + base.name + "' has no ToggleSlots, so the Partial state only turns off particles.", this);
			}
			if (VRRigCache.isInitialized)
			{
				this.InitializeRigHelpers();
			}
			else
			{
				VRRigCache.OnPostInitialize += this.OnRigCacheInitialized;
			}
			RoomSystem.JoinedRoomEvent += new Action(this.UpdatePlayerCount);
			RoomSystem.LeftRoomEvent += new Action(this.UpdatePlayerCount);
			RoomSystem.PlayersChangedEvent += new Action(this.UpdatePlayerCount);
			this.UpdatePlayerCount();
		}

		private void OnRigCacheInitialized()
		{
			VRRigCache.OnPostInitialize -= this.OnRigCacheInitialized;
			this.InitializeRigHelpers();
		}

		private void InitializeRigHelpers()
		{
			if (this._rigHelpers != null)
			{
				return;
			}
			VRRig[] allRigs = VRRigCache.Instance.GetAllRigs();
			this._rigHelpers = new GorillaRigHelper[allRigs.Length];
			for (int i = 0; i < allRigs.Length; i++)
			{
				this._rigHelpers[i] = new GorillaRigHelper
				{
					rig = allRigs[i],
					rigTransform = allRigs[i].transform,
					state = CosmeticsThrottler.RigDrawState.Startup,
					sqrDistance = float.MaxValue
				};
				VRRig vrrig = allRigs[i];
				vrrig.OnCosmeticsActivated = (Action<VRRig>)Delegate.Combine(vrrig.OnCosmeticsActivated, new Action<VRRig>(this.OnRigCosmeticsActivated));
			}
		}

		private void OnDestroy()
		{
			VRRigCache.OnPostInitialize -= this.OnRigCacheInitialized;
			RoomSystem.JoinedRoomEvent -= new Action(this.UpdatePlayerCount);
			RoomSystem.LeftRoomEvent -= new Action(this.UpdatePlayerCount);
			RoomSystem.PlayersChangedEvent -= new Action(this.UpdatePlayerCount);
			if (this._rigHelpers == null)
			{
				return;
			}
			for (int i = 0; i < this._rigHelpers.Length; i++)
			{
				if (this._rigHelpers[i].rig != null)
				{
					VRRig rig = this._rigHelpers[i].rig;
					rig.OnCosmeticsActivated = (Action<VRRig>)Delegate.Remove(rig.OnCosmeticsActivated, new Action<VRRig>(this.OnRigCosmeticsActivated));
				}
			}
		}

		private void UpdatePlayerCount()
		{
			int count = RoomSystem.PlayersInRoom.Count;
			if (!this._throttleActive && count >= this.ThrottlePlayerCountThreshold)
			{
				this._throttleActive = true;
				return;
			}
			if (this._throttleActive && count <= this.ThrottlePlayerCountThreshold - this.ThrottlePlayerCountHysteresis)
			{
				this._throttleActive = false;
			}
		}

		private void OnEnable()
		{
			GorillaSlicerSimpleManager.RegisterSliceable(this);
		}

		private void OnDisable()
		{
			GorillaSlicerSimpleManager.UnregisterSliceable(this);
			if (!ApplicationQuittingState.IsQuitting)
			{
				this.EnableAllRenderers();
			}
		}

		private void OnDrawGizmosSelected()
		{
			object obj = ((this._mainCamera != null) ? this._mainCamera.transform.position : base.transform.position);
			Gizmos.color = Color.green;
			object obj2 = obj;
			Gizmos.DrawWireSphere(obj2, this.DrawAllDistance);
			Gizmos.color = Color.red;
			Gizmos.DrawWireSphere(obj2, this.MaxDrawDistance);
		}

		public void SliceUpdate()
		{
			if (this._rigHelpers == null)
			{
				return;
			}
			if (!this.IsThrottling)
			{
				if (this._wasThrottling)
				{
					this._wasThrottling = false;
					this._restorePending = true;
				}
				if (this._restorePending)
				{
					this._restorePending = !this.RestoreRenderers(this.MaxTransitionsPerSlice);
				}
				return;
			}
			this._wasThrottling = true;
			this._restorePending = false;
			if (this._mainCamera == null)
			{
				this._mainCamera = Camera.main;
				if (this._mainCamera == null && !this._warnedNoCamera)
				{
					this._warnedNoCamera = true;
					Debug.LogWarning("CosmeticsThrottler on '" + base.name + "' is throttling but there's no main camera (Camera.main is null), so no rigs are being throttled.", this);
				}
				return;
			}
			Transform transform = this._mainCamera.transform;
			Vector3 position = transform.position;
			Vector3 forward = transform.forward;
			for (int i = 0; i < this._rigHelpers.Length; i++)
			{
				ref GorillaRigHelper ptr = ref this._rigHelpers[i];
				bool inactive = ptr.inactive;
				ptr.inactive = !ptr.rig.isActiveAndEnabled;
				if (ptr.inactive)
				{
					ptr.sqrDistance = float.MaxValue;
				}
				else
				{
					if (inactive && (ptr.state == CosmeticsThrottler.RigDrawState.Partial || ptr.state == CosmeticsThrottler.RigDrawState.Min))
					{
						ptr.state = CosmeticsThrottler.RigDrawState.Unknown;
					}
					Vector3 position2 = ptr.rigTransform.position;
					float num = Vector3.Dot(position2 - position, forward);
					ptr.behindCamera = (ptr.behindCamera ? (num <= this.BehindCameraHysteresis) : (num < -this.BehindCameraHysteresis));
					if (ptr.behindCamera)
					{
						ptr.sqrDistance = float.MaxValue;
					}
					else
					{
						ptr.sqrDistance = (position2 - position).sqrMagnitude;
					}
				}
			}
			Array.Sort<GorillaRigHelper>(this._rigHelpers);
			float num2 = CosmeticsThrottler.SqrClamped(this.DrawAllDistance - this.DistanceHysteresis);
			float num3 = CosmeticsThrottler.SqrClamped(this.DrawAllDistance + this.DistanceHysteresis);
			float num4 = CosmeticsThrottler.SqrClamped(this.MaxDrawDistance - this.DistanceHysteresis);
			float num5 = CosmeticsThrottler.SqrClamped(this.MaxDrawDistance + this.DistanceHysteresis);
			int num6 = 0;
			for (int j = 0; j < this._rigHelpers.Length; j++)
			{
				ref GorillaRigHelper ptr2 = ref this._rigHelpers[j];
				CosmeticsThrottler.RigDrawState targetState = this.GetTargetState(ref ptr2, j, num2, num3, num4, num5);
				if (targetState != ptr2.state)
				{
					if (this.MaxTransitionsPerSlice > 0 && num6 >= this.MaxTransitionsPerSlice)
					{
						break;
					}
					this.UpdateRigState(ref ptr2, targetState);
					num6++;
				}
			}
		}

		private CosmeticsThrottler.RigDrawState GetTargetState(ref GorillaRigHelper helper, int rank, float drawAllEnterSqr, float drawAllExitSqr, float drawMaxEnterSqr, float drawMaxExitSqr)
		{
			if (helper.inactive)
			{
				return helper.state;
			}
			if (helper.IsExcluded)
			{
				return CosmeticsThrottler.RigDrawState.Min;
			}
			bool flag = helper.state == CosmeticsThrottler.RigDrawState.All;
			bool flag2 = flag || helper.state == CosmeticsThrottler.RigDrawState.Partial;
			if (this.DrawOnPlayerCount)
			{
				int num = (flag ? this.DrawAllCount : (this.DrawAllCount - this.CountHysteresis));
				if (rank < num)
				{
					return CosmeticsThrottler.RigDrawState.All;
				}
				int num2 = ((helper.state == CosmeticsThrottler.RigDrawState.Min) ? (this.DrawMaxCount - this.CountHysteresis) : this.DrawMaxCount);
				if (rank >= num2)
				{
					return CosmeticsThrottler.RigDrawState.Min;
				}
			}
			if (helper.sqrDistance <= (flag ? drawAllExitSqr : drawAllEnterSqr))
			{
				return CosmeticsThrottler.RigDrawState.All;
			}
			if (helper.sqrDistance <= (flag2 ? drawMaxExitSqr : drawMaxEnterSqr))
			{
				return CosmeticsThrottler.RigDrawState.Partial;
			}
			return CosmeticsThrottler.RigDrawState.Min;
		}

		private void UpdateRigState(ref GorillaRigHelper helper, CosmeticsThrottler.RigDrawState newState)
		{
			CosmeticsThrottler.RigDrawState state = helper.state;
			if (newState == state)
			{
				return;
			}
			switch (newState)
			{
			case CosmeticsThrottler.RigDrawState.All:
				this.ToggleRenderersOnRig(helper.rig, true);
				helper.rig.ToggleMatParticles(true);
				break;
			case CosmeticsThrottler.RigDrawState.Partial:
				this.SetPartialOnRig(helper.rig, state);
				helper.rig.ToggleMatParticles(false);
				break;
			case CosmeticsThrottler.RigDrawState.Min:
				this.ToggleRenderersOnRig(helper.rig, false);
				helper.rig.ToggleMatParticles(false);
				break;
			}
			helper.state = newState;
		}

		private void OnRigCosmeticsActivated(VRRig rig)
		{
			if (this._rigHelpers == null)
			{
				return;
			}
			int i = 0;
			while (i < this._rigHelpers.Length)
			{
				ref GorillaRigHelper ptr = ref this._rigHelpers[i];
				if (!(ptr.rig != rig))
				{
					if (ptr.state == CosmeticsThrottler.RigDrawState.Startup || ptr.state == CosmeticsThrottler.RigDrawState.All)
					{
						return;
					}
					this.ToggleRenderersOnSet(rig, rig.prevSet, true);
					ptr.state = CosmeticsThrottler.RigDrawState.Unknown;
					if (!this.IsThrottling)
					{
						this._restorePending = true;
					}
					return;
				}
				else
				{
					i++;
				}
			}
		}

		private void ToggleRenderersOnRig(VRRig rig, bool toggle)
		{
			this.ToggleRenderersOnSet(rig, rig.mergedSet, toggle);
		}

		private void ToggleRenderersOnSet(VRRig rig, CosmeticsController.CosmeticSet set, bool toggle)
		{
			if (((set != null) ? set.items : null) == null)
			{
				return;
			}
			int num = set.items.Length;
			for (int i = 0; i < num; i++)
			{
				CosmeticItemInstance cosmeticItemInstance;
				if (rig.cosmeticsObjectRegistry.TryGetLoaded(set.items[i].displayName, out cosmeticItemInstance))
				{
					cosmeticItemInstance.ToggleRenderers(toggle);
					cosmeticItemInstance.ToggleParticles(toggle);
				}
			}
		}

		private void SetPartialOnRig(VRRig rig, CosmeticsThrottler.RigDrawState prevState)
		{
			bool flag = prevState == CosmeticsThrottler.RigDrawState.All;
			bool flag2 = prevState == CosmeticsThrottler.RigDrawState.Min;
			CosmeticsController.CosmeticSet mergedSet = rig.mergedSet;
			if (((mergedSet != null) ? mergedSet.items : null) == null)
			{
				return;
			}
			int num = mergedSet.items.Length;
			for (int i = 0; i < num; i++)
			{
				CosmeticItemInstance cosmeticItemInstance;
				if (rig.cosmeticsObjectRegistry.TryGetLoaded(mergedSet.items[i].displayName, out cosmeticItemInstance))
				{
					if (!flag2)
					{
						cosmeticItemInstance.ToggleParticles(false);
					}
					if (this.ContainsSlot(cosmeticItemInstance.ActiveSlot))
					{
						if (!flag2)
						{
							cosmeticItemInstance.ToggleRenderers(false);
						}
					}
					else if (!flag)
					{
						cosmeticItemInstance.ToggleRenderers(true);
					}
				}
			}
		}

		private static float SqrClamped(float distance)
		{
			distance = Mathf.Max(distance, 0f);
			return distance * distance;
		}

		private void BuildToggleSlotMask()
		{
			this._toggleSlotMask = 0;
			if (this.ToggleSlots == null)
			{
				return;
			}
			for (int i = 0; i < this.ToggleSlots.Length; i++)
			{
				this._toggleSlotMask |= 1 << (int)this.ToggleSlots[i];
			}
		}

		private bool ContainsSlot(CosmeticsController.CosmeticSlots slot)
		{
			return (this._toggleSlotMask & (1 << (int)slot)) != 0;
		}

		public void EnableAllRenderers()
		{
			this._restorePending = false;
			this.RestoreRenderers(0);
		}

		private bool RestoreRenderers(int maxRestores)
		{
			if (this._rigHelpers == null)
			{
				return true;
			}
			int num = 0;
			for (int i = 0; i < this._rigHelpers.Length; i++)
			{
				ref GorillaRigHelper ptr = ref this._rigHelpers[i];
				if (ptr.state != CosmeticsThrottler.RigDrawState.Startup && !(ptr.rig == null))
				{
					if (ptr.state != CosmeticsThrottler.RigDrawState.All)
					{
						if (maxRestores > 0 && num >= maxRestores)
						{
							return false;
						}
						this.ToggleRenderersOnRig(ptr.rig, true);
						ptr.rig.ToggleMatParticles(true);
						num++;
					}
					ptr.state = CosmeticsThrottler.RigDrawState.Startup;
				}
			}
			return true;
		}

		public const float ExcludedSqrDistance = 3.4028235E+38f;

		public float DrawAllDistance = 5f;

		public float MaxDrawDistance = 10f;

		public bool DrawOnPlayerCount = true;

		public int DrawAllCount = 6;

		public int DrawMaxCount = 14;

		public int ThrottlePlayerCountThreshold = 11;

		[Tooltip("Players below ThrottlePlayerCountThreshold the room must drop to before throttling turns off again, so a room hovering around the threshold doesn't flip it on and off.")]
		public int ThrottlePlayerCountHysteresis = 2;

		[Tooltip("Meters past DrawAllDistance/MaxDrawDistance a rig must move before it changes state.")]
		public float DistanceHysteresis = 0.5f;

		[Tooltip("Ranks a rig must clear past DrawAllCount/DrawMaxCount before it's upgraded. Downgrades still happen at the count, so the counts are never exceeded.")]
		public int CountHysteresis = 2;

		[Tooltip("Meters past the camera's side plane a rig must move before it's treated as behind (or back in front of) the camera. Stops rigs beside the player flickering with small head turns.")]
		public float BehindCameraHysteresis = 0.5f;

		[Tooltip("Max rigs that change draw state per slice (0 = unlimited). Spreads bursts, like turning around or throttling switching on/off, over several slices instead of one hitch. Closest rigs are handled first.")]
		public int MaxTransitionsPerSlice = 4;

		[Tooltip("Throttle at all times, regardless of ThrottlePlayerCountThreshold. For testing and profiling the throttler in small rooms. Can be toggled during play.")]
		public bool ForceThrottle;

		private bool _throttleActive;

		private bool _wasThrottling;

		private bool _restorePending;

		public CosmeticsController.CosmeticSlots[] ToggleSlots;

		private int _toggleSlotMask;

		[NonSerialized]
		private GorillaRigHelper[] _rigHelpers;

		private Camera _mainCamera;

		private bool _warnedNoCamera;

		public enum RigDrawState
		{
			All,
			Partial,
			Min,
			Startup = -1,
			Unknown = -2
		}
	}
}
