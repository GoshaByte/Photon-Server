using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Photon.Pun;
using UnityEngine;

namespace MaterialCycler
{
	[RequireComponent(typeof(PhotonView))]
	public class MaterialCyclerManager : MonoBehaviour
	{
		public static MaterialCyclerManager Instance { get; private set; }

		public float SyncTimeOut { get; private set; } = 1f;

		private void Awake()
		{
			if (MaterialCyclerManager.Instance == null)
			{
				MaterialCyclerManager.Instance = this;
			}
			else if (MaterialCyclerManager.Instance != this)
			{
				Object.Destroy(this);
			}
			this._photonView = base.GetComponent<PhotonView>();
		}

		public void RegisterCycler(int key, MaterialCycler cycler)
		{
			List<MaterialCycler> list;
			if (!this._cyclers.TryGetValue(key, out list))
			{
				this._cyclers[key] = new List<MaterialCycler> { cycler };
				this._numMaterialsByKey[key] = cycler.NumMaterials;
				this._currentMaterialIndexByKey[key] = cycler.index;
				return;
			}
			if (!list.Contains(cycler))
			{
				list.Add(cycler);
			}
			if (cycler.NumMaterials != this._numMaterialsByKey[key])
			{
				throw new Exception("New cycler does not match size of other matching cyclers.");
			}
			int num = this._currentMaterialIndexByKey[key];
			if (num < 0 || num >= cycler.NumMaterials)
			{
				num = list[0].index;
				this._currentMaterialIndexByKey[key] = num;
			}
			cycler.CycleMaterial(num);
		}

		public void UnregisterCycler(MaterialCycler cycler)
		{
			int keyHash = cycler.KeyHash;
			List<MaterialCycler> list;
			if (!this._cyclers.TryGetValue(keyHash, out list))
			{
				return;
			}
			if (list.Remove(cycler) && list.Count == 0)
			{
				this._cyclers.Remove(keyHash);
				this._numMaterialsByKey.Remove(keyHash);
				this._currentMaterialIndexByKey.Remove(keyHash);
			}
		}

		public void CycleKey(int key)
		{
			int num = (this._currentMaterialIndexByKey[key] + 1) % this._numMaterialsByKey[key];
			this._photonView.RPC("RPC_CycleKey", RpcTarget.All, new object[] { key, num });
		}

		private void RPC_CycleKey(int key, int index, PhotonMessageInfo info)
		{
			List<MaterialCycler> list;
			if (!this._cyclers.TryGetValue(key, out list))
			{
				return;
			}
			this._currentMaterialIndexByKey[key] = index;
			foreach (MaterialCycler materialCycler in list)
			{
				materialCycler.CycleMaterial(index);
			}
		}

		public void Synchronize(int key, int materialIndex, Color c)
		{
			this.UpdateMaterialCycler(key, materialIndex, c);
			if (!RoomSystem.JoinedRoom)
			{
				return;
			}
			int num = MaterialCyclerManager.PackColor(c);
			this._photonView.RPC("RPC_Synchronize", RpcTarget.Others, new object[] { key, materialIndex, num });
		}

		[PunRPC]
		private void RPC_Synchronize(int key, int materialIndex, int colourPacked, PhotonMessageInfo info)
		{
			RigContainer rigContainer;
			if (!VRRigCache.Instance.TryGetVrrig(info.Sender, out rigContainer) || !FXSystem.CheckCallSpam(rigContainer.Rig.fxSettings, 21, info.SentServerTime) || materialIndex < 0)
			{
				return;
			}
			this.UpdateMaterialCycler(key, materialIndex, MaterialCyclerManager.UnPackColour(colourPacked));
		}

		private void UpdateMaterialCycler(int key, int materialIndex, Color colour)
		{
			List<MaterialCycler> list;
			if (!this._cyclers.TryGetValue(key, out list))
			{
				return;
			}
			this._currentMaterialIndexByKey[key] = materialIndex;
			foreach (MaterialCycler materialCycler in list)
			{
				materialCycler.MaterialCyclerNetworked_OnSynchronize(materialIndex, colour);
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static int PackColor(Color c)
		{
			int num = Mathf.CeilToInt(c.r * 9f);
			int num2 = Mathf.CeilToInt(c.g * 9f);
			int num3 = Mathf.CeilToInt(c.b * 9f);
			return num | (num2 << 8) | (num3 << 16);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static Color UnPackColour(int colourPacked)
		{
			int num = colourPacked & 255;
			int num2 = (colourPacked >> 8) & 255;
			int num3 = (colourPacked >> 16) & 255;
			float num4 = (float)Mathf.Clamp(num, 0, 9);
			num2 = Mathf.Clamp(num2, 0, 9);
			num3 = Mathf.Clamp(num3, 0, 9);
			float num5 = num4 / 9f;
			float num6 = (float)num2 / 9f;
			float num7 = (float)num3 / 9f;
			return new Color(num5, num6, num7);
		}

		private readonly Dictionary<int, List<MaterialCycler>> _cyclers = new Dictionary<int, List<MaterialCycler>>();

		private readonly Dictionary<int, int> _numMaterialsByKey = new Dictionary<int, int>();

		private readonly Dictionary<int, int> _currentMaterialIndexByKey = new Dictionary<int, int>();

		private PhotonView _photonView;
	}
}
