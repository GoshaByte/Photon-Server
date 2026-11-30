using System;
using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using GorillaGameModes;
using GorillaNetworking;
using JetBrains.Annotations;
using KID.Model;
using Newtonsoft.Json;
using UnityEngine;

public static class GorillaTelemetry
{
	static GorillaTelemetry()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		dictionary["User"] = null;
		dictionary["EventType"] = null;
		dictionary["ZoneId"] = null;
		dictionary["SubZoneId"] = null;
		GorillaTelemetry.gZoneEventArgs = dictionary;
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		dictionary2["User"] = null;
		dictionary2["EventType"] = null;
		dictionary2["ZoneId"] = null;
		dictionary2["SubZoneId"] = null;
		dictionary2["IsPrivateRoom"] = false;
		dictionary2["MapId"] = null;
		dictionary2["MapSource"] = null;
		GorillaTelemetry.gCustomMapZoneEventArgs = dictionary2;
		Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
		dictionary3["User"] = null;
		dictionary3["EventType"] = null;
		GorillaTelemetry.gNotifEventArgs = dictionary3;
		GorillaTelemetry.nextStayTimestamp = 0f;
		Dictionary<string, object> dictionary4 = new Dictionary<string, object>();
		dictionary4["User"] = null;
		dictionary4["EventType"] = null;
		dictionary4["game_mode"] = null;
		GorillaTelemetry.gGameModeStartEventArgs = dictionary4;
		Dictionary<string, object> dictionary5 = new Dictionary<string, object>();
		dictionary5["User"] = null;
		dictionary5["EventType"] = null;
		dictionary5["Items"] = null;
		GorillaTelemetry.gShopEventArgs = dictionary5;
		GorillaTelemetry.gSingleItemParam = new CosmeticsController.CosmeticItem[1];
		GorillaTelemetry.gSingleItemBuilderParam = new BuilderSetManager.BuilderSetStoreItem[1];
		Dictionary<string, object> dictionary6 = new Dictionary<string, object>();
		dictionary6["User"] = null;
		dictionary6["EventType"] = null;
		dictionary6["AgeCategory"] = null;
		dictionary6["VoiceChatEnabled"] = null;
		dictionary6["CustomUsernameEnabled"] = null;
		dictionary6["JoinGroups"] = null;
		GorillaTelemetry.gKidEventArgs = dictionary6;
		Dictionary<string, object> dictionary7 = new Dictionary<string, object>();
		dictionary7["User"] = null;
		dictionary7["WamGameId"] = null;
		dictionary7["WamMachineId"] = null;
		GorillaTelemetry.gWamGameStartArgs = dictionary7;
		Dictionary<string, object> dictionary8 = new Dictionary<string, object>();
		dictionary8["User"] = null;
		dictionary8["WamGameId"] = null;
		dictionary8["WamMachineId"] = null;
		dictionary8["WamMLevelNumber"] = null;
		dictionary8["WamGoodMolesShown"] = null;
		dictionary8["WamHazardMolesShown"] = null;
		dictionary8["WamLevelMinScore"] = null;
		dictionary8["WamLevelScore"] = null;
		dictionary8["WamHazardMolesHit"] = null;
		dictionary8["WamGameState"] = null;
		GorillaTelemetry.gWamLevelEndArgs = dictionary8;
		Dictionary<string, object> dictionary9 = new Dictionary<string, object>();
		dictionary9["CustomMapName"] = null;
		dictionary9["CustomMapModId"] = null;
		dictionary9["LowestFPS"] = null;
		dictionary9["LowestFPSDrawCalls"] = null;
		dictionary9["LowestFPSPlayerCount"] = null;
		dictionary9["AverageFPS"] = null;
		dictionary9["AverageDrawCalls"] = null;
		dictionary9["AveragePlayerCount"] = null;
		dictionary9["HighestFPS"] = null;
		dictionary9["HighestFPSDrawCalls"] = null;
		dictionary9["HighestFPSPlayerCount"] = null;
		dictionary9["PlaytimeInSeconds"] = null;
		GorillaTelemetry.gCustomMapPerfArgs = dictionary9;
		Dictionary<string, object> dictionary10 = new Dictionary<string, object>();
		dictionary10["User"] = null;
		dictionary10["CustomMapName"] = null;
		dictionary10["CustomMapModId"] = null;
		dictionary10["CustomMapCreator"] = null;
		dictionary10["MinPlayerCount"] = null;
		dictionary10["MaxPlayerCount"] = null;
		dictionary10["PlaytimeOnMap"] = null;
		dictionary10["PrivateRoom"] = null;
		GorillaTelemetry.gCustomMapTrackingMetrics = dictionary10;
		Dictionary<string, object> dictionary11 = new Dictionary<string, object>();
		dictionary11["User"] = null;
		dictionary11["CustomMapName"] = null;
		dictionary11["CustomMapModId"] = null;
		dictionary11["CustomMapCreator"] = null;
		GorillaTelemetry.gCustomMapDownloadMetrics = dictionary11;
		Dictionary<string, object> dictionary12 = new Dictionary<string, object>();
		dictionary12["User"] = null;
		dictionary12["CustomMapModId"] = null;
		dictionary12["CustomMapName"] = null;
		dictionary12["CreatorId"] = null;
		dictionary12["CreatorUsername"] = null;
		dictionary12["MapDateLive"] = null;
		dictionary12["MapDateUpdated"] = null;
		dictionary12["MapTags"] = null;
		dictionary12["MapSupportVersion"] = null;
		dictionary12["MapMaxPlayers"] = null;
		dictionary12["MapHasCustomGameMode"] = null;
		dictionary12["MapGravityZoneCount"] = null;
		dictionary12["MapSizeChangerCount"] = null;
		dictionary12["MapHandHoldCount"] = null;
		dictionary12["MapMapperAssetCount"] = null;
		GorillaTelemetry.gCustomMapRegistryMetrics = dictionary12;
		Dictionary<string, object> dictionary13 = new Dictionary<string, object>();
		dictionary13["User"] = null;
		dictionary13["MapId"] = null;
		dictionary13["MapSource"] = null;
		dictionary13["MapTerminal"] = null;
		dictionary13["MapTerminalPage"] = null;
		dictionary13["MapBrowseSort"] = null;
		dictionary13["MapBrowsePage"] = 0;
		dictionary13["IsPrivateRoom"] = false;
		GorillaTelemetry.gCustomMapLoadArgs = dictionary13;
		Dictionary<string, object> dictionary14 = new Dictionary<string, object>();
		dictionary14["User"] = null;
		dictionary14["SessionId"] = null;
		dictionary14["AmountSpent"] = null;
		dictionary14["BalanceBefore"] = null;
		dictionary14["BalanceAfter"] = null;
		dictionary14["OfferId"] = null;
		dictionary14["ItemId"] = null;
		dictionary14["MapLocation"] = null;
		dictionary14["CreatorId"] = null;
		dictionary14["IsPrivateRoom"] = false;
		GorillaTelemetry.gGeodeSpendArgs = dictionary14;
		GorillaTelemetry.gGhostReactorShiftStartArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_game_start",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "initial_cores_balance", null },
				{ "number_of_players", null },
				{ "start_at_beginning", null },
				{ "seconds_into_shift_at_join", null },
				{ "floor_joined", null },
				{ "player_rank", null },
				{ "is_private_room", null }
			}
		};
		GorillaTelemetry.gGhostReactorShiftEndArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_game_end",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "final_cores_balance", null },
				{ "total_cores_collected_by_player", null },
				{ "total_cores_collected_by_group", null },
				{ "total_cores_spent_by_player", null },
				{ "total_cores_spent_by_group", null },
				{ "gates_unlocked", null },
				{ "died", null },
				{ "items_purchased", null },
				{ "shift_cut_data", null },
				{ "play_duration", null },
				{ "started_late", null },
				{ "time_started", null },
				{ "reason", null },
				{ "max_number_in_game", null },
				{ "end_number_in_game", null },
				{ "items_picked_up", null },
				{ "revives", null },
				{ "num_shifts_played", null }
			}
		};
		GorillaTelemetry.gGhostReactorFloorStartArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_floor_start",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "initial_cores_balance", null },
				{ "number_of_players", null },
				{ "start_at_beginning", null },
				{ "seconds_into_shift_at_join", null },
				{ "player_rank", null },
				{ "floor", null },
				{ "preset", null },
				{ "modifier", null },
				{ "is_private_room", null }
			}
		};
		GorillaTelemetry.gGhostReactorFloorEndArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_floor_end",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "final_cores_balance", null },
				{ "total_cores_collected_by_player", null },
				{ "total_cores_collected_by_group", null },
				{ "total_cores_spent_by_player", null },
				{ "total_cores_spent_by_group", null },
				{ "gates_unlocked", null },
				{ "died", null },
				{ "items_purchased", null },
				{ "shift_cut_data", null },
				{ "play_duration", null },
				{ "started_late", null },
				{ "time_started", null },
				{ "reason", null },
				{ "max_number_in_game", null },
				{ "end_number_in_game", null },
				{ "items_picked_up", null },
				{ "revives", null },
				{ "floor", null },
				{ "preset", null },
				{ "modifier", null },
				{ "chaos_seeds_collected", null },
				{ "objectives_completed", null },
				{ "section", null },
				{ "xp_gained", null }
			}
		};
		GorillaTelemetry.gGhostReactorToolPurchasedArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_tool_purchased",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "tool", null },
				{ "tool_level", null },
				{ "cores_spent", null },
				{ "shiny_rocks_spent", null },
				{ "floor", null },
				{ "preset", null }
			}
		};
		GorillaTelemetry.gGhostReactorRankUpArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_game_rank_up",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "new_rank", null },
				{ "floor", null },
				{ "preset", null }
			}
		};
		GorillaTelemetry.gGhostReactorToolUnlockArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_game_tool_unlock",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "tool", null }
			}
		};
		GorillaTelemetry.gGhostReactorPodUpgradePurchasedArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_pod_upgrade_purchased",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "tool", null },
				{ "new_level", null },
				{ "shiny_rocks_spent", null },
				{ "juice_spent", null }
			}
		};
		GorillaTelemetry.gGhostReactorToolUpgradeArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_game_tool_upgrade",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "type", null },
				{ "tool", null },
				{ "new_level", null },
				{ "juice_spent", null },
				{ "grift_spent", null },
				{ "cores_spent", null },
				{ "floor", null },
				{ "preset", null }
			}
		};
		GorillaTelemetry.gGhostReactorChaosSeedStartArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_chaos_seed_start",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "unlock_time", null },
				{ "chaos_seeds_in_queue", null },
				{ "floor", null },
				{ "preset", null }
			}
		};
		GorillaTelemetry.gGhostReactorChaosJuiceCollectedArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_chaos_juice_collected",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "juice_collected", null },
				{ "cores_processed_by_overdrive", null }
			}
		};
		GorillaTelemetry.gGhostReactorOverdrivePurchasedArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_overdrive_purchased",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "shiny_rocks_used", null },
				{ "chaos_seeds_in_queue", null },
				{ "floor", null },
				{ "preset", null }
			}
		};
		GorillaTelemetry.gGhostReactorCreditsRefillPurchasedArgs = new GhostReactorTelemetryData
		{
			EventName = "ghost_credits_refill_purchased",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "ghost_game_id", null },
				{ "event_timestamp", null },
				{ "shiny_rocks_spent", null },
				{ "final_credits", null },
				{ "floor", null },
				{ "preset", null }
			}
		};
		GorillaTelemetry.gSuperInfectionArgs = new SuperInfectionTelemetryData
		{
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "event_timestamp", null },
				{ "total_play_time", null },
				{ "room_play_time", null },
				{ "session_play_time", null },
				{ "interval_play_time", null },
				{ "terminal_total_time", null },
				{ "terminal_interval_time", null },
				{ "time_holding_gadget_type_total", null },
				{ "time_holding_gadget_type_interval", null },
				{ "time_holding_own_gadgets_total", null },
				{ "time_holding_own_gadgets_interval", null },
				{ "time_holding_others_gadgets_total", null },
				{ "time_holding_others_gadgets_interval", null },
				{ "tags_holding_gadget_type_total", null },
				{ "tags_holding_gadget_type_interval", null },
				{ "tags_holding_own_gadgets_total", null },
				{ "tags_holding_own_gadgets_interval", null },
				{ "tags_holding_others_gadgets_total", null },
				{ "tags_holding_others_gadgets_interval", null },
				{ "resource_type_collected_total", null },
				{ "resource_type_collected_interval", null },
				{ "rounds_played_total", null },
				{ "rounds_played_interval", null },
				{ "unlocked_nodes", null },
				{ "player_count", null }
			}
		};
		GorillaTelemetry.gSuperInfectionPurchaseArgs = new SuperInfectionTelemetryData
		{
			EventName = "super_infection_purchase",
			CustomTags = new string[]
			{
				KIDTelemetry.GameVersionCustomTag,
				KIDTelemetry.GameEnvironment
			},
			BodyData = new Dictionary<string, object>
			{
				{ "event_timestamp", null },
				{ "total_play_time", null },
				{ "room_play_time", null },
				{ "session_play_time", null },
				{ "si_purchase_type", null },
				{ "si_shiny_rock_cost", null },
				{ "si_tech_points_purchased", null }
			}
		};
		GameObject gameObject = new GameObject("GorillaTelemetryBatcher");
		Object.DontDestroyOnLoad(gameObject);
		gameObject.AddComponent<GorillaTelemetry.BatchRunner>();
	}

	public static void EnqueueTelemetryEvent(string eventName, object content, [CanBeNull] string[] customTags = null)
	{
		if (content == null || string.IsNullOrWhiteSpace(eventName) || !GorillaServer.Instance.CheckIsMothershipTelemetryEnabled())
		{
			return;
		}
		if (GorillaTelemetry.telemetryEventsQueueMothership.Count > 100)
		{
			Debug.LogError("[Telemetry] Too many telemetry events!  Not enqueueing " + eventName + ": " + content.ToJson(true));
			return;
		}
		GorillaTelemetry.telemetryEventsQueueMothership.Enqueue(new MothershipAnalyticsEvent
		{
			event_name = eventName,
			event_timestamp = DateTime.UtcNow.ToString("O"),
			body = JsonConvert.SerializeObject(content),
			custom_tags = ((customTags != null && customTags.Length != 0) ? GorillaTelemetry.SerializeCustomTags(customTags) : string.Empty)
		});
	}

	private static void FlushMothershipTelemetry()
	{
		int count = GorillaTelemetry.telemetryEventsQueueMothership.Count;
		if (count == 0)
		{
			return;
		}
		MothershipAnalyticsEvent[] array = ArrayPool<MothershipAnalyticsEvent>.Shared.Rent(count);
		try
		{
			int j;
			for (j = 0; j < count; j++)
			{
				MothershipAnalyticsEvent mothershipAnalyticsEvent;
				array[j] = (GorillaTelemetry.telemetryEventsQueueMothership.TryDequeue(out mothershipAnalyticsEvent) ? mothershipAnalyticsEvent : null);
			}
			if (j == 0)
			{
				ArrayPool<MothershipAnalyticsEvent>.Shared.Return(array, false);
			}
			else
			{
				MothershipWriteEventsRequest mothershipWriteEventsRequest = new MothershipWriteEventsRequest
				{
					title_id = MothershipClientApiUnity.TitleId,
					deployment_id = MothershipClientApiUnity.DeploymentId,
					env_id = MothershipClientApiUnity.EnvironmentId,
					events = new AnalyticsRequestVector(GorillaTelemetry.GetEventListForArrayMothership(array, j))
				};
				MothershipClientApiUnity.WriteEvents(MothershipClientContext.MothershipId, mothershipWriteEventsRequest, delegate(MothershipWriteEventsResponse resp)
				{
				}, delegate(MothershipError err, int i)
				{
				});
			}
		}
		finally
		{
			ArrayPool<MothershipAnalyticsEvent>.Shared.Return(array, false);
		}
	}

	private static List<MothershipAnalyticsEvent> GetEventListForArrayMothership(MothershipAnalyticsEvent[] array, int count)
	{
		int num = 0;
		for (int i = 0; i < count; i++)
		{
			if (array[i] != null)
			{
				num++;
			}
		}
		List<MothershipAnalyticsEvent> list;
		if (!GorillaTelemetry.gListPoolMothership.TryGetValue(num, out list))
		{
			list = new List<MothershipAnalyticsEvent>(num);
			GorillaTelemetry.gListPoolMothership.TryAdd(num, list);
		}
		else
		{
			list.Clear();
		}
		string code = LocalisationManager.CurrentLanguage.Identifier.Code;
		for (int j = 0; j < count; j++)
		{
			if (array[j] != null)
			{
				list.Add(array[j]);
			}
		}
		return list;
	}

	private static bool IsConnected()
	{
		if (!NetworkSystem.Instance.InRoom)
		{
			return false;
		}
		if (GorillaTelemetry.gPlayFabAuth == null)
		{
			GorillaTelemetry.gPlayFabAuth = PlayFabAuthenticator.instance;
		}
		return !(GorillaTelemetry.gPlayFabAuth == null);
	}

	private static bool IsConnectedToPlayfab()
	{
		if (GorillaTelemetry.gPlayFabAuth == null)
		{
			GorillaTelemetry.gPlayFabAuth = PlayFabAuthenticator.instance;
		}
		return !(GorillaTelemetry.gPlayFabAuth == null);
	}

	private static bool IsConnectedIgnoreRoom()
	{
		if (GorillaTelemetry.gPlayFabAuth == null)
		{
			GorillaTelemetry.gPlayFabAuth = PlayFabAuthenticator.instance;
		}
		return !(GorillaTelemetry.gPlayFabAuth == null);
	}

	private static string PlayFabUserId()
	{
		return GorillaTelemetry.gPlayFabAuth.GetPlayFabPlayerId();
	}

	private static string SerializeCustomTags(string[] customTags)
	{
		string text = string.Empty;
		if (customTags != null && customTags.Length != 0)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			for (int i = 0; i < customTags.Length; i++)
			{
				dictionary.Add(string.Format("tag{0}", i + 1), customTags[i]);
			}
			text = JsonConvert.SerializeObject(dictionary);
		}
		return text;
	}

	public static void EnqueueZoneEvent(ZoneDef zone, GTZoneEventType zoneEventType)
	{
		if (zoneEventType == GTZoneEventType.zone_stay && Time.realtimeSinceStartup < GorillaTelemetry.nextStayTimestamp)
		{
			return;
		}
		GorillaTelemetry.nextStayTimestamp = Time.realtimeSinceStartup + (float)zone.trackStayIntervalSec;
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		if (!GorillaServer.Instance.CheckIsTZE_Enabled())
		{
			return;
		}
		string text = GorillaTelemetry.PlayFabUserId();
		string name = zoneEventType.GetName<GTZoneEventType>();
		string name2 = zone.zoneId.GetName<GTZone>();
		string name3 = zone.subZoneId.GetName<GTSubZone>();
		bool sessionIsPrivate = NetworkSystem.Instance.SessionIsPrivate;
		bool flag = zone.zoneId == GTZone.customMaps;
		Dictionary<string, object> dictionary = (flag ? GorillaTelemetry.gCustomMapZoneEventArgs : GorillaTelemetry.gZoneEventArgs);
		dictionary["User"] = text;
		dictionary["EventType"] = name;
		dictionary["ZoneId"] = name2;
		dictionary["SubZoneId"] = name3;
		dictionary["IsPrivateRoom"] = sessionIsPrivate;
		if (flag)
		{
			dictionary["MapId"] = CustomMapTelemetry.CurrentMapIdString;
			dictionary["MapSource"] = CustomMapTelemetry.CurrentMapSourceString;
		}
		GorillaTelemetry.EnqueueTelemetryEvent("telemetry_zone_event", dictionary, null);
	}

	public static bool PostCustomMapZoneEvent(GTZoneEventType zoneEventType, long mapId, string mapSource)
	{
		if (!GorillaTelemetry.IsConnectedToPlayfab())
		{
			return false;
		}
		string text = GorillaTelemetry.PlayFabUserId();
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		if (!GorillaServer.Instance.CheckIsTZE_Enabled())
		{
			return false;
		}
		bool sessionIsPrivate = NetworkSystem.Instance.SessionIsPrivate;
		Dictionary<string, object> dictionary = GorillaTelemetry.gCustomMapZoneEventArgs;
		dictionary["User"] = text;
		dictionary["EventType"] = zoneEventType.GetName<GTZoneEventType>();
		dictionary["ZoneId"] = GTZone.customMaps.GetName<GTZone>();
		dictionary["SubZoneId"] = GTSubZone.none.GetName<GTSubZone>();
		dictionary["IsPrivateRoom"] = sessionIsPrivate;
		dictionary["MapId"] = mapId.ToString();
		dictionary["MapSource"] = mapSource;
		GorillaTelemetry.EnqueueTelemetryEvent("telemetry_zone_event", dictionary, null);
		return true;
	}

	public static void PostGameModeEvent(GTGameModeEventType gameModeEvent, GameModeType gameMode)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		string text = GorillaTelemetry.PlayFabUserId();
		string name = gameModeEvent.GetName<GTGameModeEventType>();
		string name2 = gameMode.GetName<GameModeType>();
		Dictionary<string, object> dictionary = GorillaTelemetry.gGameModeStartEventArgs;
		dictionary["User"] = text;
		dictionary["EventType"] = name;
		dictionary["game_mode"] = name2;
		GorillaTelemetry.EnqueueTelemetryEvent("game_mode_played_event", dictionary, null);
	}

	public static void PostShopEvent(VRRig playerRig, GTShopEventType shopEvent, CosmeticsController.CosmeticItem item)
	{
		GorillaTelemetry.gSingleItemParam[0] = item;
		GorillaTelemetry.PostShopEvent(playerRig, shopEvent, GorillaTelemetry.gSingleItemParam);
		GorillaTelemetry.gSingleItemParam[0] = default(CosmeticsController.CosmeticItem);
	}

	private static string[] FetchItemArgs(IList<CosmeticsController.CosmeticItem> items)
	{
		int count = items.Count;
		if (count == 0)
		{
			return Array.Empty<string>();
		}
		HashSet<string> hashSet = new HashSet<string>(count);
		int num = 0;
		for (int i = 0; i < items.Count; i++)
		{
			CosmeticsController.CosmeticItem cosmeticItem = items[i];
			if (!cosmeticItem.isNullItem)
			{
				string itemName = cosmeticItem.itemName;
				if (!string.IsNullOrWhiteSpace(itemName) && !itemName.Contains("NOTHING", StringComparison.InvariantCultureIgnoreCase) && hashSet.Add(itemName))
				{
					num++;
				}
			}
		}
		string[] array = new string[num];
		hashSet.CopyTo(array);
		return array;
	}

	public static void PostShopEvent(VRRig playerRig, GTShopEventType shopEvent, IList<CosmeticsController.CosmeticItem> items)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		if (!playerRig.isLocal)
		{
			return;
		}
		string text = GorillaTelemetry.PlayFabUserId();
		string name = shopEvent.GetName<GTShopEventType>();
		string[] array = GorillaTelemetry.FetchItemArgs(items);
		Dictionary<string, object> dictionary = GorillaTelemetry.gShopEventArgs;
		dictionary["User"] = text;
		dictionary["EventType"] = name;
		dictionary["Items"] = array;
		GorillaTelemetry.EnqueueTelemetryEvent("telemetry_shop_event", dictionary, null);
	}

	public static void PostBuilderKioskEvent(VRRig playerRig, GTShopEventType shopEvent, BuilderSetManager.BuilderSetStoreItem item)
	{
		GorillaTelemetry.gSingleItemBuilderParam[0] = item;
		GorillaTelemetry.PostBuilderKioskEvent(playerRig, shopEvent, GorillaTelemetry.gSingleItemBuilderParam);
		GorillaTelemetry.gSingleItemBuilderParam[0] = default(BuilderSetManager.BuilderSetStoreItem);
	}

	private static string[] BuilderItemsToStrings(IList<BuilderSetManager.BuilderSetStoreItem> items)
	{
		int count = items.Count;
		if (count == 0)
		{
			return Array.Empty<string>();
		}
		HashSet<string> hashSet = new HashSet<string>(count);
		int num = 0;
		for (int i = 0; i < items.Count; i++)
		{
			BuilderSetManager.BuilderSetStoreItem builderSetStoreItem = items[i];
			if (!builderSetStoreItem.isNullItem)
			{
				string playfabID = builderSetStoreItem.playfabID;
				if (!string.IsNullOrWhiteSpace(playfabID) && !playfabID.Contains("NOTHING", StringComparison.InvariantCultureIgnoreCase) && hashSet.Add(playfabID))
				{
					num++;
				}
			}
		}
		string[] array = new string[num];
		hashSet.CopyTo(array);
		return array;
	}

	public static void PostBuilderKioskEvent(VRRig playerRig, GTShopEventType shopEvent, IList<BuilderSetManager.BuilderSetStoreItem> items)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		if (!playerRig.isLocal)
		{
			return;
		}
		string text = GorillaTelemetry.PlayFabUserId();
		string name = shopEvent.GetName<GTShopEventType>();
		string[] array = GorillaTelemetry.BuilderItemsToStrings(items);
		Dictionary<string, object> dictionary = GorillaTelemetry.gShopEventArgs;
		dictionary["User"] = text;
		dictionary["EventType"] = name;
		dictionary["Items"] = array;
		GorillaTelemetry.EnqueueTelemetryEvent("telemetry_shop_event", dictionary, null);
	}

	public static void PostKidEvent(bool joinGroupsEnabled, bool voiceChatEnabled, bool customUsernamesEnabled, AgeStatusType ageCategory, GTKidEventType kidEvent)
	{
		if ((double)Random.value < 0.1)
		{
			return;
		}
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		string text = GorillaTelemetry.PlayFabUserId();
		string name = kidEvent.GetName<GTKidEventType>();
		string text2 = ((ageCategory == AgeStatusType.LEGALADULT) ? "Not_Managed_Account" : "Managed_Account");
		string text3 = joinGroupsEnabled.ToString().ToUpper();
		string text4 = voiceChatEnabled.ToString().ToUpper();
		string text5 = customUsernamesEnabled.ToString().ToUpper();
		Dictionary<string, object> dictionary = GorillaTelemetry.gKidEventArgs;
		dictionary["User"] = text;
		dictionary["EventType"] = name;
		dictionary["AgeCategory"] = text2;
		dictionary["VoiceChatEnabled"] = text4;
		dictionary["CustomUsernameEnabled"] = text5;
		dictionary["JoinGroups"] = text3;
		GorillaTelemetry.EnqueueTelemetryEvent("telemetry_kid_event", dictionary, null);
	}

	public static void WamGameStart(string playerId, string gameId, string machineId)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GorillaTelemetry.gWamGameStartArgs["User"] = playerId;
		GorillaTelemetry.gWamGameStartArgs["WamGameId"] = gameId;
		GorillaTelemetry.gWamGameStartArgs["WamMachineId"] = machineId;
		GorillaTelemetry.EnqueueTelemetryEvent("telemetry_wam_gameStartEvent", GorillaTelemetry.gWamGameStartArgs, null);
	}

	public static void WamLevelEnd(string playerId, int gameId, string machineId, int currentLevelNumber, int levelGoodMolesShown, int levelHazardMolesShown, int levelMinScore, int currentScore, int levelHazardMolesHit, string currentGameResult)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GorillaTelemetry.gWamLevelEndArgs["User"] = playerId;
		GorillaTelemetry.gWamLevelEndArgs["WamGameId"] = gameId.ToString();
		GorillaTelemetry.gWamLevelEndArgs["WamMachineId"] = machineId;
		GorillaTelemetry.gWamLevelEndArgs["WamMLevelNumber"] = currentLevelNumber.ToString();
		GorillaTelemetry.gWamLevelEndArgs["WamGoodMolesShown"] = levelGoodMolesShown.ToString();
		GorillaTelemetry.gWamLevelEndArgs["WamHazardMolesShown"] = levelHazardMolesShown.ToString();
		GorillaTelemetry.gWamLevelEndArgs["WamLevelMinScore"] = levelMinScore.ToString();
		GorillaTelemetry.gWamLevelEndArgs["WamLevelScore"] = currentScore.ToString();
		GorillaTelemetry.gWamLevelEndArgs["WamHazardMolesHit"] = levelHazardMolesHit.ToString();
		GorillaTelemetry.gWamLevelEndArgs["WamGameState"] = currentGameResult;
		GorillaTelemetry.EnqueueTelemetryEvent("telemetry_wam_levelEndEvent", GorillaTelemetry.gWamLevelEndArgs, null);
	}

	public static void PostCustomMapPerformance(string mapName, long mapModId, int lowestFPS, int lowestDC, int lowestPC, int avgFPS, int avgDC, int avgPC, int highestFPS, int highestDC, int highestPC, int playtime)
	{
		if (!GorillaTelemetry.IsConnectedToPlayfab())
		{
			return;
		}
		Dictionary<string, object> dictionary = GorillaTelemetry.gCustomMapPerfArgs;
		dictionary["CustomMapName"] = mapName;
		dictionary["CustomMapModId"] = mapModId.ToString();
		dictionary["LowestFPS"] = lowestFPS.ToString();
		dictionary["LowestFPSDrawCalls"] = lowestDC.ToString();
		dictionary["LowestFPSPlayerCount"] = lowestPC.ToString();
		dictionary["AverageFPS"] = avgFPS.ToString();
		dictionary["AverageDrawCalls"] = avgDC.ToString();
		dictionary["AveragePlayerCount"] = avgPC.ToString();
		dictionary["HighestFPS"] = highestFPS.ToString();
		dictionary["HighestFPSDrawCalls"] = highestDC.ToString();
		dictionary["HighestFPSPlayerCount"] = highestPC.ToString();
		dictionary["PlaytimeInSeconds"] = playtime.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent("CustomMapPerformance", dictionary, null);
	}

	public static void PostCustomMapTracking(string mapName, long mapModId, string mapCreatorUsername, int minPlayers, int maxPlayers, int playtime, bool privateRoom)
	{
		if (!GorillaTelemetry.IsConnectedToPlayfab())
		{
			return;
		}
		int num = playtime % 60;
		int num2 = (playtime - num) / 60;
		int num3 = num2 % 60;
		int num4 = (num2 - num3) / 60;
		string text = string.Format("{0}.{1}.{2}", num4, num3, num);
		Dictionary<string, object> dictionary = GorillaTelemetry.gCustomMapTrackingMetrics;
		dictionary["User"] = GorillaTelemetry.PlayFabUserId();
		dictionary["CustomMapName"] = mapName;
		dictionary["CustomMapModId"] = mapModId.ToString();
		dictionary["CustomMapCreator"] = mapCreatorUsername;
		dictionary["MinPlayerCount"] = minPlayers.ToString();
		dictionary["MaxPlayerCount"] = maxPlayers.ToString();
		dictionary["PlaytimeInSeconds"] = playtime.ToString();
		dictionary["PrivateRoom"] = privateRoom.ToString();
		dictionary["PlaytimeOnMap"] = text;
		GorillaTelemetry.EnqueueTelemetryEvent("CustomMapTracking", dictionary, null);
	}

	public static void PostCustomMapDownloadEvent(string mapName, long mapModId, string mapCreatorUsername)
	{
	}

	public static void PostCustomMapRegistryEvent(long mapModId, string mapName, long creatorId, string creatorUsername, DateTime dateLive, DateTime dateUpdated, string[] tags, int mapSupportVersion, int maxPlayers, bool hasCustomGameMode, int gravityZoneCount, int sizeChangerCount, int handHoldCount, int mapperAssetCount)
	{
		if (!GorillaTelemetry.IsConnectedToPlayfab())
		{
			return;
		}
		Dictionary<string, object> dictionary = GorillaTelemetry.gCustomMapRegistryMetrics;
		dictionary["User"] = GorillaTelemetry.PlayFabUserId();
		dictionary["CustomMapModId"] = mapModId.ToString();
		dictionary["CustomMapName"] = mapName;
		dictionary["CreatorId"] = creatorId.ToString();
		dictionary["CreatorUsername"] = creatorUsername;
		dictionary["MapDateLive"] = dateLive.ToString("O");
		dictionary["MapDateUpdated"] = dateUpdated.ToString("O");
		dictionary["MapTags"] = tags ?? Array.Empty<string>();
		dictionary["MapSupportVersion"] = mapSupportVersion.ToString();
		dictionary["MapMaxPlayers"] = maxPlayers.ToString();
		dictionary["MapHasCustomGameMode"] = hasCustomGameMode.ToString();
		dictionary["MapGravityZoneCount"] = gravityZoneCount.ToString();
		dictionary["MapSizeChangerCount"] = sizeChangerCount.ToString();
		dictionary["MapHandHoldCount"] = handHoldCount.ToString();
		dictionary["MapMapperAssetCount"] = mapperAssetCount.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent("CustomMapRegistry", dictionary, null);
	}

	public static void PostCustomMapLoadEvent(long mapId, GTMapLoadSource mapSource, GTMapLoadOrigin mapOrigin)
	{
		if (!GorillaTelemetry.IsConnectedToPlayfab())
		{
			return;
		}
		string text = GorillaTelemetry.PlayFabUserId();
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		bool flag = NetworkSystem.Instance.InRoom && NetworkSystem.Instance.SessionIsPrivate;
		Dictionary<string, object> dictionary = GorillaTelemetry.gCustomMapLoadArgs;
		dictionary["User"] = text;
		dictionary["MapId"] = mapId.ToString();
		dictionary["MapSource"] = mapSource.GetName<GTMapLoadSource>();
		dictionary["MapTerminal"] = mapOrigin.Terminal.GetName<GTMapTerminal>();
		dictionary["MapTerminalPage"] = mapOrigin.Page.GetName<GTMapTerminalPage>();
		dictionary["MapBrowseSort"] = mapOrigin.BrowseSort.GetName<GTMapBrowseSort>();
		dictionary["MapBrowsePage"] = mapOrigin.BrowsePage;
		dictionary["IsPrivateRoom"] = flag;
		GorillaTelemetry.EnqueueTelemetryEvent("custom_map_load", dictionary, null);
	}

	public static void PostGeodeSpendEvent(string offerId, string itemId, int amountSpent, int balanceBefore, int balanceAfter)
	{
		if (!GorillaTelemetry.IsConnectedToPlayfab())
		{
			return;
		}
		string text = GorillaTelemetry.PlayFabUserId();
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		string text2 = CustomMapTelemetry.CurrentMapIdString;
		if (string.IsNullOrEmpty(text2))
		{
			ZoneEntityBSP zoneEntityBSP = ((GorillaTagger.Instance != null && GorillaTagger.Instance.offlineVRRig != null) ? GorillaTagger.Instance.offlineVRRig.zoneEntity : null);
			text2 = ((zoneEntityBSP != null) ? zoneEntityBSP.currentZone.GetName<GTZone>() : GTZone.none.GetName<GTZone>());
		}
		Dictionary<string, object> dictionary = GorillaTelemetry.gGeodeSpendArgs;
		dictionary["User"] = text;
		dictionary["SessionId"] = MothershipClientApiUnity.SessionId;
		dictionary["AmountSpent"] = amountSpent.ToString();
		dictionary["BalanceBefore"] = balanceBefore.ToString();
		dictionary["BalanceAfter"] = balanceAfter.ToString();
		dictionary["OfferId"] = offerId ?? "";
		dictionary["ItemId"] = itemId ?? "";
		dictionary["MapLocation"] = text2;
		dictionary["CreatorId"] = CustomMapTelemetry.CurrentMapCreatorIdString;
		dictionary["IsPrivateRoom"] = NetworkSystem.Instance.SessionIsPrivate;
		GorillaTelemetry.EnqueueTelemetryEvent("geode_spend", dictionary, null);
	}

	public static void GhostReactorShiftStart(string gameId, int initialCores, float timeIntoShift, bool wasPlayerInAtStart, int numPlayers, int floorJoined, string playerRank)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorShiftStartArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["initial_cores_balance"] = initialCores.ToString();
		ghostReactorTelemetryData.BodyData["number_of_players"] = numPlayers.ToString();
		ghostReactorTelemetryData.BodyData["start_at_beginning"] = wasPlayerInAtStart.ToString();
		ghostReactorTelemetryData.BodyData["seconds_into_shift_at_join"] = timeIntoShift.ToString();
		ghostReactorTelemetryData.BodyData["floor_joined"] = floorJoined.ToString();
		ghostReactorTelemetryData.BodyData["player_rank"] = playerRank;
		ghostReactorTelemetryData.BodyData["is_private_room"] = NetworkSystem.Instance.SessionIsPrivate.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorGameEnd(string gameId, int finalCores, int totalCoresCollectedByPlayer, int totalCoresCollectedByGroup, int totalCoresSpentByPlayer, int totalCoresSpentByGroup, int gatesUnlocked, int deaths, List<string> itemsPurchased, int shiftCut, bool isShiftActuallyEnding, float timeIntoShiftAtJoin, float playDuration, bool wasPlayerInAtStart, ZoneClearReason zoneClearReason, int maxNumberOfPlayersInShift, int endNumberOfPlayers, Dictionary<string, int> itemTypesHeldThisShift, int revives, int numShiftsPlayed)
	{
		if (!GorillaTelemetry.IsConnectedToPlayfab())
		{
			return;
		}
		string text = "shift_ended";
		if (!isShiftActuallyEnding)
		{
			if (zoneClearReason == ZoneClearReason.LeaveZone)
			{
				text = "left_zone";
			}
			else
			{
				text = "disconnect";
			}
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorShiftEndArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["final_cores_balance"] = finalCores.ToString();
		ghostReactorTelemetryData.BodyData["total_cores_collected_by_player"] = totalCoresCollectedByPlayer.ToString();
		ghostReactorTelemetryData.BodyData["total_cores_collected_by_group"] = totalCoresCollectedByGroup.ToString();
		ghostReactorTelemetryData.BodyData["total_cores_spent_by_player"] = totalCoresSpentByPlayer.ToString();
		ghostReactorTelemetryData.BodyData["total_cores_spent_by_group"] = totalCoresSpentByGroup.ToString();
		ghostReactorTelemetryData.BodyData["gates_unlocked"] = gatesUnlocked.ToString();
		ghostReactorTelemetryData.BodyData["died"] = deaths.ToString();
		ghostReactorTelemetryData.BodyData["items_purchased"] = itemsPurchased.ToJson(true);
		ghostReactorTelemetryData.BodyData["shift_cut_data"] = shiftCut.ToJson(true);
		ghostReactorTelemetryData.BodyData["play_duration"] = playDuration.ToString();
		ghostReactorTelemetryData.BodyData["started_late"] = (!wasPlayerInAtStart).ToString();
		ghostReactorTelemetryData.BodyData["time_started"] = timeIntoShiftAtJoin.ToString();
		ghostReactorTelemetryData.BodyData["reason"] = text;
		ghostReactorTelemetryData.BodyData["max_number_in_game"] = maxNumberOfPlayersInShift.ToString();
		ghostReactorTelemetryData.BodyData["end_number_in_game"] = endNumberOfPlayers.ToString();
		ghostReactorTelemetryData.BodyData["items_picked_up"] = itemTypesHeldThisShift.ToJson(true);
		ghostReactorTelemetryData.BodyData["revives"] = revives.ToString();
		ghostReactorTelemetryData.BodyData["num_shifts_played"] = numShiftsPlayed.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorFloorStart(string gameId, int initialCores, float timeIntoShift, bool wasPlayerInAtStart, int numPlayers, string playerRank, int floor, string preset, string modifier)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorFloorStartArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["initial_cores_balance"] = initialCores.ToString();
		ghostReactorTelemetryData.BodyData["number_of_players"] = numPlayers.ToString();
		ghostReactorTelemetryData.BodyData["start_at_beginning"] = wasPlayerInAtStart.ToString();
		ghostReactorTelemetryData.BodyData["seconds_into_shift_at_join"] = timeIntoShift.ToString();
		ghostReactorTelemetryData.BodyData["player_rank"] = playerRank;
		ghostReactorTelemetryData.BodyData["floor"] = floor.ToString();
		ghostReactorTelemetryData.BodyData["preset"] = preset;
		ghostReactorTelemetryData.BodyData["modifier"] = modifier;
		ghostReactorTelemetryData.BodyData["is_private_room"] = NetworkSystem.Instance.SessionIsPrivate.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorFloorComplete(string gameId, int finalCores, int totalCoresCollectedByPlayer, int totalCoresCollectedByGroup, int totalCoresSpentByPlayer, int totalCoresSpentByGroup, int gatesUnlocked, int deaths, List<string> itemsPurchased, int shiftCut, bool isShiftActuallyEnding, float timeIntoShiftAtJoin, float playDuration, bool wasPlayerInAtStart, ZoneClearReason zoneClearReason, int maxNumberOfPlayersInShift, int endNumberOfPlayers, Dictionary<string, int> itemTypesHeldThisShift, int revives, int floor, string preset, string modifier, int chaosSeedsCollected, bool objectivesCompleted, string section, int xpGained)
	{
		if (!GorillaTelemetry.IsConnectedToPlayfab())
		{
			return;
		}
		string text = "shift_ended";
		if (!isShiftActuallyEnding)
		{
			if (zoneClearReason == ZoneClearReason.LeaveZone)
			{
				text = "left_zone";
			}
			else
			{
				text = "disconnect";
			}
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorFloorEndArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["final_cores_balance"] = finalCores.ToString();
		ghostReactorTelemetryData.BodyData["total_cores_collected_by_player"] = totalCoresCollectedByPlayer.ToString();
		ghostReactorTelemetryData.BodyData["total_cores_collected_by_group"] = totalCoresCollectedByGroup.ToString();
		ghostReactorTelemetryData.BodyData["total_cores_spent_by_player"] = totalCoresSpentByPlayer.ToString();
		ghostReactorTelemetryData.BodyData["total_cores_spent_by_group"] = totalCoresSpentByGroup.ToString();
		ghostReactorTelemetryData.BodyData["gates_unlocked"] = gatesUnlocked.ToString();
		ghostReactorTelemetryData.BodyData["died"] = deaths.ToString();
		ghostReactorTelemetryData.BodyData["items_purchased"] = itemsPurchased.ToJson(true);
		ghostReactorTelemetryData.BodyData["shift_cut_data"] = shiftCut.ToJson(true);
		ghostReactorTelemetryData.BodyData["play_duration"] = playDuration.ToString();
		ghostReactorTelemetryData.BodyData["started_late"] = (!wasPlayerInAtStart).ToString();
		ghostReactorTelemetryData.BodyData["time_started"] = timeIntoShiftAtJoin.ToString();
		ghostReactorTelemetryData.BodyData["reason"] = text;
		ghostReactorTelemetryData.BodyData["max_number_in_game"] = maxNumberOfPlayersInShift.ToString();
		ghostReactorTelemetryData.BodyData["end_number_in_game"] = endNumberOfPlayers.ToString();
		ghostReactorTelemetryData.BodyData["items_picked_up"] = itemTypesHeldThisShift.ToJson(true);
		ghostReactorTelemetryData.BodyData["revives"] = revives.ToString();
		ghostReactorTelemetryData.BodyData["floor"] = floor.ToString();
		ghostReactorTelemetryData.BodyData["preset"] = preset;
		ghostReactorTelemetryData.BodyData["modifier"] = modifier;
		ghostReactorTelemetryData.BodyData["chaos_seeds_collected"] = chaosSeedsCollected.ToString();
		ghostReactorTelemetryData.BodyData["objectives_completed"] = objectivesCompleted.ToString();
		ghostReactorTelemetryData.BodyData["section"] = section;
		ghostReactorTelemetryData.BodyData["xp_gained"] = xpGained.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorToolPurchased(string gameId, string toolName, int toolLevel, int coresSpent, int shinyRocksSpent, int floor, string preset)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorToolPurchasedArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["tool"] = toolName;
		ghostReactorTelemetryData.BodyData["tool_level"] = toolLevel.ToString();
		ghostReactorTelemetryData.BodyData["cores_spent"] = coresSpent.ToString();
		ghostReactorTelemetryData.BodyData["shiny_rocks_spent"] = shinyRocksSpent.ToString();
		ghostReactorTelemetryData.BodyData["floor"] = floor.ToString();
		ghostReactorTelemetryData.BodyData["preset"] = preset;
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorRankUp(string gameId, string newRank, int floor, string preset)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorRankUpArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["new_rank"] = newRank;
		ghostReactorTelemetryData.BodyData["floor"] = floor.ToString();
		ghostReactorTelemetryData.BodyData["preset"] = preset;
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorToolUnlock(string gameId, string toolName)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorToolUnlockArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["tool"] = toolName;
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorPodUpgradePurchased(string gameId, string toolName, int level, int shinyRocksSpent, int juiceSpent)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorPodUpgradePurchasedArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["tool"] = toolName;
		ghostReactorTelemetryData.BodyData["new_level"] = level.ToString();
		ghostReactorTelemetryData.BodyData["shiny_rocks_spent"] = shinyRocksSpent.ToString();
		ghostReactorTelemetryData.BodyData["juice_spent"] = juiceSpent.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorToolUpgrade(string gameId, string upgradeType, string toolName, int newLevel, int juiceSpent, int griftSpent, int coresSpent, int floor, string preset)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorToolUpgradeArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["type"] = upgradeType;
		ghostReactorTelemetryData.BodyData["tool"] = toolName;
		ghostReactorTelemetryData.BodyData["new_level"] = newLevel.ToString();
		ghostReactorTelemetryData.BodyData["juice_spent"] = juiceSpent.ToString();
		ghostReactorTelemetryData.BodyData["grift_spent"] = griftSpent.ToString();
		ghostReactorTelemetryData.BodyData["cores_spent"] = coresSpent.ToString();
		ghostReactorTelemetryData.BodyData["floor"] = floor.ToString();
		ghostReactorTelemetryData.BodyData["preset"] = preset;
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorChaosSeedStart(string gameId, string unlockTime, int chaosSeedsInQueue, int floor, string preset)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorChaosSeedStartArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["unlock_time"] = unlockTime;
		ghostReactorTelemetryData.BodyData["chaos_seeds_in_queue"] = chaosSeedsInQueue.ToString();
		ghostReactorTelemetryData.BodyData["floor"] = floor.ToString();
		ghostReactorTelemetryData.BodyData["preset"] = preset;
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorChaosJuiceCollected(string gameId, int juiceCollected, int coresProcessedByOverdrive)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorChaosJuiceCollectedArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["juice_collected"] = juiceCollected.ToString();
		ghostReactorTelemetryData.BodyData["cores_processed_by_overdrive"] = coresProcessedByOverdrive.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorOverdrivePurchased(string gameId, int shinyRocksUsed, int chaosSeedsInQueue, int floor, string preset)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorOverdrivePurchasedArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["shiny_rocks_used"] = shinyRocksUsed.ToString();
		ghostReactorTelemetryData.BodyData["chaos_seeds_in_queue"] = chaosSeedsInQueue.ToString();
		ghostReactorTelemetryData.BodyData["floor"] = floor.ToString();
		ghostReactorTelemetryData.BodyData["preset"] = preset;
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public static void GhostReactorCreditsRefillPurchased(string gameId, int shinyRocksSpent, int finalCredits, int floor, string preset)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		GhostReactorTelemetryData ghostReactorTelemetryData = GorillaTelemetry.gGhostReactorCreditsRefillPurchasedArgs;
		ghostReactorTelemetryData.BodyData["ghost_game_id"] = gameId;
		ghostReactorTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		ghostReactorTelemetryData.BodyData["shiny_rocks_spent"] = shinyRocksSpent.ToString();
		ghostReactorTelemetryData.BodyData["final_credits"] = finalCredits.ToString();
		ghostReactorTelemetryData.BodyData["floor"] = floor.ToString();
		ghostReactorTelemetryData.BodyData["preset"] = preset;
		GorillaTelemetry.EnqueueTelemetryEvent(ghostReactorTelemetryData.EventName, ghostReactorTelemetryData.BodyData, ghostReactorTelemetryData.CustomTags);
	}

	public unsafe static void SuperInfectionEvent(bool roomDisconnect, float totalPlayTime, float roomPlayTime, float sessionPlayTime, float intervalPlayTime, float terminalTotalTime, float terminalIntervalTime, Dictionary<SITechTreePageId, float> timeUsingGadgetsTotal, Dictionary<SITechTreePageId, float> timeUsingGadgetsInterval, float timeUsingOwnGadgetsTotal, float timeUsingOwnGadgetsInterval, float timeUsingOthersGadgetsTotal, float timeUsingOthersGadgetsInterval, Dictionary<SITechTreePageId, int> tagsUsingGadgetsTotal, Dictionary<SITechTreePageId, int> tagsUsingGadgetsInterval, int tagsHoldingOwnGadgetsTotal, int tagsHoldingOwnGadgetsInterval, int tagsHoldingOthersGadgetsTotal, int tagsHoldingOthersGadgetsInterval, Dictionary<SIResource.ResourceType, int> resourcesGatheredTotal, Dictionary<SIResource.ResourceType, int> resourcesGatheredInterval, int roundsPlayedTotal, int roundsPlayedInterval, bool[][] unlockedNodes, int numberOfPlayers)
	{
		if (!GorillaTelemetry.IsConnectedIgnoreRoom())
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < unlockedNodes.Length; i++)
		{
			num += unlockedNodes[i].Length;
		}
		int num2 = num;
		Span<char> span;
		checked
		{
			span = new Span<char>(stackalloc byte[unchecked((UIntPtr)num2) * 2], num2);
			num = 0;
		}
		for (int j = 0; j < unlockedNodes.Length; j++)
		{
			for (int k = 0; k < unlockedNodes[j].Length; k++)
			{
				*span[num] = (unlockedNodes[j][k] ? '1' : '0');
				num++;
			}
		}
		SuperInfectionTelemetryData superInfectionTelemetryData = GorillaTelemetry.gSuperInfectionArgs;
		superInfectionTelemetryData.EventName = (roomDisconnect ? "super_infection_room_left" : "super_infection_interval");
		Dictionary<string, object> dictionary = superInfectionTelemetryData.BodyData;
		if (dictionary["tags_holding_gadget_type_total"] == null)
		{
			dictionary["tags_holding_gadget_type_total"] = new Dictionary<string, object>();
		}
		dictionary = superInfectionTelemetryData.BodyData;
		if (dictionary["tags_holding_gadget_type_interval"] == null)
		{
			dictionary["tags_holding_gadget_type_interval"] = new Dictionary<string, object>();
		}
		Dictionary<string, object> dictionary2 = (Dictionary<string, object>)superInfectionTelemetryData.BodyData["tags_holding_gadget_type_total"];
		Dictionary<string, object> dictionary3 = (Dictionary<string, object>)superInfectionTelemetryData.BodyData["tags_holding_gadget_type_interval"];
		for (int l = 0; l < 11; l++)
		{
			SITechTreePageId sitechTreePageId = (SITechTreePageId)l;
			int num3;
			tagsUsingGadgetsTotal.TryGetValue(sitechTreePageId, out num3);
			int num4;
			tagsUsingGadgetsInterval.TryGetValue(sitechTreePageId, out num4);
			string text = sitechTreePageId.ToString();
			dictionary2[text] = num3.ToString();
			dictionary3[text] = num4.ToString();
		}
		dictionary = superInfectionTelemetryData.BodyData;
		if (dictionary["resource_type_collected_total"] == null)
		{
			dictionary["resource_type_collected_total"] = new Dictionary<string, object>();
		}
		dictionary = superInfectionTelemetryData.BodyData;
		if (dictionary["resource_type_collected_interval"] == null)
		{
			dictionary["resource_type_collected_interval"] = new Dictionary<string, object>();
		}
		Dictionary<string, object> dictionary4 = (Dictionary<string, object>)superInfectionTelemetryData.BodyData["resource_type_collected_total"];
		Dictionary<string, object> dictionary5 = (Dictionary<string, object>)superInfectionTelemetryData.BodyData["resource_type_collected_interval"];
		for (int m = 0; m < 6; m++)
		{
			SIResource.ResourceType resourceType = (SIResource.ResourceType)m;
			int num5;
			resourcesGatheredTotal.TryGetValue(resourceType, out num5);
			int num6;
			resourcesGatheredInterval.TryGetValue(resourceType, out num6);
			string text2 = resourceType.ToString();
			dictionary4[text2] = num5.ToString();
			dictionary5[text2] = num6.ToString();
		}
		superInfectionTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		superInfectionTelemetryData.BodyData["total_play_time"] = totalPlayTime.ToString();
		superInfectionTelemetryData.BodyData["room_play_time"] = roomPlayTime.ToString();
		superInfectionTelemetryData.BodyData["session_play_time"] = sessionPlayTime.ToString();
		superInfectionTelemetryData.BodyData["interval_play_time"] = intervalPlayTime.ToString();
		superInfectionTelemetryData.BodyData["terminal_total_time"] = terminalTotalTime.ToString();
		superInfectionTelemetryData.BodyData["terminal_interval_time"] = terminalIntervalTime.ToString();
		superInfectionTelemetryData.BodyData["time_holding_gadget_type_total"] = timeUsingGadgetsTotal;
		superInfectionTelemetryData.BodyData["time_holding_gadget_type_interval"] = timeUsingGadgetsInterval;
		superInfectionTelemetryData.BodyData["time_holding_own_gadgets_total"] = timeUsingOwnGadgetsTotal.ToString();
		superInfectionTelemetryData.BodyData["time_holding_own_gadgets_interval"] = timeUsingOwnGadgetsInterval.ToString();
		superInfectionTelemetryData.BodyData["time_holding_others_gadgets_total"] = timeUsingOthersGadgetsTotal.ToString();
		superInfectionTelemetryData.BodyData["time_holding_others_gadgets_interval"] = timeUsingOthersGadgetsInterval.ToString();
		superInfectionTelemetryData.BodyData["tags_holding_gadget_type_total"] = dictionary2;
		superInfectionTelemetryData.BodyData["tags_holding_gadget_type_interval"] = dictionary3;
		superInfectionTelemetryData.BodyData["tags_holding_own_gadgets_total"] = tagsHoldingOwnGadgetsTotal.ToString();
		superInfectionTelemetryData.BodyData["tags_holding_own_gadgets_interval"] = tagsHoldingOwnGadgetsInterval.ToString();
		superInfectionTelemetryData.BodyData["tags_holding_others_gadgets_total"] = tagsHoldingOthersGadgetsTotal.ToString();
		superInfectionTelemetryData.BodyData["tags_holding_others_gadgets_interval"] = tagsHoldingOthersGadgetsInterval.ToString();
		superInfectionTelemetryData.BodyData["resource_type_collected_total"] = dictionary4;
		superInfectionTelemetryData.BodyData["resource_type_collected_interval"] = dictionary5;
		superInfectionTelemetryData.BodyData["rounds_played_total"] = roundsPlayedTotal.ToString();
		superInfectionTelemetryData.BodyData["rounds_played_interval"] = roundsPlayedInterval.ToString();
		superInfectionTelemetryData.BodyData["unlocked_nodes"] = new string(span);
		superInfectionTelemetryData.BodyData["player_count"] = numberOfPlayers.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent(superInfectionTelemetryData.EventName, superInfectionTelemetryData.BodyData, superInfectionTelemetryData.CustomTags);
	}

	public static void SuperInfectionEvent(string purchaseType, int shinyRockCost, int techPointsPurchased, float totalPlayTime, float roomPlayTime, float sessionPlayTime)
	{
		if (!GorillaTelemetry.IsConnectedIgnoreRoom())
		{
			return;
		}
		SuperInfectionTelemetryData superInfectionTelemetryData = GorillaTelemetry.gSuperInfectionPurchaseArgs;
		superInfectionTelemetryData.BodyData["event_timestamp"] = DateTime.Now.ToString();
		superInfectionTelemetryData.BodyData["total_play_time"] = totalPlayTime.ToString();
		superInfectionTelemetryData.BodyData["room_play_time"] = roomPlayTime.ToString();
		superInfectionTelemetryData.BodyData["session_play_time"] = sessionPlayTime.ToString();
		superInfectionTelemetryData.BodyData["si_purchase_type"] = purchaseType;
		superInfectionTelemetryData.BodyData["si_shiny_rock_cost"] = shinyRockCost.ToString();
		superInfectionTelemetryData.BodyData["si_tech_points_purchased"] = techPointsPurchased.ToString();
		GorillaTelemetry.EnqueueTelemetryEvent(superInfectionTelemetryData.EventName, superInfectionTelemetryData.BodyData, superInfectionTelemetryData.CustomTags);
	}

	public static void PostNotificationEvent(string notificationType)
	{
		if (!GorillaTelemetry.IsConnected())
		{
			return;
		}
		string text = GorillaTelemetry.PlayFabUserId();
		Dictionary<string, object> dictionary = GorillaTelemetry.gNotifEventArgs;
		dictionary["User"] = text;
		dictionary["EventType"] = notificationType;
		GorillaTelemetry.EnqueueTelemetryEvent("telemetry_ggwp_event", dictionary, null);
	}

	private static readonly float TELEMETRY_FLUSH_SEC = 10f;

	private static readonly ConcurrentQueue<MothershipAnalyticsEvent> telemetryEventsQueueMothership = new ConcurrentQueue<MothershipAnalyticsEvent>();

	private static readonly Dictionary<int, List<MothershipAnalyticsEvent>> gListPoolMothership = new Dictionary<int, List<MothershipAnalyticsEvent>>();

	private static PlayFabAuthenticator gPlayFabAuth;

	private static readonly Dictionary<string, object> gZoneEventArgs;

	private static readonly Dictionary<string, object> gCustomMapZoneEventArgs;

	private static readonly Dictionary<string, object> gNotifEventArgs;

	public static float nextStayTimestamp;

	private static readonly Dictionary<string, object> gGameModeStartEventArgs;

	private static readonly Dictionary<string, object> gShopEventArgs;

	private static CosmeticsController.CosmeticItem[] gSingleItemParam;

	private static BuilderSetManager.BuilderSetStoreItem[] gSingleItemBuilderParam;

	private static Dictionary<string, object> gKidEventArgs;

	private static readonly Dictionary<string, object> gWamGameStartArgs;

	private static readonly Dictionary<string, object> gWamLevelEndArgs;

	private static Dictionary<string, object> gCustomMapPerfArgs;

	private static Dictionary<string, object> gCustomMapTrackingMetrics;

	private static Dictionary<string, object> gCustomMapDownloadMetrics;

	private static Dictionary<string, object> gCustomMapRegistryMetrics;

	private static readonly Dictionary<string, object> gCustomMapLoadArgs;

	private static readonly Dictionary<string, object> gGeodeSpendArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorShiftStartArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorShiftEndArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorFloorStartArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorFloorEndArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorToolPurchasedArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorRankUpArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorToolUnlockArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorPodUpgradePurchasedArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorToolUpgradeArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorChaosSeedStartArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorChaosJuiceCollectedArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorOverdrivePurchasedArgs;

	private static readonly GhostReactorTelemetryData gGhostReactorCreditsRefillPurchasedArgs;

	private static readonly SuperInfectionTelemetryData gSuperInfectionArgs;

	private static readonly SuperInfectionTelemetryData gSuperInfectionPurchaseArgs;

	public static class k
	{
		public const string User = "User";

		public const string ZoneId = "ZoneId";

		public const string SubZoneId = "SubZoneId";

		public const string EventType = "EventType";

		public const string IsPrivateRoom = "IsPrivateRoom";

		public const string Items = "Items";

		public const string VoiceChatEnabled = "VoiceChatEnabled";

		public const string JoinGroups = "JoinGroups";

		public const string CustomUsernameEnabled = "CustomUsernameEnabled";

		public const string AgeCategory = "AgeCategory";

		public const string telemetry_zone_event = "telemetry_zone_event";

		public const string custom_map_load = "custom_map_load";

		public const string telemetry_shop_event = "telemetry_shop_event";

		public const string telemetry_kid_event = "telemetry_kid_event";

		public const string telemetry_ggwp_event = "telemetry_ggwp_event";

		public const string NOTHING = "NOTHING";

		public const string telemetry_wam_gameStartEvent = "telemetry_wam_gameStartEvent";

		public const string telemetry_wam_levelEndEvent = "telemetry_wam_levelEndEvent";

		public const string WamMachineId = "WamMachineId";

		public const string WamGameId = "WamGameId";

		public const string WamMLevelNumber = "WamMLevelNumber";

		public const string WamGoodMolesShown = "WamGoodMolesShown";

		public const string WamHazardMolesShown = "WamHazardMolesShown";

		public const string WamLevelMinScore = "WamLevelMinScore";

		public const string WamLevelScore = "WamLevelScore";

		public const string WamHazardMolesHit = "WamHazardMolesHit";

		public const string WamGameState = "WamGameState";

		public const string CustomMapName = "CustomMapName";

		public const string LowestFPS = "LowestFPS";

		public const string LowestFPSDrawCalls = "LowestFPSDrawCalls";

		public const string LowestFPSPlayerCount = "LowestFPSPlayerCount";

		public const string AverageFPS = "AverageFPS";

		public const string AverageDrawCalls = "AverageDrawCalls";

		public const string AveragePlayerCount = "AveragePlayerCount";

		public const string HighestFPS = "HighestFPS";

		public const string HighestFPSDrawCalls = "HighestFPSDrawCalls";

		public const string HighestFPSPlayerCount = "HighestFPSPlayerCount";

		public const string CustomMapCreator = "CustomMapCreator";

		public const string CustomMapModId = "CustomMapModId";

		public const string MinPlayerCount = "MinPlayerCount";

		public const string MaxPlayerCount = "MaxPlayerCount";

		public const string PlaytimeOnMap = "PlaytimeOnMap";

		public const string PlaytimeInSeconds = "PlaytimeInSeconds";

		public const string PrivateRoom = "PrivateRoom";

		public const string MapId = "MapId";

		public const string MapSource = "MapSource";

		public const string MapTerminal = "MapTerminal";

		public const string MapTerminalPage = "MapTerminalPage";

		public const string MapBrowseSort = "MapBrowseSort";

		public const string MapBrowsePage = "MapBrowsePage";

		public const string CustomMapRegistry = "CustomMapRegistry";

		public const string CreatorId = "CreatorId";

		public const string CreatorUsername = "CreatorUsername";

		public const string MapDateLive = "MapDateLive";

		public const string MapDateUpdated = "MapDateUpdated";

		public const string MapTags = "MapTags";

		public const string MapSupportVersion = "MapSupportVersion";

		public const string MapMaxPlayers = "MapMaxPlayers";

		public const string MapHasCustomGameMode = "MapHasCustomGameMode";

		public const string MapGravityZoneCount = "MapGravityZoneCount";

		public const string MapSizeChangerCount = "MapSizeChangerCount";

		public const string MapHandHoldCount = "MapHandHoldCount";

		public const string MapMapperAssetCount = "MapMapperAssetCount";

		public const string geode_spend = "geode_spend";

		public const string SessionId = "SessionId";

		public const string AmountSpent = "AmountSpent";

		public const string BalanceBefore = "BalanceBefore";

		public const string BalanceAfter = "BalanceAfter";

		public const string OfferId = "OfferId";

		public const string ItemId = "ItemId";

		public const string MapLocation = "MapLocation";

		public const string game_mode_played_event = "game_mode_played_event";

		public const string game_mode = "game_mode";
	}

	private class BatchRunner : MonoBehaviour
	{
		private IEnumerator Start()
		{
			for (;;)
			{
				float start = Time.realtimeSinceStartup;
				while (Time.realtimeSinceStartup < start + GorillaTelemetry.TELEMETRY_FLUSH_SEC)
				{
					yield return null;
				}
				GorillaTelemetry.FlushMothershipTelemetry();
			}
			yield break;
		}
	}
}
