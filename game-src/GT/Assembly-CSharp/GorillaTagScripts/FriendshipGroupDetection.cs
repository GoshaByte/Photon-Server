using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GorillaExtensions;
using GorillaGameModes;
using GorillaNetworking;
using GorillaTag;
using Photon.Pun;
using Unity.Profiling;
using UnityEngine;

namespace GorillaTagScripts
{
	public class FriendshipGroupDetection : NetworkSceneObject, ITickSystemTick
	{
		public static FriendshipGroupDetection Instance { get; private set; }

		public List<Color> myBeadColors { get; private set; } = new List<Color>();

		public Color myBraceletColor { get; private set; }

		public int MyBraceletSelfIndex { get; private set; }

		public List<string> PartyMemberIDs
		{
			get
			{
				return this.myPartyMemberIDs;
			}
		}

		public bool IsInParty
		{
			get
			{
				return this.myPartyMemberIDs != null;
			}
		}

		public GroupJoinZoneAB partyZone { get; private set; }

		public bool TickRunning { get; set; }

		private void Awake()
		{
			FriendshipGroupDetection.Instance = this;
			if (this.friendshipBubble)
			{
				this.particleSystem = this.friendshipBubble.GetComponent<ParticleSystem>();
				this.audioSource = this.friendshipBubble.GetComponent<AudioSource>();
			}
			NetworkSystem.Instance.OnPlayerJoined += this.OnPlayerJoinedRoom;
		}

		private new void OnEnable()
		{
			base.OnEnable();
			TickSystem<object>.AddTickCallback(this);
		}

		private new void OnDisable()
		{
			base.OnDisable();
			TickSystem<object>.RemoveTickCallback(this);
		}

		private void OnPlayerJoinedRoom(NetPlayer joiningPlayer)
		{
			if (!this.IsInParty || NetworkSystem.Instance == null || NetworkSystem.Instance.CurrentRoom == null)
			{
				return;
			}
			bool flag = (int)NetworkSystem.Instance.CurrentRoom.MaxPlayers == NetworkSystem.Instance.RoomPlayerCount;
			Debug.Log(string.Concat(new string[]
			{
				"[FriendshipGroupDetection::OnPlayerJoinedRoom] JoiningPlayer: ",
				joiningPlayer.NickName,
				", ",
				joiningPlayer.UserId,
				" ",
				string.Format("| IsLocal: {0} | Room Full: {1}", joiningPlayer.IsLocal, flag)
			}));
			if (joiningPlayer.IsLocal)
			{
				this.lastJoinedRoomTime = (double)Time.time;
				if (!flag)
				{
					Debug.Log("[FriendshipGroupDetection::OnPlayerJoinedRoom] Delaying PartyRefresh...");
					this.wantsPartyRefreshPostJoin = true;
					return;
				}
			}
			if (flag)
			{
				this.RefreshPartyMembers();
			}
		}

		public void AddGroupZoneCallback(Action<GroupJoinZoneAB> callback)
		{
			this.groupZoneCallbacks.Add(callback);
		}

		public void RemoveGroupZoneCallback(Action<GroupJoinZoneAB> callback)
		{
			this.groupZoneCallbacks.Remove(callback);
		}

		public bool IsInMyGroup(string userID)
		{
			return this.myPartyMemberIDs != null && this.myPartyMemberIDs.Contains(userID);
		}

		public bool AnyPartyMembersOutsideFriendCollider()
		{
			if (!this.IsInParty)
			{
				return false;
			}
			foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
			{
				if (rigContainer.Rig.IsLocalPartyMember && !GorillaComputer.instance.friendJoinCollider.playerIDsCurrentlyTouching.Contains(rigContainer.Creator.UserId))
				{
					return true;
				}
			}
			return false;
		}

		public bool DidJoinLeftHanded { get; private set; }

		public void Tick()
		{
			using (FriendshipGroupDetection.profiler_Tick.Auto())
			{
				if (this.wantsPartyRefreshPostJoin && this.lastJoinedRoomTime + this.joinedRoomRefreshPartyDelay < (double)Time.time)
				{
					this.RefreshPartyMembers();
				}
				else if (this.wantsPartyRefreshPostFollowFailed && this.lastFailedToFollowPartyTime + this.failedToFollowRefreshPartyDelay < (double)Time.time)
				{
					this.RefreshPartyMembers();
				}
				List<int> list = this.playersInProvisionalGroup;
				List<int> list2 = this.playersInProvisionalGroup;
				List<int> list3 = this.tempIntList;
				this.tempIntList = list2;
				this.playersInProvisionalGroup = list3;
				Vector3 vector;
				this.UpdateProvisionalGroup(out vector);
				if (this.playersInProvisionalGroup.Count > 0)
				{
					this.friendshipBubble.transform.position = vector;
				}
				bool flag = false;
				if (list.Count == this.playersInProvisionalGroup.Count)
				{
					for (int i = 0; i < list.Count; i++)
					{
						if (list[i] != this.playersInProvisionalGroup[i])
						{
							flag = true;
							break;
						}
					}
				}
				else
				{
					flag = true;
				}
				if (flag)
				{
					this.groupCreateAfterTimestamp = Time.time + this.groupTime;
					this.amFirstProvisionalPlayer = this.playersInProvisionalGroup.Count > 0 && this.playersInProvisionalGroup[0] == NetworkSystem.Instance.LocalPlayer.ActorNumber;
					if (this.playersInProvisionalGroup.Count > 0 && !this.amFirstProvisionalPlayer)
					{
						List<int> list4 = this.tempIntList;
						list4.Clear();
						NetPlayer netPlayer = null;
						foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
						{
							VRRig rig = rigContainer.Rig;
							if (rig.creator.ActorNumber == this.playersInProvisionalGroup[0])
							{
								netPlayer = rig.creator;
								if (rig.IsLocalPartyMember)
								{
									list4.Clear();
									break;
								}
							}
							else if (rig.IsLocalPartyMember)
							{
								list4.Add(rig.creator.ActorNumber);
							}
						}
						if (list4.Count > 0)
						{
							this.photonView.RPC("NotifyPartyMerging", netPlayer.GetPlayerRef(), new object[] { list4.ToArray() });
						}
						else
						{
							this.photonView.RPC("NotifyNoPartyToMerge", netPlayer.GetPlayerRef(), Array.Empty<object>());
						}
					}
					if (this.playersInProvisionalGroup.Count == 0)
					{
						if (Time.time > this.suppressPartyCreationUntilTimestamp && this.playEffectsAfterTimestamp == 0f)
						{
							this.audioSource.GTStop();
							this.audioSource.GTPlayOneShot(this.fistBumpInterruptedAudio, 1f);
						}
						this.particleSystem.Stop();
						this.playEffectsAfterTimestamp = 0f;
					}
					else
					{
						this.playEffectsAfterTimestamp = Time.time + this.playEffectsDelay;
					}
				}
				else if (this.playEffectsAfterTimestamp > 0f && Time.time > this.playEffectsAfterTimestamp)
				{
					this.audioSource.time = 0f;
					this.audioSource.GTPlay();
					this.particleSystem.Play();
					this.playEffectsAfterTimestamp = 0f;
				}
				else if (this.playersInProvisionalGroup.Count > 0 && Time.time > this.groupCreateAfterTimestamp && this.amFirstProvisionalPlayer)
				{
					List<int> list5 = this.tempIntList;
					list5.Clear();
					list5.AddRange(this.playersInProvisionalGroup);
					int num = 0;
					if (this.IsInParty)
					{
						foreach (RigContainer rigContainer2 in VRRigCache.ActiveRigContainers)
						{
							VRRig rig2 = rigContainer2.Rig;
							if (rig2.IsLocalPartyMember)
							{
								list5.Add(rig2.creator.ActorNumber);
								num++;
							}
						}
					}
					int num2 = 0;
					foreach (int num3 in this.playersInProvisionalGroup)
					{
						int[] array;
						if (this.partyMergeIDs.TryGetValue(num3, out array))
						{
							list5.AddRange(array);
							num2++;
						}
					}
					list5.Sort();
					int[] array2 = list5.Distinct<int>().ToArray<int>();
					this.myBraceletColor = GTColor.RandomHSV(this.braceletRandomColorHSVRanges);
					this.SendPartyFormedRPC(FriendshipGroupDetection.PackColor(this.myBraceletColor), array2, false);
					this.groupCreateAfterTimestamp = Time.time + this.cooldownAfterCreatingGroup;
				}
				if (this.myPartyMemberIDs != null)
				{
					this.UpdateWarningSigns();
				}
			}
		}

		private void UpdateProvisionalGroup(out Vector3 midpoint)
		{
			using (FriendshipGroupDetection.profiler_updateProvisionalGroup.Auto())
			{
				this.playersInProvisionalGroup.Clear();
				bool flag;
				VRMap makingFist = VRRig.LocalRig.GetMakingFist(this.debug, out flag);
				if (makingFist == null || !NetworkSystem.Instance.InRoom || VRRig.LocalRig.leftHandLink.IsLinkActive() || VRRig.LocalRig.rightHandLink.IsLinkActive() || VRRigCache.ActiveRigs.Count == 0 || Time.time < this.suppressPartyCreationUntilTimestamp || (GameMode.ActiveGameMode != null && !GameMode.ActiveGameMode.CanJoinFrienship(NetworkSystem.Instance.LocalPlayer)))
				{
					midpoint = Vector3.zero;
				}
				else
				{
					this.WillJoinLeftHanded = flag;
					this.playersToPropagateFrom.Clear();
					this.provisionalGroupUsingLeftHands.Clear();
					this.playersMakingFists.Clear();
					int actorNumber = NetworkSystem.Instance.LocalPlayer.ActorNumber;
					int num = -1;
					foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
					{
						VRRig rig = rigContainer.Rig;
						bool flag2;
						VRMap makingFist2 = rig.GetMakingFist(this.debug, out flag2);
						if (makingFist2 != null && !rig.leftHandLink.IsLinkActive() && !rig.rightHandLink.IsLinkActive() && (!GameMode.ActiveGameMode.IsNotNull() || GameMode.ActiveGameMode.CanJoinFrienship(rig.Creator)))
						{
							FriendshipGroupDetection.PlayerFist playerFist = new FriendshipGroupDetection.PlayerFist
							{
								actorNumber = rig.creator.ActorNumber,
								position = makingFist2.rigTarget.position,
								isLeftHand = flag2
							};
							if (rig.isOfflineVRRig)
							{
								num = this.playersMakingFists.Count;
							}
							this.playersMakingFists.Add(playerFist);
						}
					}
					if (this.playersMakingFists.Count <= 1 || num == -1)
					{
						midpoint = Vector3.zero;
					}
					else
					{
						this.playersToPropagateFrom.Enqueue(this.playersMakingFists[num]);
						this.playersInProvisionalGroup.Add(actorNumber);
						midpoint = makingFist.rigTarget.position;
						int num2 = 1 << num;
						FriendshipGroupDetection.PlayerFist playerFist2;
						while (this.playersToPropagateFrom.TryDequeue(out playerFist2))
						{
							for (int i = 0; i < this.playersMakingFists.Count; i++)
							{
								if ((num2 & (1 << i)) == 0)
								{
									FriendshipGroupDetection.PlayerFist playerFist3 = this.playersMakingFists[i];
									if ((playerFist2.position - playerFist3.position).IsShorterThan(this.detectionRadius))
									{
										int num3 = ~this.playersInProvisionalGroup.BinarySearch(playerFist3.actorNumber);
										num2 |= 1 << i;
										this.playersInProvisionalGroup.Insert(num3, playerFist3.actorNumber);
										if (playerFist3.isLeftHand)
										{
											this.provisionalGroupUsingLeftHands.Add(playerFist3.actorNumber);
										}
										this.playersToPropagateFrom.Enqueue(playerFist3);
										midpoint += playerFist3.position;
									}
								}
							}
						}
						if (this.playersInProvisionalGroup.Count == 1)
						{
							this.playersInProvisionalGroup.Clear();
						}
						if (this.playersInProvisionalGroup.Count > 0)
						{
							midpoint /= (float)this.playersInProvisionalGroup.Count;
						}
					}
				}
			}
		}

		private void UpdateWarningSigns()
		{
			GroupJoinZoneAB groupJoinZoneAB = 0;
			if (this.myPartyMemberIDs != null)
			{
				foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
				{
					VRRig rig = rigContainer.Rig;
					if (rig.IsLocalPartyMember && !rig.isOfflineVRRig)
					{
						groupJoinZoneAB |= rig.zoneEntity.GroupZone;
					}
				}
			}
			if (groupJoinZoneAB != this.partyZone)
			{
				this.debugStr.Clear();
				foreach (RigContainer rigContainer2 in VRRigCache.ActiveRigContainers)
				{
					VRRig rig2 = rigContainer2.Rig;
					if (rig2.IsLocalPartyMember && !rig2.isOfflineVRRig)
					{
						this.debugStr.Append(string.Format("{0} in {1};", rig2.playerNameVisible, rig2.zoneEntity.GroupZone));
					}
				}
				this.partyZone = groupJoinZoneAB;
				this.CheckPartyZoneCallbacks();
			}
		}

		public void CheckPartyZoneCallbacks()
		{
			foreach (Action<GroupJoinZoneAB> action in this.groupZoneCallbacks)
			{
				action(this.partyZone);
			}
		}

		[PunRPC]
		private void NotifyNoPartyToMerge(PhotonMessageInfo info)
		{
			MonkeAgent.IncrementRPCCall(info, "NotifyNoPartyToMerge");
			if (info.Sender == null || this.partyMergeIDs == null)
			{
				return;
			}
			this.partyMergeIDs.Remove(info.Sender.ActorNumber);
		}

		[PunRPC]
		private void NotifyPartyMerging(int[] memberIDs, PhotonMessageInfo info)
		{
			MonkeAgent.IncrementRPCCall(info, "NotifyPartyMerging");
			if (memberIDs == null)
			{
				return;
			}
			if (memberIDs.Length > 10)
			{
				return;
			}
			this.partyMergeIDs[info.Sender.ActorNumber] = memberIDs;
		}

		public void SendAboutToGroupJoin()
		{
			foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
			{
				VRRig rig = rigContainer.Rig;
				Debug.Log(string.Concat(new string[]
				{
					"Sending group join to ",
					VRRigCache.ActiveRigContainers.Count.ToString(),
					" players. Party member:",
					rig.Creator.NickName,
					"Is offline rig",
					rig.isOfflineVRRig.ToString()
				}));
				if (rig.IsLocalPartyMember && !rig.isOfflineVRRig)
				{
					this.photonView.RPC("PartyMemberIsAboutToGroupJoin", rig.Creator.GetPlayerRef(), Array.Empty<object>());
				}
			}
		}

		[PunRPC]
		private void PartyMemberIsAboutToGroupJoin(PhotonMessageInfo info)
		{
			MonkeAgent.IncrementRPCCall(info, "PartyMemberIsAboutToGroupJoin");
			this.PartMemberIsAboutToGroupJoinWrapped(new PhotonMessageInfoWrapped(info));
		}

		private void PartMemberIsAboutToGroupJoinWrapped(PhotonMessageInfoWrapped wrappedInfo)
		{
			float time = Time.time;
			float num = this.aboutToGroupJoin_CooldownUntilTimestamp;
			if (wrappedInfo.senderID < NetworkSystem.Instance.LocalPlayer.ActorNumber)
			{
				this.aboutToGroupJoin_CooldownUntilTimestamp = Time.time + 5f;
				if (this.myPartyMembersHash.Contains(wrappedInfo.Sender.UserId))
				{
					PhotonNetworkController.Instance.DeferJoining(2f);
				}
			}
		}

		private void SendPartyFormedRPC(short braceletColor, int[] memberIDs, bool forceDebug)
		{
			string text = Enum.Parse<GameModeType>(GorillaComputer.instance.currentGameMode.Value, true).ToString();
			foreach (VRRig vrrig in VRRigCache.ActiveRigs)
			{
				if (this.playersInProvisionalGroup.BinarySearch(vrrig.creator.ActorNumber) >= 0)
				{
					this.photonView.RPC("PartyFormedSuccessfully", vrrig.Creator.GetPlayerRef(), new object[] { text, braceletColor, memberIDs, forceDebug });
				}
			}
		}

		[PunRPC]
		private void PartyFormedSuccessfully(string partyGameMode, short braceletColor, int[] memberIDs, bool forceDebug, PhotonMessageInfo info)
		{
			MonkeAgent.IncrementRPCCall(info, "PartyFormedSuccessfully");
			this.PartyFormedSuccesfullyWrapped(partyGameMode, braceletColor, memberIDs, forceDebug, new PhotonMessageInfoWrapped(info));
		}

		private void PartyFormedSuccesfullyWrapped(string partyGameMode, short braceletColor, int[] memberIDs, bool forceDebug, PhotonMessageInfoWrapped info)
		{
			if (memberIDs == null || memberIDs.Length > 10 || !memberIDs.Contains(info.Sender.ActorNumber) || this.playersInProvisionalGroup.IndexOf(info.Sender.ActorNumber) != 0 || Mathf.Abs(this.groupCreateAfterTimestamp - Time.time) > this.m_maxGroupJoinTimeDifference || !GameMode.IsValidGameMode(partyGameMode))
			{
				return;
			}
			if (this.IsInParty)
			{
				string text = Enum.Parse<GameModeType>(GorillaComputer.instance.currentGameMode.Value, true).ToString();
				foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
				{
					VRRig rig = rigContainer.Rig;
					if (rig.IsLocalPartyMember && !rig.isOfflineVRRig)
					{
						this.photonView.RPC("AddPartyMembers", rig.Creator.GetPlayerRef(), new object[] { text, braceletColor, memberIDs });
					}
				}
			}
			this.suppressPartyCreationUntilTimestamp = Time.time + this.cooldownAfterCreatingGroup;
			this.DidJoinLeftHanded = this.WillJoinLeftHanded;
			this.SetNewParty(partyGameMode, braceletColor, memberIDs);
		}

		[PunRPC]
		private void AddPartyMembers(string partyGameMode, short braceletColor, int[] memberIDs, PhotonMessageInfo info)
		{
			this.AddPartyMembersWrapped(partyGameMode, braceletColor, memberIDs, new PhotonMessageInfoWrapped(info));
		}

		private void AddPartyMembersWrapped(string partyGameMode, short braceletColor, int[] memberIDs, PhotonMessageInfoWrapped infoWrapped)
		{
			MonkeAgent.IncrementRPCCall(infoWrapped, "AddPartyMembersWrapped");
			if (!this.IsInParty || memberIDs == null || memberIDs.Length > 10 || !this.myPartyMembersHash.Contains(NetworkSystem.Instance.GetUserID(infoWrapped.senderID)) || !GameMode.IsValidGameMode(partyGameMode))
			{
				return;
			}
			this.SetNewParty(partyGameMode, braceletColor, memberIDs);
		}

		private void SetNewParty(string partyGameMode, short braceletColor, int[] memberIDs)
		{
			GorillaComputer.instance.SetGameModeWithoutButton(partyGameMode);
			this.myPartyMemberIDs = new List<string>();
			FriendshipGroupDetection.userIdLookup.Clear();
			foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
			{
				FriendshipGroupDetection.userIdLookup.Add(rigContainer.Creator.ActorNumber, rigContainer.Creator.UserId);
			}
			foreach (int num in memberIDs)
			{
				string text;
				if (FriendshipGroupDetection.userIdLookup.TryGetValue(num, out text))
				{
					this.myPartyMemberIDs.Add(text);
				}
			}
			this.myBraceletColor = FriendshipGroupDetection.UnpackColor(braceletColor);
			GorillaTagger.Instance.StartVibration(this.DidJoinLeftHanded, this.hapticStrength, this.hapticDuration);
			this.OnPartyMembershipChanged();
			PlayerGameEvents.MiscEvent("FriendshipGroupJoined", 1);
		}

		public void LeaveParty()
		{
			if (this.myPartyMemberIDs == null)
			{
				return;
			}
			foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
			{
				VRRig rig = rigContainer.Rig;
				if (rig.IsLocalPartyMember && !rig.isOfflineVRRig)
				{
					this.photonView.RPC("PlayerLeftParty", rig.Creator.GetPlayerRef(), Array.Empty<object>());
				}
			}
			this.myPartyMemberIDs = null;
			this.OnPartyMembershipChanged();
			PhotonNetworkController.Instance.ClearDeferredJoin();
			GorillaTagger.Instance.StartVibration(false, this.hapticStrength, this.hapticDuration);
		}

		public void OnFailedToFollowParty()
		{
			if (!this.IsInParty)
			{
				return;
			}
			this.lastFailedToFollowPartyTime = (double)Time.time;
			this.wantsPartyRefreshPostFollowFailed = true;
		}

		public void RefreshPartyMembers()
		{
			if (this.myPartyMemberIDs.IsNullOrEmpty<string>())
			{
				return;
			}
			Debug.Log("[FriendshipGroupDetection::RefreshPartyMembers] refreshing...");
			List<string> list = new List<string>(this.myPartyMemberIDs);
			Debug.Log("[FriendshipGroupDetection::RefreshPartyMembers] found " + string.Format("{0} current players in Room...", NetworkSystem.Instance.AllNetPlayers.Length));
			for (int i = 0; i < NetworkSystem.Instance.AllNetPlayers.Length; i++)
			{
				if (NetworkSystem.Instance.AllNetPlayers[i] != null)
				{
					list.Remove(NetworkSystem.Instance.AllNetPlayers[i].UserId);
				}
			}
			for (int j = 0; j < list.Count; j++)
			{
				Debug.Log("[FriendshipGroupDetection::RefreshPartyMembers] removing missing player " + list[j] + " from party...");
				this.PlayerIDLeftParty(list[j]);
			}
			this.wantsPartyRefreshPostJoin = false;
			this.wantsPartyRefreshPostFollowFailed = false;
		}

		[PunRPC]
		private void PlayerLeftParty(PhotonMessageInfo info)
		{
			MonkeAgent.IncrementRPCCall(info, "PlayerLeftParty");
			this.PlayerLeftPartyWrapped(new PhotonMessageInfoWrapped(info));
		}

		private void PlayerLeftPartyWrapped(PhotonMessageInfoWrapped infoWrapped)
		{
			if (this.myPartyMemberIDs == null)
			{
				return;
			}
			if (!this.myPartyMemberIDs.Remove(infoWrapped.Sender.UserId))
			{
				return;
			}
			if (this.myPartyMemberIDs.Count <= 1)
			{
				this.myPartyMemberIDs = null;
			}
			this.OnPartyMembershipChanged();
			GorillaTagger.Instance.StartVibration(this.DidJoinLeftHanded, this.hapticStrength, this.hapticDuration);
		}

		private void PlayerIDLeftParty(string userID)
		{
			if (this.myPartyMemberIDs == null)
			{
				return;
			}
			if (!this.myPartyMemberIDs.Remove(userID))
			{
				return;
			}
			if (this.myPartyMemberIDs.Count <= 1)
			{
				this.myPartyMemberIDs = null;
			}
			this.OnPartyMembershipChanged();
			GorillaTagger.Instance.StartVibration(this.DidJoinLeftHanded, this.hapticStrength, this.hapticDuration);
		}

		public void SendVerifyPartyMember(NetPlayer player)
		{
			this.photonView.RPC("VerifyPartyMember", player.GetPlayerRef(), Array.Empty<object>());
		}

		[PunRPC]
		private void VerifyPartyMember(PhotonMessageInfo info)
		{
			this.VerifyPartyMemberWrapped(new PhotonMessageInfoWrapped(info));
		}

		private void VerifyPartyMemberWrapped(PhotonMessageInfoWrapped infoWrapped)
		{
			MonkeAgent.IncrementRPCCall(infoWrapped, "VerifyPartyMemberWrapped");
			RigContainer rigContainer;
			if (!VRRigCache.Instance.TryGetVrrig(infoWrapped.Sender, out rigContainer) || !FXSystem.CheckCallSpam(rigContainer.Rig.fxSettings, 15, infoWrapped.SentServerTime))
			{
				return;
			}
			if (this.myPartyMemberIDs == null || !this.myPartyMemberIDs.Contains(NetworkSystem.Instance.GetUserID(infoWrapped.senderID)))
			{
				this.photonView.RPC("PlayerLeftParty", infoWrapped.Sender.GetPlayerRef(), Array.Empty<object>());
			}
		}

		public void SendRequestPartyGameMode(string gameMode)
		{
			int num = int.MaxValue;
			NetPlayer netPlayer = null;
			foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
			{
				VRRig rig = rigContainer.Rig;
				if (rig.IsLocalPartyMember && rig.creator.ActorNumber < num)
				{
					netPlayer = rig.creator;
					num = rig.creator.ActorNumber;
				}
			}
			if (netPlayer != null)
			{
				this.photonView.RPC("RequestPartyGameMode", netPlayer.GetPlayerRef(), new object[] { gameMode });
			}
		}

		[PunRPC]
		private void RequestPartyGameMode(string gameMode, PhotonMessageInfo info)
		{
			this.RequestPartyGameModeWrapped(gameMode, new PhotonMessageInfoWrapped(info));
		}

		private void RequestPartyGameModeWrapped(string gameMode, PhotonMessageInfoWrapped info)
		{
			MonkeAgent.IncrementRPCCall(info, "RequestPartyGameModeWrapped");
			if (!this.IsInParty || !this.IsInMyGroup(info.Sender.UserId) || !GameMode.IsValidGameMode(gameMode))
			{
				return;
			}
			foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
			{
				VRRig rig = rigContainer.Rig;
				if (rig.IsLocalPartyMember)
				{
					this.photonView.RPC("NotifyPartyGameModeChanged", rig.creator.GetPlayerRef(), new object[] { gameMode });
				}
			}
		}

		[PunRPC]
		private void NotifyPartyGameModeChanged(string gameMode, PhotonMessageInfo info)
		{
			this.NotifyPartyGameModeChangedWrapped(gameMode, new PhotonMessageInfoWrapped(info));
		}

		private void NotifyPartyGameModeChangedWrapped(string gameMode, PhotonMessageInfoWrapped info)
		{
			MonkeAgent.IncrementRPCCall(info, "NotifyPartyGameModeChangedWrapped");
			if (!this.IsInParty || !this.IsInMyGroup(info.Sender.UserId) || !GameMode.IsValidGameMode(gameMode))
			{
				return;
			}
			GorillaComputer.instance.SetGameModeWithoutButton(gameMode);
		}

		private void OnPartyMembershipChanged()
		{
			this.myPartyMembersHash.Clear();
			if (this.myPartyMemberIDs != null)
			{
				foreach (string text in this.myPartyMemberIDs)
				{
					this.myPartyMembersHash.Add(text);
				}
			}
			this.myBeadColors.Clear();
			FriendshipGroupDetection.tempColorLookup.Clear();
			foreach (RigContainer rigContainer in VRRigCache.ActiveRigContainers)
			{
				VRRig rig = rigContainer.Rig;
				rig.ClearPartyMemberStatus();
				if (rig.IsLocalPartyMember)
				{
					FriendshipGroupDetection.tempColorLookup.Add(rig.Creator.UserId, rig.playerColor);
				}
			}
			this.MyBraceletSelfIndex = 0;
			if (this.myPartyMemberIDs != null)
			{
				using (List<string>.Enumerator enumerator = this.myPartyMemberIDs.GetEnumerator())
				{
					while (enumerator.MoveNext())
					{
						string text2 = enumerator.Current;
						Color color;
						if (FriendshipGroupDetection.tempColorLookup.TryGetValue(text2, out color))
						{
							if (text2 == PhotonNetwork.LocalPlayer.UserId)
							{
								this.MyBraceletSelfIndex = this.myBeadColors.Count;
							}
							this.myBeadColors.Add(color);
						}
					}
					goto IL_0160;
				}
			}
			GorillaComputer.instance.SetGameModeWithoutButton(GorillaComputer.instance.lastPressedGameMode);
			this.wantsPartyRefreshPostJoin = false;
			this.wantsPartyRefreshPostFollowFailed = false;
			IL_0160:
			this.myBeadColors.Add(this.myBraceletColor);
			GorillaTagger.Instance.offlineVRRig.UpdateFriendshipBracelet();
			this.UpdateWarningSigns();
		}

		public bool IsPartyWithinCollider(GorillaFriendCollider friendCollider, bool checkLocal = false)
		{
			if (checkLocal && !friendCollider.playerIDsCurrentlyTouching.Contains(NetworkSystem.Instance.LocalPlayer.UserId))
			{
				return false;
			}
			for (int i = 0; i < VRRigCache.ActiveRigContainers.Count; i++)
			{
				VRRig rig = VRRigCache.ActiveRigContainers[i].Rig;
				if (!rig.isOfflineVRRig && rig.IsLocalPartyMember && !friendCollider.playerIDsCurrentlyTouching.Contains(rig.Creator.UserId))
				{
					return false;
				}
			}
			return true;
		}

		public static short PackColor(Color col)
		{
			return (short)(Mathf.RoundToInt(col.r * 9f) + Mathf.RoundToInt(col.g * 9f) * 10 + Mathf.RoundToInt(col.b * 9f) * 100);
		}

		public static Color UnpackColor(short data)
		{
			return new Color
			{
				r = (float)(data % 10) / 9f,
				g = (float)(data / 10 % 10) / 9f,
				b = (float)(data / 100 % 10) / 9f
			};
		}

		[SerializeField]
		private float detectionRadius = 0.5f;

		[SerializeField]
		private float groupTime = 5f;

		[SerializeField]
		private float cooldownAfterCreatingGroup = 5f;

		[SerializeField]
		private float hapticStrength = 1.5f;

		[SerializeField]
		private float hapticDuration = 2f;

		[SerializeField]
		private double joinedRoomRefreshPartyDelay = 30.0;

		[SerializeField]
		private double failedToFollowRefreshPartyDelay = 30.0;

		public bool debug;

		public double offset = 0.5;

		[SerializeField]
		private float m_maxGroupJoinTimeDifference = 1f;

		private List<string> myPartyMemberIDs;

		private HashSet<string> myPartyMembersHash = new HashSet<string>();

		private List<Action<GroupJoinZoneAB>> groupZoneCallbacks = new List<Action<GroupJoinZoneAB>>();

		[SerializeField]
		private GTColor.HSVRanges braceletRandomColorHSVRanges;

		public GameObject friendshipBubble;

		public AudioClip fistBumpInterruptedAudio;

		private ParticleSystem particleSystem;

		private AudioSource audioSource;

		private double lastJoinedRoomTime;

		private bool wantsPartyRefreshPostJoin;

		private double lastFailedToFollowPartyTime;

		private bool wantsPartyRefreshPostFollowFailed;

		private Queue<FriendshipGroupDetection.PlayerFist> playersToPropagateFrom = new Queue<FriendshipGroupDetection.PlayerFist>();

		private List<int> playersInProvisionalGroup = new List<int>();

		private List<int> provisionalGroupUsingLeftHands = new List<int>();

		private List<int> tempIntList = new List<int>();

		private bool amFirstProvisionalPlayer;

		private Dictionary<int, int[]> partyMergeIDs = new Dictionary<int, int[]>();

		private float groupCreateAfterTimestamp;

		private float playEffectsAfterTimestamp;

		[SerializeField]
		private float playEffectsDelay;

		private float suppressPartyCreationUntilTimestamp;

		private bool WillJoinLeftHanded;

		private static readonly ProfilerMarker profiler_Tick = new ProfilerMarker("GT/FriendshipGroupDetection.Tick");

		private List<FriendshipGroupDetection.PlayerFist> playersMakingFists = new List<FriendshipGroupDetection.PlayerFist>();

		private static readonly ProfilerMarker profiler_updateProvisionalGroup = new ProfilerMarker("GT/FriendshipGroupDetection.UpdateProvisionalGroup");

		private StringBuilder debugStr = new StringBuilder();

		private float aboutToGroupJoin_CooldownUntilTimestamp;

		private static Dictionary<int, string> userIdLookup = new Dictionary<int, string>();

		private static Dictionary<string, Color> tempColorLookup = new Dictionary<string, Color>();

		private struct PlayerFist
		{
			public int actorNumber;

			public Vector3 position;

			public bool isLeftHand;
		}
	}
}
