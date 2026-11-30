using System;
using GorillaExtensions;
using GorillaTag;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Events;

namespace Cosmetics
{
	public class GenericNetworkedEventsProvider : MonoBehaviour, PrefabNameSerialized
	{
		public string PrefabName
		{
			get
			{
				return this.m_prefabName;
			}
			set
			{
				this.m_prefabName = value;
			}
		}

		private void OnEnable()
		{
			if (this.myRig == null)
			{
				this.myRig = VRRig.FindCosmeticOwnerRig(this);
			}
			if (this._events == null)
			{
				this._events = base.gameObject.GetOrAddComponent<RubberDuckEvents>();
			}
			NetPlayer netPlayer = ((this.myRig != null) ? (this.myRig.creator ?? NetworkSystem.Instance.LocalPlayer) : NetworkSystem.Instance.LocalPlayer);
			if (netPlayer != null)
			{
				this._events.Init(netPlayer, this.m_prefabName);
			}
			if (this._events != null)
			{
				this._events.Activate.reliable = true;
				this._events.Activate += this.TriggerSharedEvents;
			}
		}

		private void OnDisable()
		{
			if (this._events != null)
			{
				this._events.Activate -= this.TriggerSharedEvents;
				this._events.Dispose();
				this._events = null;
			}
		}

		private void TriggerSharedEvents(int sender, int target, object[] args, PhotonMessageInfoWrapped info)
		{
			if (sender != target || info.senderID != this.myRig.creator.ActorNumber)
			{
				return;
			}
			MonkeAgent.IncrementRPCCall(info, "TriggerSharedEvents");
			if (!this.callLimiter.CheckCallTime(Time.time))
			{
				return;
			}
			this.InvokeSharedEvents(args);
		}

		private void InvokeSharedEvents(object[] args)
		{
			if (args == null || args.Length == 0)
			{
				UnityEvent unityEvent = this.sharedEvent;
				if (unityEvent == null)
				{
					return;
				}
				unityEvent.Invoke();
				return;
			}
			else
			{
				object obj = args[0];
				if (!(obj is byte))
				{
					return;
				}
				switch ((byte)obj)
				{
				case 0:
				{
					UnityEvent unityEvent2 = this.sharedEvent;
					if (unityEvent2 == null)
					{
						return;
					}
					unityEvent2.Invoke();
					return;
				}
				case 1:
				{
					obj = args[1];
					if (!(obj is int))
					{
						return;
					}
					int num = (int)obj;
					UnityEvent<int> unityEvent3 = this.sharedEvent_int;
					if (unityEvent3 == null)
					{
						return;
					}
					unityEvent3.Invoke(num);
					return;
				}
				case 2:
					obj = args[1];
					if (obj is float)
					{
						float num2 = (float)obj;
						if (float.IsFinite(num2))
						{
							UnityEvent<float> unityEvent4 = this.sharedEvent_float;
							if (unityEvent4 == null)
							{
								return;
							}
							unityEvent4.Invoke(num2);
							return;
						}
					}
					return;
				case 3:
				{
					obj = args[1];
					if (!(obj is bool))
					{
						return;
					}
					bool flag = (bool)obj;
					UnityEvent<bool> unityEvent5 = this.sharedEvent_bool;
					if (unityEvent5 == null)
					{
						return;
					}
					unityEvent5.Invoke(flag);
					return;
				}
				case 4:
					obj = args[1];
					if (obj is Vector3)
					{
						Vector3 vector = (Vector3)obj;
						float num3 = 10000f;
						if ((in vector).IsValid(in num3))
						{
							UnityEvent<Vector3> unityEvent6 = this.sharedEvent_vector3;
							if (unityEvent6 == null)
							{
								return;
							}
							unityEvent6.Invoke(vector);
							return;
						}
					}
					return;
				case 5:
				{
					string text = args[1] as string;
					if (text == null || text.Length > 10)
					{
						return;
					}
					UnityEvent<string> unityEvent7 = this.sharedEvent_string;
					if (unityEvent7 == null)
					{
						return;
					}
					unityEvent7.Invoke(text);
					return;
				}
				case 6:
				{
					obj = args[1];
					if (!(obj is long))
					{
						return;
					}
					long num4 = (long)obj;
					UnityEvent<long> unityEvent8 = this.sharedEvent_long;
					if (unityEvent8 == null)
					{
						return;
					}
					unityEvent8.Invoke(num4);
					return;
				}
				case 7:
					obj = args[1];
					if (obj is Quaternion)
					{
						Quaternion quaternion = (Quaternion)obj;
						if ((in quaternion).IsValid())
						{
							UnityEvent<Quaternion> unityEvent9 = this.sharedEvent_quaternion;
							if (unityEvent9 == null)
							{
								return;
							}
							unityEvent9.Invoke(quaternion);
							return;
						}
					}
					return;
				default:
					return;
				}
			}
		}

		private void Raise(object[] args)
		{
			if (PhotonNetwork.InRoom && this.myRig != null && this.myRig.creator != null && !this.myRig.creator.IsLocal)
			{
				return;
			}
			if (PhotonNetwork.InRoom)
			{
				RubberDuckEvents events = this._events;
				if (((events != null) ? events.Activate : null) != null)
				{
					this._events.Activate.RaiseAll(args);
					return;
				}
			}
			this.InvokeSharedEvents(args);
		}

		public void TriggerSharedEvent()
		{
			this.Raise(new object[] { 0 });
		}

		public void TriggerSharedEvent_Int(int value)
		{
			this.Raise(new object[] { 1, value });
		}

		public void TriggerSharedEvent_Float(float value)
		{
			this.Raise(new object[] { 2, value });
		}

		public void TriggerSharedEvent_Bool(bool value)
		{
			this.Raise(new object[] { 3, value });
		}

		public void TriggerSharedEvent_Vector3(Vector3 value)
		{
			this.Raise(new object[] { 4, value });
		}

		public void TriggerSharedEvent_String(string value)
		{
			this.Raise(new object[] { 5, value });
		}

		public void TriggerSharedEvent_Long(long value)
		{
			this.Raise(new object[] { 6, value });
		}

		public void TriggerSharedEvent_Quaternion(Quaternion value)
		{
			this.Raise(new object[] { 7, value });
		}

		GameObject PrefabNameSerialized.get_gameObject()
		{
			return base.gameObject;
		}

		private RubberDuckEvents _events;

		private VRRig myRig;

		private CallLimiter callLimiter = new CallLimiter(10, 1f, 0.5f);

		public UnityEvent sharedEvent;

		public UnityEvent<int> sharedEvent_int;

		public UnityEvent<float> sharedEvent_float;

		public UnityEvent<bool> sharedEvent_bool;

		public UnityEvent<Vector3> sharedEvent_vector3;

		public UnityEvent<string> sharedEvent_string;

		public UnityEvent<long> sharedEvent_long;

		public UnityEvent<Quaternion> sharedEvent_quaternion;

		[SerializeField]
		private string m_prefabName;

		private enum EventType : byte
		{
			None,
			Int,
			Float,
			Bool,
			Vector3,
			String,
			Long,
			Quaternion
		}
	}
}
