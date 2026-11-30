using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Photon.Pun;
using TMPro;
using UnityEngine;

namespace Voxels
{
	public class VoxelScoreBoard : NetworkComponent
	{
		protected override void Start()
		{
			base.Start();
			this._materialNames = new string[this.materialSet.Materials.Length];
			for (int i = 0; i < this._materialNames.Length; i++)
			{
				this._materialNames[i] = this.materialSet.Materials[i].name;
			}
			this.UpdateDisplay();
		}

		private void UpdateDisplay()
		{
			if (this._entries.Count == 0)
			{
				this.text.text = "";
				return;
			}
			this.sb.Clear();
			int num = this.lineLength - (this.nameWidth + this._materialNames.Length * this.columnWidth);
			this.<UpdateDisplay>g__AddText|11_0("    NAME", this.nameWidth + num);
			foreach (string text in this._materialNames)
			{
				this.<UpdateDisplay>g__AddText|11_0(text, this.columnWidth);
			}
			this.sb.Append("\n");
			foreach (VoxelScoreBoard.VoxelScoreEntry voxelScoreEntry in this._entries)
			{
				if (Utils.PlayerInRoom(voxelScoreEntry.actorNumber))
				{
					NetPlayer netPlayer = NetPlayer.Get(voxelScoreEntry.actorNumber);
					string text2 = ((netPlayer != null) ? netPlayer.NickName : null) ?? "UNKNOWN";
					this.<UpdateDisplay>g__AddText|11_0(text2, this.nameWidth + num - this.columnOffset);
					this.<UpdateDisplay>g__AddTextRight|11_1((voxelScoreEntry.amount1 / 100).ToString(), this.columnWidth);
					if (this._materialNames.Length > 1)
					{
						this.<UpdateDisplay>g__AddTextRight|11_1((voxelScoreEntry.amount2 / 100).ToString(), this.columnWidth);
					}
					if (this._materialNames.Length > 2)
					{
						this.<UpdateDisplay>g__AddTextRight|11_1((voxelScoreEntry.amount3 / 100).ToString(), this.columnWidth);
					}
					this.sb.Append("\n");
				}
			}
			this.text.alignment = TextAlignmentOptions.TopLeft;
			this.text.text = this.sb.ToString();
		}

		protected override void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
		{
			stream.SendNext(this._entries.Count);
			foreach (VoxelScoreBoard.VoxelScoreEntry voxelScoreEntry in this._entries)
			{
				stream.SendNext(voxelScoreEntry.actorNumber);
				stream.SendNext(voxelScoreEntry.amount1);
				stream.SendNext(voxelScoreEntry.amount2);
				stream.SendNext(voxelScoreEntry.amount3);
			}
		}

		protected override void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
		{
			if (!info.Sender.IsMasterClient && !info.Sender.IsLocal)
			{
				return;
			}
			int num = (int)stream.ReceiveNext();
			if (num < 0 || num > 20)
			{
				return;
			}
			if (this._entries.Count > num)
			{
				this._entries.RemoveRange(num, this._entries.Count - num);
			}
			for (int i = 0; i < num; i++)
			{
				VoxelScoreBoard.VoxelScoreEntry voxelScoreEntry = new VoxelScoreBoard.VoxelScoreEntry
				{
					actorNumber = (int)stream.ReceiveNext(),
					amount1 = (int)stream.ReceiveNext(),
					amount2 = (int)stream.ReceiveNext(),
					amount3 = (int)stream.ReceiveNext()
				};
				if (i < this._entries.Count)
				{
					this._entries[i] = voxelScoreEntry;
				}
				else
				{
					this._entries.Add(voxelScoreEntry);
				}
			}
			if (this._materialNames != null)
			{
				this.UpdateDisplay();
			}
		}

		internal override void OnEnable()
		{
			base.OnEnable();
			VoxelEvents.OnResourcesMinedAuthority += this.OnResourcesMined;
			RoomSystem.JoinedRoomEvent += new Action(this.OnJoinedRoom);
			RoomSystem.LeftRoomEvent += new Action(this.OnLeftRoom);
			RoomSystem.PlayerJoinedEvent += new Action<NetPlayer>(this.OnPlayerEnteredRoom);
			RoomSystem.PlayerLeftEvent += new Action<NetPlayer>(this.OnPlayerLeftRoom);
		}

		internal override void OnDisable()
		{
			base.OnDisable();
			VoxelEvents.OnResourcesMinedAuthority -= this.OnResourcesMined;
			RoomSystem.JoinedRoomEvent -= new Action(this.OnJoinedRoom);
			RoomSystem.LeftRoomEvent -= new Action(this.OnLeftRoom);
			RoomSystem.PlayerJoinedEvent -= new Action<NetPlayer>(this.OnPlayerEnteredRoom);
			RoomSystem.PlayerLeftEvent -= new Action<NetPlayer>(this.OnPlayerLeftRoom);
		}

		private void OnJoinedRoom()
		{
			if (base.IsLocallyOwned)
			{
				int scoreLine = this.GetScoreLine(PhotonUtils.LocalNetPlayer);
				for (int i = 0; i < this._entries.Count; i++)
				{
					if (i != scoreLine)
					{
						this._entries.RemoveAt(i--);
					}
				}
				foreach (NetPlayer netPlayer in NetworkSystem.Instance.AllNetPlayers)
				{
					this.GetScoreLine(netPlayer);
				}
			}
			this.UpdateDisplay();
		}

		private void OnLeftRoom()
		{
			this._entries.Clear();
			this.UpdateDisplay();
		}

		private void OnPlayerEnteredRoom(NetPlayer player)
		{
			if (base.IsLocallyOwned)
			{
				this.GetScoreLine(player);
			}
			this.UpdateDisplay();
		}

		private void OnPlayerLeftRoom(NetPlayer player)
		{
			if (base.IsLocallyOwned)
			{
				for (int i = 0; i < this._entries.Count; i++)
				{
					if (this._entries[i].actorNumber == player.ActorNumber)
					{
						this._entries.RemoveAt(i);
						return;
					}
				}
			}
			this.UpdateDisplay();
		}

		private int GetScoreLine(NetPlayer player)
		{
			for (int i = 0; i < this._entries.Count; i++)
			{
				if (this._entries[i].actorNumber == player.ActorNumber)
				{
					return i;
				}
			}
			VoxelScoreBoard.VoxelScoreEntry voxelScoreEntry = new VoxelScoreBoard.VoxelScoreEntry(player.ActorNumber);
			this._entries.Add(voxelScoreEntry);
			return this._entries.Count - 1;
		}

		private void OnResourcesMined(NetPlayer player, VoxelWorld world, int[] resources)
		{
			if (world.MaterialSet != this.materialSet)
			{
				return;
			}
			int scoreLine = this.GetScoreLine(player);
			VoxelScoreBoard.VoxelScoreEntry voxelScoreEntry = this._entries[scoreLine];
			voxelScoreEntry.Add(resources);
			this._entries[scoreLine] = voxelScoreEntry;
			this.UpdateDisplay();
		}

		[CompilerGenerated]
		private void <UpdateDisplay>g__AddText|11_0(string text, int length)
		{
			if (text.Length > length)
			{
				this.sb.Append(text.Substring(0, length));
				return;
			}
			this.sb.Append(text);
			for (int i = 0; i < length - text.Length; i++)
			{
				this.sb.Append(" ");
			}
		}

		[CompilerGenerated]
		private void <UpdateDisplay>g__AddTextRight|11_1(string text, int length)
		{
			if (text.Length > length)
			{
				this.sb.Append(text.Substring(0, length));
				return;
			}
			for (int i = 0; i < length - text.Length; i++)
			{
				this.sb.Append(" ");
			}
			this.sb.Append(text);
		}

		[SerializeField]
		private VoxelMaterialSet materialSet;

		[SerializeField]
		private TMP_Text text;

		private string[] _materialNames;

		private List<VoxelScoreBoard.VoxelScoreEntry> _entries = new List<VoxelScoreBoard.VoxelScoreEntry>();

		private StringBuilder sb = new StringBuilder(220);

		public int lineLength = 50;

		public int nameWidth = 15;

		public int columnWidth = 10;

		public int columnOffset = -4;

		[Serializable]
		public struct VoxelScoreEntry
		{
			public VoxelScoreEntry(int actorNumber)
			{
				this.actorNumber = actorNumber;
				this.amount1 = 0;
				this.amount2 = 0;
				this.amount3 = 0;
			}

			public void Add(int[] resources)
			{
				this.amount1 += resources[0];
				if (resources.Length == 1)
				{
					return;
				}
				this.amount2 += resources[1];
				if (resources.Length == 2)
				{
					return;
				}
				this.amount3 += resources[2];
			}

			public int actorNumber;

			public int amount1;

			public int amount2;

			public int amount3;
		}
	}
}
