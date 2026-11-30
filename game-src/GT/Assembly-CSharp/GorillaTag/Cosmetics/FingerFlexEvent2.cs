using System;
using GorillaExtensions;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR;

namespace GorillaTag.Cosmetics
{
	public class FingerFlexEvent2 : MonoBehaviour, ITickSystemTick
	{
		private bool CanSyncSticks
		{
			get
			{
				return this.syncStickInput && !this.myTransferrable.IsNull();
			}
		}

		private bool TryLinkToNextEvent(int index)
		{
			if (index < this.list.Length - 1)
			{
				if (this.list[index].IsFlexTrigger && this.list[index + 1].IsReleaseTrigger)
				{
					this.list[index].linkIndex = index + 1;
					this.list[index + 1].linkIndex = index;
					return true;
				}
				this.list[index + 1].linkIndex = -1;
			}
			this.list[index].linkIndex = -1;
			return false;
		}

		private void Awake()
		{
			this.myRig = base.GetComponentInParent<VRRig>();
			this.myTransferrable = base.GetComponentInParent<TransferrableObject>();
			this.myHeldItem = base.GetComponentInParent<IHeldItem>();
			for (int i = 0; i < this.list.Length; i++)
			{
				FingerFlexEvent2.FlexEvent flexEvent = this.list[i];
				if (this.myTransferrable.IsNull() && flexEvent.RequiresHeldItem)
				{
					this.myTransferrable = base.GetComponentInParent<TransferrableObject>();
				}
				if (flexEvent.tryLink && this.TryLinkToNextEvent(i))
				{
					FingerFlexEvent2.FlexEvent flexEvent2 = this.list[i + 1];
					flexEvent.releaseThreshold = flexEvent2.releaseThreshold;
					flexEvent2.flexThreshold = flexEvent.flexThreshold;
					flexEvent2.fingerType = flexEvent.fingerType;
					flexEvent2.handType = flexEvent.handType;
					flexEvent2.networked = flexEvent.networked;
					i++;
				}
			}
		}

		private void CalcFlex(bool disable)
		{
			bool flag = this.myRig != null && this.myRig.isOfflineVRRig;
			bool? flag2 = null;
			for (int i = 0; i < this.list.Length; i++)
			{
				FingerFlexEvent2.FlexEvent flexEvent = this.list[i];
				if ((flexEvent.networked || flag) && (!flexEvent.IsStick || flag || (!(this.myRig == null) && this.CanSyncSticks)) && !(this.myRig == null) && (!flexEvent.RequiresHeldItem || !this.myTransferrable.IsNull() || this.myHeldItem != null) && (flexEvent.handType != FingerFlexEvent2.FlexEvent.HandType.EquippedSide || !this.myTransferrable.IsNull()))
				{
					bool flag3 = false;
					bool flag4 = false;
					bool flag5 = false;
					switch (flexEvent.handType)
					{
					case FingerFlexEvent2.FlexEvent.HandType.HeldItemHand:
						if (!this.myTransferrable.IsNull())
						{
							flag3 = this.myTransferrable.currentState == TransferrableObject.PositionState.InLeftHand;
							flag4 = this.myTransferrable.currentState == TransferrableObject.PositionState.InRightHand;
							flag5 = flag3 || flag4;
						}
						else if (this.myHeldItem != null)
						{
							flag3 = this.myHeldItem.InLeftHand();
							flag4 = !flag3 && this.myHeldItem.InHand();
							flag5 = flag3 || flag4;
						}
						break;
					case FingerFlexEvent2.FlexEvent.HandType.EquippedSide:
						flag3 = (this.myTransferrable.storedZone & (BodyDockPositions.DropPositions.LeftArm | BodyDockPositions.DropPositions.LeftBack)) > BodyDockPositions.DropPositions.None;
						flag4 = (this.myTransferrable.storedZone & (BodyDockPositions.DropPositions.RightArm | BodyDockPositions.DropPositions.RightBack)) > BodyDockPositions.DropPositions.None;
						break;
					case FingerFlexEvent2.FlexEvent.HandType.LeftHand:
						flag3 = true;
						break;
					case FingerFlexEvent2.FlexEvent.HandType.RightHand:
						flag4 = true;
						break;
					}
					if ((!flag3 || !flag4) && (flag3 || flag4 || flexEvent.wasHeld))
					{
						float num;
						if (disable || (flexEvent.wasHeld && !flag5))
						{
							num = 0f;
						}
						else
						{
							FingerFlexEvent2.FlexEvent.FingerType fingerType = flexEvent.fingerType;
							float num2;
							switch (fingerType)
							{
							case FingerFlexEvent2.FlexEvent.FingerType.Thumb:
								num2 = (flag3 ? this.myRig.leftThumb.calcT : this.myRig.rightThumb.calcT);
								break;
							case FingerFlexEvent2.FlexEvent.FingerType.Index:
								num2 = (flag3 ? this.myRig.leftIndex.calcT : this.myRig.rightIndex.calcT);
								break;
							case FingerFlexEvent2.FlexEvent.FingerType.Middle:
								num2 = (flag3 ? this.myRig.leftMiddle.calcT : this.myRig.rightMiddle.calcT);
								break;
							case FingerFlexEvent2.FlexEvent.FingerType.IndexAndMiddle:
								num2 = (flag3 ? Mathf.Min(this.myRig.leftIndex.calcT, this.myRig.leftMiddle.calcT) : Mathf.Min(this.myRig.rightIndex.calcT, this.myRig.rightMiddle.calcT));
								break;
							case FingerFlexEvent2.FlexEvent.FingerType.IndexOrMiddle:
								num2 = (flag3 ? Mathf.Max(this.myRig.leftIndex.calcT, this.myRig.leftMiddle.calcT) : Mathf.Max(this.myRig.rightIndex.calcT, this.myRig.rightMiddle.calcT));
								break;
							case FingerFlexEvent2.FlexEvent.FingerType.StickLeft:
								num2 = Mathf.Max(0f, -this.ReadStick(flag3, flag).x);
								break;
							case FingerFlexEvent2.FlexEvent.FingerType.StickRight:
								num2 = Mathf.Max(0f, this.ReadStick(flag3, flag).x);
								break;
							case FingerFlexEvent2.FlexEvent.FingerType.StickUp:
								num2 = Mathf.Max(0f, this.ReadStick(flag3, flag).y);
								break;
							case FingerFlexEvent2.FlexEvent.FingerType.StickDown:
								num2 = Mathf.Max(0f, -this.ReadStick(flag3, flag).y);
								break;
							default:
								<PrivateImplementationDetails>.ThrowSwitchExpressionException(fingerType);
								break;
							}
							num = num2;
						}
						float num3 = num;
						if (flexEvent.IsStick && flag && !disable && (flag3 || flag4))
						{
							flag2 = new bool?(flag3);
						}
						flexEvent.ProcessState(flag3, num3);
						flexEvent.wasHeld = flag5 && !disable;
						if (flexEvent.IsLinked)
						{
							FingerFlexEvent2.FlexEvent flexEvent2 = this.list[i + 1];
							flexEvent2.ProcessState(flag3, num3);
							flexEvent2.wasHeld = flag5;
							i++;
						}
					}
				}
			}
			if (flag && this.CanSyncSticks)
			{
				Vector2 vector = ((flag2 != null) ? ControllerInputPoller.Primary2DAxis(flag2.Value ? XRNode.LeftHand : XRNode.RightHand) : Vector2.zero);
				int num4 = (int)(this.myTransferrable.itemState & (TransferrableObject.ItemStates)(-64));
				this.myTransferrable.itemState = (TransferrableObject.ItemStates)(num4 | FingerFlexEvent2.EncodeStick(vector));
			}
		}

		private Vector2 ReadStick(bool leftHand, bool isLocalRig)
		{
			if (isLocalRig)
			{
				return ControllerInputPoller.Primary2DAxis(leftHand ? XRNode.LeftHand : XRNode.RightHand);
			}
			return FingerFlexEvent2.DecodeStick((int)this.myTransferrable.itemState);
		}

		private static int EncodeStick(Vector2 stick)
		{
			return FingerFlexEvent2.EncodeStickAxis(stick.x) | (FingerFlexEvent2.EncodeStickAxis(stick.y) << 3);
		}

		private static Vector2 DecodeStick(int bits)
		{
			return new Vector2(FingerFlexEvent2.DecodeStickAxis(bits), FingerFlexEvent2.DecodeStickAxis(bits >> 3));
		}

		private static int EncodeStickAxis(float value)
		{
			return (Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(value) * 3f), 0, 3) << 1) | ((value < 0f) ? 1 : 0);
		}

		private static float DecodeStickAxis(int bits)
		{
			bits &= 7;
			float num = (float)(bits >> 1) / 3f;
			if ((bits & 1) == 0)
			{
				return num;
			}
			return -num;
		}

		public void OnEnable()
		{
			if (this.myRig == null)
			{
				this.myRig = base.GetComponentInParent<VRRig>();
			}
			TickSystem<object>.AddTickCallback(this);
		}

		public void OnDisable()
		{
			TickSystem<object>.RemoveTickCallback(this);
			this.CalcFlex(true);
		}

		public bool TickRunning { get; set; }

		public void Tick()
		{
			this.CalcFlex(false);
		}

		public FingerFlexEvent2.FlexEvent[] list;

		[Tooltip("Stick input isn't synced by the rig, so stick events normally only run for the local player. When checked, the holding hand's stick is sent to other players through the TransferrableObject's item state (bits 0-5), so stick events run on everyone's copy. Only use this when nothing else uses the item state (Networked State Events off, and no subclass writing it).")]
		[SerializeField]
		private bool syncStickInput;

		private const int STICK_X_SHIFT = 0;

		private const int STICK_Y_SHIFT = 3;

		private const int STICK_AXIS_MASK = 7;

		private const int STICK_BITS_MASK = 63;

		private const float STICK_STEPS = 3f;

		private VRRig myRig;

		private TransferrableObject myTransferrable;

		private IHeldItem myHeldItem;

		[Serializable]
		public class FlexEvent
		{
			public bool IsFlexTrigger
			{
				get
				{
					return this.triggerType == FingerFlexEvent2.FlexEvent.TriggerType.OnFlex;
				}
			}

			public bool IsReleaseTrigger
			{
				get
				{
					return this.triggerType == FingerFlexEvent2.FlexEvent.TriggerType.OnRelease;
				}
			}

			public bool RequiresHeldItem
			{
				get
				{
					FingerFlexEvent2.FlexEvent.HandType handType = this.handType;
					return handType == FingerFlexEvent2.FlexEvent.HandType.HeldItemHand || handType == FingerFlexEvent2.FlexEvent.HandType.EquippedSide;
				}
			}

			public bool IsStick
			{
				get
				{
					FingerFlexEvent2.FlexEvent.FingerType fingerType = this.fingerType;
					return fingerType == FingerFlexEvent2.FlexEvent.FingerType.StickLeft || fingerType == FingerFlexEvent2.FlexEvent.FingerType.StickRight || fingerType == FingerFlexEvent2.FlexEvent.FingerType.StickUp || fingerType == FingerFlexEvent2.FlexEvent.FingerType.StickDown;
				}
			}

			public bool HasValidLink
			{
				get
				{
					return this.linkIndex >= 0;
				}
			}

			public bool IsLinked
			{
				get
				{
					return this.tryLink && this.linkIndex >= 0;
				}
			}

			private bool ShowMainProperties
			{
				get
				{
					return !this.IsLinked || this.IsFlexTrigger;
				}
			}

			private bool ShowFlexThreshold
			{
				get
				{
					return this.ShowMainProperties;
				}
			}

			private bool ShowReleaseThreshold
			{
				get
				{
					return (!this.IsLinked || this.IsReleaseTrigger) && !this.IsFlexTrigger;
				}
			}

			public void ProcessState(bool leftHand, float flexValue)
			{
				this.currentState = ((flexValue < this.releaseThreshold) ? FingerFlexEvent2.FlexEvent.RangeState.Below : ((flexValue >= this.flexThreshold) ? FingerFlexEvent2.FlexEvent.RangeState.Above : FingerFlexEvent2.FlexEvent.RangeState.Within));
				if (this.ShowMainProperties && this.currentState != this.lastState && this.continuousProperties != null && this.continuousProperties.Count > 0)
				{
					float num = Mathf.InverseLerp(this.releaseThreshold, this.flexThreshold, flexValue);
					this.continuousProperties.ApplyAll(num);
				}
				if (this.currentState == FingerFlexEvent2.FlexEvent.RangeState.Above && this.lastState == FingerFlexEvent2.FlexEvent.RangeState.Below)
				{
					this.lastThresholdTime = Time.time;
					this.lastState = FingerFlexEvent2.FlexEvent.RangeState.Above;
					if (this.IsFlexTrigger)
					{
						UnityEvent<bool, float> unityEvent = this.unityEvent;
						if (unityEvent == null)
						{
							return;
						}
						unityEvent.Invoke(leftHand, flexValue);
						return;
					}
				}
				else if (this.currentState == FingerFlexEvent2.FlexEvent.RangeState.Below && this.lastState == FingerFlexEvent2.FlexEvent.RangeState.Above)
				{
					this.lastThresholdTime = Time.time;
					this.lastState = FingerFlexEvent2.FlexEvent.RangeState.Below;
					if (this.IsReleaseTrigger)
					{
						UnityEvent<bool, float> unityEvent2 = this.unityEvent;
						if (unityEvent2 == null)
						{
							return;
						}
						unityEvent2.Invoke(leftHand, flexValue);
					}
				}
			}

			public FingerFlexEvent2.FlexEvent.TriggerType triggerType;

			public bool tryLink = true;

			[HideInInspector]
			public int linkIndex = -1;

			[Space]
			public FingerFlexEvent2.FlexEvent.FingerType fingerType = FingerFlexEvent2.FlexEvent.FingerType.Index;

			[Space]
			public FingerFlexEvent2.FlexEvent.HandType handType;

			private const string ADVANCED = "Advanced Properties";

			[Tooltip("When this is checked, all players in the room will fire the event. Otherwise, only the local player will fire it. You should usually leave this on, unless you're using it for something local like controller haptics.")]
			public bool networked = true;

			[Range(0.01f, 0.75f)]
			public float flexThreshold = 0.75f;

			[Range(0.01f, 1f)]
			public float releaseThreshold = 0.01f;

			public ContinuousPropertyArray continuousProperties;

			public UnityEvent<bool, float> unityEvent;

			[NonSerialized]
			public bool wasHeld;

			[NonSerialized]
			public bool marginError;

			private FingerFlexEvent2.FlexEvent.RangeState currentState;

			private FingerFlexEvent2.FlexEvent.RangeState lastState;

			private float lastThresholdTime = -100000f;

			public enum TriggerType
			{
				OnFlex,
				OnRelease = 2
			}

			public enum FingerType
			{
				Thumb,
				Index,
				Middle,
				IndexAndMiddle,
				IndexOrMiddle,
				StickLeft,
				StickRight,
				StickUp,
				StickDown
			}

			public enum HandType
			{
				HeldItemHand,
				EquippedSide,
				LeftHand,
				RightHand
			}

			private enum RangeState
			{
				Below,
				Within,
				Above
			}
		}
	}
}
