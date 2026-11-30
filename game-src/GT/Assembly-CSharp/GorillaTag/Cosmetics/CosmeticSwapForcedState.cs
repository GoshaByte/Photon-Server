using System;
using System.Collections.Generic;
using GorillaTag.CosmeticSystem;
using UnityEngine;

namespace GorillaTag.Cosmetics
{
	public class CosmeticSwapForcedState : MonoBehaviour, ISpawnable, ITickSystemTick
	{
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void StaticReset()
		{
			CosmeticSwapForcedState.s_byRig.Clear();
		}

		public string CosmeticId
		{
			get
			{
				return this.cosmeticId;
			}
		}

		public bool IsStateOn
		{
			get
			{
				return this.wearable != null && this.wearable.IsStateOn;
			}
		}

		private bool IsForced
		{
			get
			{
				return Time.time < this.forcedUntil;
			}
		}

		public static List<CosmeticSwapForcedState> GetForRig(VRRig vrRig)
		{
			List<CosmeticSwapForcedState> list;
			if (!(vrRig != null) || !CosmeticSwapForcedState.s_byRig.TryGetValue(vrRig, out list))
			{
				return null;
			}
			return list;
		}

		public void SetState(bool state)
		{
			if (this.IsForced)
			{
				this.requestedState = state;
				return;
			}
			if (this.wearable != null)
			{
				this.wearable.SetWearableStateBool(state);
			}
		}

		public void Force(float duration)
		{
			if (!this.isLocal || this.wearable == null)
			{
				return;
			}
			if (!this.IsForced)
			{
				this.requestedState = this.wearable.IsStateOn;
			}
			this.forcedUntil = Time.time + duration;
			this.wearable.SetWearableStateBool(true);
			TickSystem<object>.AddTickCallback(this);
		}

		public bool TickRunning { get; set; }

		public void Tick()
		{
			if (this.IsForced)
			{
				return;
			}
			TickSystem<object>.RemoveTickCallback(this);
			if (this.wearable != null)
			{
				this.wearable.SetWearableStateBool(this.requestedState);
			}
		}

		private void OnEnable()
		{
			if (this.IsSpawned)
			{
				this.Register();
			}
		}

		private void OnDisable()
		{
			this.Unregister();
			TickSystem<object>.RemoveTickCallback(this);
			this.forcedUntil = float.NegativeInfinity;
		}

		private void Register()
		{
			if (this.registered || this.rig == null)
			{
				return;
			}
			List<CosmeticSwapForcedState> list;
			if (!CosmeticSwapForcedState.s_byRig.TryGetValue(this.rig, out list))
			{
				list = new List<CosmeticSwapForcedState>();
				CosmeticSwapForcedState.s_byRig[this.rig] = list;
			}
			list.Add(this);
			this.registered = true;
		}

		private void Unregister()
		{
			if (!this.registered)
			{
				return;
			}
			this.registered = false;
			List<CosmeticSwapForcedState> list;
			if (this.rig != null && CosmeticSwapForcedState.s_byRig.TryGetValue(this.rig, out list))
			{
				list.Remove(this);
				if (list.Count == 0)
				{
					CosmeticSwapForcedState.s_byRig.Remove(this.rig);
				}
			}
		}

		public bool IsSpawned { get; set; }

		public ECosmeticSelectSide CosmeticSelectedSide { get; set; }

		public void OnSpawn(VRRig vrRig)
		{
			this.rig = vrRig;
			this.isLocal = vrRig != null && vrRig.isLocal;
			if (base.isActiveAndEnabled)
			{
				this.Register();
			}
		}

		public void OnDespawn()
		{
			this.Unregister();
		}

		[Tooltip("Play Fab ID (or item name) of the cosmetic this is on, matched against CosmeticSwapper.cosmeticIDs.")]
		[SerializeField]
		private string cosmeticId;

		[SerializeField]
		private NetworkedWearable wearable;

		private static readonly Dictionary<VRRig, List<CosmeticSwapForcedState>> s_byRig = new Dictionary<VRRig, List<CosmeticSwapForcedState>>();

		private VRRig rig;

		private bool isLocal;

		private bool registered;

		private float forcedUntil = float.NegativeInfinity;

		private bool requestedState;
	}
}
