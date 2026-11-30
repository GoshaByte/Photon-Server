using System;
using System.Collections.Generic;
using GameObjectScheduling;
using GorillaNetworking;
using UnityEngine;

namespace GorillaGameModes
{
	[CreateAssetMenu(fileName = "New Game Mode Zone Map", menuName = "Game Settings/Game Mode Zone Map", order = 2)]
	public class GameModeZoneMapping : ScriptableObject
	{
		public HashSet<GameModeType> AllModes
		{
			get
			{
				this.Init();
				return this.allModes;
			}
		}

		public HashSet<GameModeType> AllMainZoneModes
		{
			get
			{
				this.Init();
				return this.allMainZoneModes;
			}
		}

		private void Init()
		{
			if (this.allModes != null)
			{
				return;
			}
			this.allModes = new HashSet<GameModeType>();
			this.allMainZoneModes = new HashSet<GameModeType>();
			for (int i = 0; i < this.defaultGameModes.Length; i++)
			{
				this.allModes.Add(this.defaultGameModes[i]);
				this.allMainZoneModes.Add(this.defaultGameModes[i]);
			}
			this.bigRoomZoneGameModesLookup = new Dictionary<GTZone, HashSet<GameModeType>>();
			this.publicZoneGameModesLookup = new Dictionary<GTZone, HashSet<GameModeType>>();
			this.privateZoneGameModesLookup = new Dictionary<GTZone, HashSet<GameModeType>>();
			for (int j = 0; j < this.zoneGameModes.Length; j++)
			{
				for (int k = 0; k < this.zoneGameModes[j].zone.Length; k++)
				{
					this.publicZoneGameModesLookup.Add(this.zoneGameModes[j].zone[k], new HashSet<GameModeType>(this.zoneGameModes[j].modes));
					GTZone gtzone = this.zoneGameModes[j].zone[k];
					if (gtzone != GTZone.customMaps && gtzone != GTZone.rotating)
					{
						this.allMainZoneModes.UnionWith(this.zoneGameModes[j].modes);
						this.allMainZoneModes.UnionWith(this.zoneGameModes[j].privateModes);
					}
					for (int l = 0; l < this.zoneGameModes[j].modes.Length; l++)
					{
						if (!this.allModes.Contains(this.zoneGameModes[j].modes[l]))
						{
							this.allModes.Add(this.zoneGameModes[j].modes[l]);
						}
					}
					if (this.zoneGameModes[j].privateModes.Length != 0)
					{
						this.privateZoneGameModesLookup.Add(this.zoneGameModes[j].zone[k], new HashSet<GameModeType>(this.zoneGameModes[j].privateModes));
						for (int m = 0; m < this.zoneGameModes[j].privateModes.Length; m++)
						{
							if (!this.allModes.Contains(this.zoneGameModes[j].privateModes[m]))
							{
								this.allModes.Add(this.zoneGameModes[j].privateModes[m]);
							}
						}
					}
					else
					{
						this.privateZoneGameModesLookup.Add(this.zoneGameModes[j].zone[k], new HashSet<GameModeType>(this.zoneGameModes[j].modes));
					}
				}
			}
			this.modeNameLookup = new Dictionary<GameModeType, string>();
			for (int n = 0; n < this.gameModeNameOverrides.Length; n++)
			{
				this.modeNameLookup.Add(this.gameModeNameOverrides[n].mode, this.gameModeNameOverrides[n].displayName);
			}
			this.isNewLookup = new HashSet<GameModeType>(this.newThisUpdate);
			this.gameModeTypeCountdownsLookup = new Dictionary<GameModeType, CountdownTextDate>();
			for (int num = 0; num < this.gameModeTypeCountdowns.Length; num++)
			{
				this.gameModeTypeCountdownsLookup.Add(this.gameModeTypeCountdowns[num].mode, this.gameModeTypeCountdowns[num].countdownTextDate);
			}
		}

		public HashSet<GameModeType> GetModesForZone(GTZone zone, bool isPrivate)
		{
			this.Init();
			if (isPrivate && this.privateZoneGameModesLookup.ContainsKey(zone))
			{
				return this.privateZoneGameModesLookup[zone];
			}
			if (this.publicZoneGameModesLookup.ContainsKey(zone))
			{
				return this.publicZoneGameModesLookup[zone];
			}
			return new HashSet<GameModeType>(this.defaultGameModes);
		}

		public bool IsBigRoomMode(GameModeType gameModeType)
		{
			for (int i = 0; i < this.bigRoomGameModes.Length; i++)
			{
				if (this.bigRoomGameModes[i] == gameModeType)
				{
					return true;
				}
			}
			return false;
		}

		internal string GetModeName(GameModeType mode)
		{
			this.Init();
			if (this.modeNameLookup.ContainsKey(mode))
			{
				return this.modeNameLookup[mode];
			}
			return mode.ToString().ToUpper();
		}

		internal bool IsNew(GameModeType mode)
		{
			this.Init();
			return this.isNewLookup.Contains(mode);
		}

		internal CountdownTextDate GetCountdown(GameModeType mode)
		{
			this.Init();
			if (this.gameModeTypeCountdownsLookup.ContainsKey(mode))
			{
				return this.gameModeTypeCountdownsLookup[mode];
			}
			return null;
		}

		internal GameModeType VerifyModeForZone(GTZone zone, GameModeType mode, bool isPrivate)
		{
			if (GorillaComputer.instance.IsPlayerInVirtualStump())
			{
				zone = GTZone.customMaps;
			}
			if (zone == GTZone.none)
			{
				if (this.allModes.Contains(mode))
				{
					return mode;
				}
				return GameModeType.Casual;
			}
			else
			{
				HashSet<GameModeType> hashSet;
				if (isPrivate && this.privateZoneGameModesLookup.ContainsKey(zone))
				{
					hashSet = this.privateZoneGameModesLookup[zone];
				}
				else if (this.publicZoneGameModesLookup.ContainsKey(zone))
				{
					hashSet = this.publicZoneGameModesLookup[zone];
				}
				else
				{
					hashSet = new HashSet<GameModeType>(this.defaultGameModes);
				}
				bool flag = PlayerPrefFlags.Check(PlayerPrefFlags.Flag.GAME_MODE_SELECTOR_IS_SUPER);
				if (!flag)
				{
					if (mode == GameModeType.SuperCasual)
					{
						mode = GameModeType.Casual;
					}
					else if (mode == GameModeType.SuperInfect)
					{
						mode = GameModeType.Infection;
					}
				}
				else if (mode == GameModeType.Casual && hashSet.Contains(GameModeType.SuperCasual))
				{
					mode = GameModeType.SuperCasual;
				}
				else if (mode == GameModeType.Infection && hashSet.Contains(GameModeType.SuperInfect))
				{
					mode = GameModeType.SuperInfect;
				}
				if (hashSet.Contains(mode))
				{
					return mode;
				}
				GameModeType gameModeType = GameModeType.Casual;
				foreach (GameModeType gameModeType2 in hashSet)
				{
					if (flag || (gameModeType2 != GameModeType.SuperCasual && gameModeType2 != GameModeType.SuperInfect))
					{
						return gameModeType2;
					}
				}
				return gameModeType;
			}
		}

		[SerializeField]
		[TextArea(4, 40)]
		private string notes;

		[SerializeField]
		private GameModeNameOverrides[] gameModeNameOverrides;

		[SerializeField]
		private GameModeType[] defaultGameModes;

		[SerializeField]
		private GameModeType[] bigRoomGameModes;

		[SerializeField]
		private ZoneGameModes[] zoneGameModes;

		[SerializeField]
		private GameModeTypeCountdown[] gameModeTypeCountdowns;

		[SerializeField]
		private GameModeType[] newThisUpdate;

		private Dictionary<GTZone, HashSet<GameModeType>> bigRoomZoneGameModesLookup;

		private Dictionary<GTZone, HashSet<GameModeType>> publicZoneGameModesLookup;

		private Dictionary<GTZone, HashSet<GameModeType>> privateZoneGameModesLookup;

		private Dictionary<GameModeType, string> modeNameLookup;

		private HashSet<GameModeType> isNewLookup;

		private Dictionary<GameModeType, CountdownTextDate> gameModeTypeCountdownsLookup;

		private HashSet<GameModeType> allModes;

		private HashSet<GameModeType> allMainZoneModes;
	}
}
