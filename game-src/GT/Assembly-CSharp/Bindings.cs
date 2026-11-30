using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AOT;
using ExitGames.Client.Photon;
using GorillaExtensions;
using GorillaLocomotion;
using GorillaTagScripts.VirtualStumpCustomMaps;
using GT_CustomMapSupportRuntime;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.XR;

[BurstCompile]
public static class Bindings
{
	public unsafe static void GameObjectBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.LuauGameObject>("GameObject").AddField("position", "Position").AddField("rotation", "Rotation").AddField("scale", "Scale")
			.AddStaticFunction("findGameObject", new lua_CFunction(Bindings.GameObjectFunctions.FindGameObject))
			.AddFunction("setCollision", new lua_CFunction(Bindings.GameObjectFunctions.SetCollision))
			.AddFunction("setVisibility", new lua_CFunction(Bindings.GameObjectFunctions.SetVisibility))
			.AddFunction("setActive", new lua_CFunction(Bindings.GameObjectFunctions.SetActive))
			.AddFunction("setText", new lua_CFunction(Bindings.GameObjectFunctions.SetText))
			.AddFunction("onTouched", new lua_CFunction(Bindings.GameObjectFunctions.OnTouched))
			.AddFunction("setVelocity", new lua_CFunction(Bindings.GameObjectFunctions.SetVelocity))
			.AddFunction("getVelocity", new lua_CFunction(Bindings.GameObjectFunctions.GetVelocity))
			.AddFunction("setColor", new lua_CFunction(Bindings.GameObjectFunctions.SetColor))
			.AddFunction("findChild", new lua_CFunction(Bindings.GameObjectFunctions.FindChildGameObject))
			.AddFunction("clone", new lua_CFunction(Bindings.GameObjectFunctions.CloneGameObject))
			.AddFunction("destroy", new lua_CFunction(Bindings.GameObjectFunctions.DestroyGameObject))
			.AddFunction("findComponent", new lua_CFunction(Bindings.GameObjectFunctions.FindComponent))
			.AddFunction("equals", new lua_CFunction(Bindings.GameObjectFunctions.Equals))
			.Build(L, true));
	}

	public unsafe static void GorillaLocomotionSettingsBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.GorillaLocomotionSettings>("PSettings").AddField("velocityLimit", null).AddField("slideVelocityLimit", null).AddField("maxJumpSpeed", null)
			.AddField("jumpMultiplier", null)
			.Build(L, false));
		Bindings.LocomotionSettings = Luau.lua_class_push<Bindings.GorillaLocomotionSettings>(L);
		Bindings.LocomotionSettings->velocityLimit = GTPlayer.Instance.velocityLimit;
		Bindings.LocomotionSettings->slideVelocityLimit = GTPlayer.Instance.slideVelocityLimit;
		Bindings.LocomotionSettings->maxJumpSpeed = 6.5f;
		Bindings.LocomotionSettings->jumpMultiplier = 1.1f;
		Luau.lua_setglobal(L, "PlayerSettings");
	}

	public unsafe static void PlayerInputBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.PlayerInput>("PInput").AddField("leftXAxis", null).AddField("rightXAxis", null).AddField("leftYAxis", null)
			.AddField("rightYAxis", null)
			.AddField("leftTrigger", null)
			.AddField("rightTrigger", null)
			.AddField("leftGrip", null)
			.AddField("rightGrip", null)
			.AddField("leftPrimaryButton", null)
			.AddField("rightPrimaryButton", null)
			.AddField("leftSecondaryButton", null)
			.AddField("rightSecondaryButton", null)
			.Build(L, false));
		Bindings.LocalPlayerInput = Luau.lua_class_push<Bindings.PlayerInput>(L);
		Bindings.UpdateInputs();
		Luau.lua_setglobal(L, "PlayerInput");
	}

	public unsafe static void UpdateInputs()
	{
		if (Bindings.LocalPlayerInput != null)
		{
			Bindings.LocalPlayerInput->leftPrimaryButton = ControllerInputPoller.PrimaryButtonPress(XRNode.LeftHand);
			Bindings.LocalPlayerInput->rightPrimaryButton = ControllerInputPoller.PrimaryButtonPress(XRNode.RightHand);
			Bindings.LocalPlayerInput->leftSecondaryButton = ControllerInputPoller.SecondaryButtonPress(XRNode.LeftHand);
			Bindings.LocalPlayerInput->rightSecondaryButton = ControllerInputPoller.SecondaryButtonPress(XRNode.RightHand);
			Bindings.LocalPlayerInput->leftGrip = ControllerInputPoller.GripFloat(XRNode.LeftHand);
			Bindings.LocalPlayerInput->rightGrip = ControllerInputPoller.GripFloat(XRNode.RightHand);
			Bindings.LocalPlayerInput->leftTrigger = ControllerInputPoller.TriggerFloat(XRNode.LeftHand);
			Bindings.LocalPlayerInput->rightTrigger = ControllerInputPoller.TriggerFloat(XRNode.RightHand);
			Vector2 vector = ControllerInputPoller.Primary2DAxis(XRNode.LeftHand);
			Vector2 vector2 = ControllerInputPoller.Primary2DAxis(XRNode.RightHand);
			Bindings.LocalPlayerInput->leftXAxis = vector.x;
			Bindings.LocalPlayerInput->leftYAxis = vector.y;
			Bindings.LocalPlayerInput->rightXAxis = vector2.x;
			Bindings.LocalPlayerInput->rightYAxis = vector2.y;
		}
	}

	public unsafe static void Vec3Builder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Vector3>("Vec3").AddField("x", null).AddField("y", null).AddField("z", null)
			.AddStaticFunction("new", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.New)))
			.AddFunction("__add", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Add)))
			.AddFunction("__sub", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Sub)))
			.AddFunction("__mul", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Mul)))
			.AddFunction("__div", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Div)))
			.AddFunction("__unm", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Unm)))
			.AddFunction("__eq", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Eq)))
			.AddFunction("__tostring", new lua_CFunction(Bindings.Vec3Functions.ToString))
			.AddFunction("toString", new lua_CFunction(Bindings.Vec3Functions.ToString))
			.AddFunction("dot", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Dot)))
			.AddFunction("cross", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Cross)))
			.AddFunction("projectOnTo", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Project)))
			.AddFunction("length", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Length)))
			.AddFunction("normalize", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Normalize)))
			.AddFunction("getSafeNormal", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.SafeNormal)))
			.AddStaticFunction("rotate", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Rotate)))
			.AddFunction("rotate", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Rotate)))
			.AddStaticFunction("distance", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Distance)))
			.AddFunction("distance", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Distance)))
			.AddStaticFunction("lerp", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Lerp)))
			.AddFunction("lerp", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.Lerp)))
			.AddProperty("zeroVector", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.ZeroVector)))
			.AddProperty("oneVector", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.OneVector)))
			.AddStaticFunction("nearlyEqual", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.Vec3Functions.NearlyEqual)))
			.Build(L, true));
	}

	public unsafe static void QuatBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Quaternion>("Quat").AddField("x", null).AddField("y", null).AddField("z", null)
			.AddField("w", null)
			.AddStaticFunction("new", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.QuatFunctions.New)))
			.AddFunction("__mul", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.QuatFunctions.Mul)))
			.AddFunction("__eq", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.QuatFunctions.Eq)))
			.AddFunction("__tostring", new lua_CFunction(Bindings.QuatFunctions.ToString))
			.AddFunction("toString", new lua_CFunction(Bindings.QuatFunctions.ToString))
			.AddStaticFunction("fromEuler", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.QuatFunctions.FromEuler)))
			.AddStaticFunction("fromDirection", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.QuatFunctions.FromDirection)))
			.AddFunction("getUpVector", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.QuatFunctions.GetUpVector)))
			.AddFunction("euler", BurstCompiler.CompileFunctionPointer<lua_CFunction>(new lua_CFunction(Bindings.QuatFunctions.Euler)))
			.Build(L, true));
	}

	public unsafe static void PlayerBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.LuauPlayer>("Player").AddField("playerID", "PlayerID").AddField("playerName", "PlayerName").AddField("playerMaterial", "PlayerMaterial")
			.AddField("isMasterClient", "IsMasterClient")
			.AddField("bodyPosition", "BodyPosition")
			.AddField("velocity", "Velocity")
			.AddField("isPCVR", "IsPCVR")
			.AddField("leftHandPosition", "LeftHandPosition")
			.AddField("rightHandPosition", "RightHandPosition")
			.AddField("headRotation", "HeadRotation")
			.AddField("leftHandRotation", "LeftHandRotation")
			.AddField("rightHandRotation", "RightHandRotation")
			.AddField("isInVStump", "IsInVStump")
			.AddField("isEntityAuthority", "IsEntityAuthority")
			.AddField("scaleMultiplier", "ScaleMultiplier")
			.AddStaticFunction("getPlayerByID", new lua_CFunction(Bindings.PlayerFunctions.GetPlayerByID))
			.Build(L, true));
	}

	public unsafe static void AIAgentBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.LuauAIAgent>("AIAgent").AddField("entityID", "EntityID").AddField("agentPosition", "EntityPosition").AddField("agentRotation", "EntityRotation")
			.AddFunction("__tostring", new lua_CFunction(Bindings.AIAgentFunctions.ToString))
			.AddFunction("toString", new lua_CFunction(Bindings.AIAgentFunctions.ToString))
			.AddFunction("setDestination", new lua_CFunction(Bindings.AIAgentFunctions.SetDestination))
			.AddFunction("destroyAgent", new lua_CFunction(Bindings.AIAgentFunctions.DestroyEntity))
			.AddFunction("playAgentAnimation", new lua_CFunction(Bindings.AIAgentFunctions.PlayAgentAnimation))
			.AddFunction("getTargetPlayer", new lua_CFunction(Bindings.AIAgentFunctions.GetTarget))
			.AddFunction("setTargetPlayer", new lua_CFunction(Bindings.AIAgentFunctions.SetTarget))
			.AddStaticFunction("findPrePlacedAIAgentByID", new lua_CFunction(Bindings.AIAgentFunctions.FindPrePlacedAIAgentByID))
			.AddStaticFunction("getAIAgentByEntityID", new lua_CFunction(Bindings.AIAgentFunctions.GetAIAgentByEntityID))
			.AddStaticFunction("spawnAIAgent", new lua_CFunction(Bindings.AIAgentFunctions.SpawnAIAgent))
			.Build(L, true));
	}

	public unsafe static void GrabbableEntityBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.LuauGrabbableEntity>("GrabbableEntity").AddField("entityID", "EntityID").AddField("entityPosition", "EntityPosition").AddField("entityRotation", "EntityRotation")
			.AddFunction("__tostring", new lua_CFunction(Bindings.GrabbableEntityFunctions.ToString))
			.AddFunction("toString", new lua_CFunction(Bindings.GrabbableEntityFunctions.ToString))
			.AddFunction("destroyGrabbable", new lua_CFunction(Bindings.GrabbableEntityFunctions.DestroyEntity))
			.AddStaticFunction("findPrePlacedGrabbableEntityByID", new lua_CFunction(Bindings.GrabbableEntityFunctions.FindPrePlacedGrabbableEntityByID))
			.AddStaticFunction("getGrabbableEntityByEntityID", new lua_CFunction(Bindings.GrabbableEntityFunctions.GetGrabbableEntityByEntityID))
			.AddStaticFunction("getHoldingActorNumberByEntityID", new lua_CFunction(Bindings.GrabbableEntityFunctions.GetHoldingActorNumberByEntityID))
			.AddStaticFunction("getHoldingActorNumberByLuauID", new lua_CFunction(Bindings.GrabbableEntityFunctions.GetHoldingActorNumberByLuauID))
			.AddStaticFunction("spawnGrabbableEntity", new lua_CFunction(Bindings.GrabbableEntityFunctions.SpawnGrabbableEntity))
			.Build(L, true));
	}

	public unsafe static void InventoryItemBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.MInventoryItem>("InventoryItem").AddField("name", "Name").AddField("quantity", "Quantity").AddField("inGameId", "InGameId")
			.AddField("displayName", "DisplayName")
			.AddField("displayDescription", "DisplayDescription")
			.AddField("id", "ID")
			.Build(L, true));
	}

	public unsafe static void OnlineErrorBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.MOnlineError>("OnlineError").AddField("name", "Name").AddField("message", "Message").AddField("errorCode", "ErrorCode")
			.AddField("httpCode", "HttpCode")
			.Build(L, true));
	}

	public unsafe static void OnlineFunctionsBuilder(lua_State* L)
	{
		Luau.lua_createtable(L, 0, 4);
		Luau.lua_pushcfunction(L, new lua_CFunction(Bindings.OnlineFunctions.GetLocalPlayerInventory), "getLocalPlayerInventory");
		Luau.lua_setfield(L, -2, "getLocalPlayerInventory");
		Luau.lua_pushcfunction(L, new lua_CFunction(Bindings.OnlineFunctions.GetInventoryForPlayer), "getInventoryForPlayer");
		Luau.lua_setfield(L, -2, "getInventoryForPlayer");
		Luau.lua_pushcfunction(L, new lua_CFunction(Bindings.OnlineFunctions.LoadStorefront), "getStore");
		Luau.lua_setfield(L, -2, "getStore");
		Luau.lua_pushcfunction(L, new lua_CFunction(Bindings.OnlineFunctions.TryPurchase), "tryPurchase");
		Luau.lua_setfield(L, -2, "tryPurchase");
		Luau.lua_pushcfunction(L, new lua_CFunction(Bindings.OnlineFunctions.TryConsume), "tryConsume");
		Luau.lua_setfield(L, -2, "tryConsume");
		Luau.lua_setglobal(L, "OnlineFunctions");
	}

	[MonoPInvokeCallback(typeof(lua_CFunction))]
	public unsafe static int LuaStartVibration(lua_State* L)
	{
		bool flag = Luau.lua_toboolean(L, 1) == 1;
		float num = (float)Luau.luaL_checknumber(L, 2);
		float num2 = (float)Luau.luaL_checknumber(L, 3);
		GorillaTagger.Instance.StartVibration(flag, num, num2);
		return 0;
	}

	[MonoPInvokeCallback(typeof(lua_CFunction))]
	public unsafe static int LuaPlaySound(lua_State* L)
	{
		int num = (int)Luau.luaL_checknumber(L, 1);
		Vector3 vector = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
		float num2 = (float)Luau.luaL_checknumber(L, 3);
		if (num < 0 || num >= VRRig.LocalRig.clipToPlay.Length)
		{
			return 0;
		}
		AudioSource.PlayClipAtPoint(VRRig.LocalRig.clipToPlay[num], vector, num2);
		return 0;
	}

	public unsafe static void RoomStateBuilder(lua_State* L)
	{
		LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.LuauRoomState>("RState").AddField("isQuest", "IsQuest").AddField("fps", "FPS").AddField("isPrivate", "IsPrivate")
			.AddField("code", "RoomCode")
			.Build(L, false));
		Bindings.RoomState = Luau.lua_class_push<Bindings.LuauRoomState>(L);
		Bindings.UpdateRoomState();
		Bindings.RoomState->IsQuest = false;
		Bindings.RoomState->IsPrivate = !PhotonNetwork.CurrentRoom.IsVisible;
		Bindings.RoomState->RoomCode = PhotonNetwork.CurrentRoom.Name;
		Luau.lua_setglobal(L, "Room");
	}

	public unsafe static void UpdateRoomState()
	{
		Bindings.RoomState->FPS = 1f / Time.smoothDeltaTime;
	}

	public static Dictionary<GameObject, IntPtr> LuauGameObjectList = new Dictionary<GameObject, IntPtr>();

	public static List<KeyValuePair<GameObject, IntPtr>> LuauGameObjectDepthList = new List<KeyValuePair<GameObject, IntPtr>>();

	public static Dictionary<IntPtr, GameObject> LuauGameObjectListReverse = new Dictionary<IntPtr, GameObject>();

	public static Dictionary<GameObject, Bindings.LuauGameObjectInitialState> LuauGameObjectStates = new Dictionary<GameObject, Bindings.LuauGameObjectInitialState>();

	public static Dictionary<GameObject, int> LuauTriggerCallbacks = new Dictionary<GameObject, int>();

	public static Dictionary<int, IntPtr> LuauPlayerList = new Dictionary<int, IntPtr>();

	public static Dictionary<int, VRRig> LuauVRRigList = new Dictionary<int, VRRig>();

	public unsafe static Bindings.GorillaLocomotionSettings* LocomotionSettings;

	public unsafe static Bindings.PlayerInput* LocalPlayerInput;

	public unsafe static Bindings.LuauRoomState* RoomState;

	public static Dictionary<int, IntPtr> LuauAIAgentList = new Dictionary<int, IntPtr>();

	public static Dictionary<int, IntPtr> LuauGrabbablesList = new Dictionary<int, IntPtr>();

	public static class LuaEmit
	{
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Emit(lua_State* L)
		{
			if (Bindings.LuaEmit.callTime < Time.time - 1f)
			{
				Bindings.LuaEmit.callTime = Time.time - 1f;
			}
			Bindings.LuaEmit.callTime += 1f / Bindings.LuaEmit.callCount;
			if (Bindings.LuaEmit.callTime > Time.time)
			{
				LuauHud.Instance.LuauLog("Emit rate limit reached, event not sent");
				return 0;
			}
			RaiseEventOptions raiseEventOptions = new RaiseEventOptions
			{
				Receivers = ReceiverGroup.Others
			};
			if (Luau.lua_type(L, 2) != 6)
			{
				Luau.luaL_errorL(L, "Argument 2 must be a table", Array.Empty<string>());
				return 0;
			}
			Luau.lua_pushnil(L);
			int num = 0;
			List<object> list = new List<object>();
			list.Add(Marshal.PtrToStringAnsi((IntPtr)((void*)Luau.luaL_checkstring(L, 1))));
			while (Luau.lua_next(L, 2) != 0 && num++ < 19)
			{
				Luau.lua_Types lua_Types = (Luau.lua_Types)Luau.lua_type(L, -1);
				if (lua_Types <= Luau.lua_Types.LUA_TNUMBER)
				{
					if (lua_Types == Luau.lua_Types.LUA_TBOOLEAN)
					{
						list.Add(Luau.lua_toboolean(L, -1) == 1);
						Luau.lua_pop(L, 1);
						continue;
					}
					if (lua_Types == Luau.lua_Types.LUA_TNUMBER)
					{
						list.Add(Luau.luaL_checknumber(L, -1));
						Luau.lua_pop(L, 1);
						continue;
					}
				}
				else if (lua_Types == Luau.lua_Types.LUA_TTABLE || lua_Types == Luau.lua_Types.LUA_TUSERDATA)
				{
					Luau.luaL_getmetafield(L, -1, "metahash");
					BurstClassInfo.ClassInfo classInfo;
					if (!BurstClassInfo.ClassList.InfoFields.Data.TryGetValue((int)Luau.luaL_checknumber(L, -1), out classInfo))
					{
						FixedString64Bytes fixedString64Bytes = "\"Internal Class Info Error No Metatable Found\"";
						Luau.luaL_errorL(L, (sbyte*)((byte*)UnsafeUtility.AddressOf<FixedString64Bytes>(ref fixedString64Bytes) + 2));
						return 0;
					}
					Luau.lua_pop(L, 1);
					FixedString32Bytes fixedString32Bytes = "Vec3";
					if ((in classInfo.Name) == (in fixedString32Bytes))
					{
						list.Add(*Luau.lua_class_get<Vector3>(L, -1));
						Luau.lua_pop(L, 1);
						continue;
					}
					fixedString32Bytes = "Quat";
					if ((in classInfo.Name) == (in fixedString32Bytes))
					{
						list.Add(*Luau.lua_class_get<Quaternion>(L, -1));
						Luau.lua_pop(L, 1);
						continue;
					}
					fixedString32Bytes = "Player";
					if ((in classInfo.Name) == (in fixedString32Bytes))
					{
						int playerID = Luau.lua_class_get<Bindings.LuauPlayer>(L, -1)->PlayerID;
						NetPlayer netPlayer = null;
						foreach (NetPlayer netPlayer2 in RoomSystem.PlayersInRoom)
						{
							if (netPlayer2.ActorNumber == playerID)
							{
								netPlayer = netPlayer2;
							}
						}
						if (netPlayer == null)
						{
							list.Add(null);
						}
						else
						{
							list.Add(netPlayer.GetPlayerRef());
						}
						Luau.lua_pop(L, 1);
						continue;
					}
					FixedString32Bytes fixedString32Bytes2 = "\"Unknown Type in table\"";
					Luau.luaL_errorL(L, (sbyte*)((byte*)UnsafeUtility.AddressOf<FixedString32Bytes>(ref fixedString32Bytes2) + 2));
					continue;
				}
				FixedString32Bytes fixedString32Bytes3 = "\"Unknown Type in table\"";
				Luau.luaL_errorL(L, (sbyte*)((byte*)UnsafeUtility.AddressOf<FixedString32Bytes>(ref fixedString32Bytes3) + 2));
				return 0;
			}
			if (PhotonNetwork.InRoom)
			{
				PhotonNetwork.RaiseEvent(180, list.ToArray(), raiseEventOptions, SendOptions.SendReliable);
			}
			return 0;
		}

		public const int MaxEmitEventArgs = 19;

		private static float callTime = 0f;

		private static float callCount = 20f;
	}

	[BurstCompile]
	public struct LuauGameObject
	{
		public Vector3 Position;

		public Quaternion Rotation;

		public Vector3 Scale;
	}

	[BurstCompile]
	public struct LuauGameObjectInitialState
	{
		public Vector3 Position;

		public Quaternion Rotation;

		public Vector3 Scale;

		public bool Visible;

		public bool Collidable;

		public bool Created;
	}

	[BurstCompile]
	public static class GameObjectFunctions
	{
		public static int GetDepth(GameObject gameObject)
		{
			int num = 0;
			Transform transform = gameObject.transform;
			while (transform.parent != null)
			{
				num++;
				transform = transform.parent;
			}
			return num;
		}

		public static void UpdateDepthList()
		{
			Bindings.LuauGameObjectDepthList.Clear();
			Bindings.LuauGameObjectDepthList = Bindings.LuauGameObjectList.OrderByDescending<KeyValuePair<GameObject, IntPtr>, int>((KeyValuePair<GameObject, IntPtr> kv) => Bindings.GameObjectFunctions.GetDepth(kv.Key)).ToList<KeyValuePair<GameObject, IntPtr>>();
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int New(lua_State* L)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			Bindings.LuauGameObject* ptr = Luau.lua_class_push<Bindings.LuauGameObject>(L);
			ptr->Position = gameObject.transform.position;
			ptr->Rotation = gameObject.transform.rotation;
			ptr->Scale = gameObject.transform.localScale;
			Bindings.LuauGameObjectList.TryAdd(gameObject, (IntPtr)((void*)ptr));
			Bindings.LuauGameObjectListReverse.TryAdd((IntPtr)((void*)ptr), gameObject);
			return 1;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int FindGameObject(lua_State* L)
		{
			GameObject gameObject = GameObject.Find(new string((sbyte*)Luau.luaL_checkstring(L, 1)));
			if (!(gameObject != null))
			{
				return 0;
			}
			if (!CustomMapLoader.IsCustomScene(gameObject.scene.name))
			{
				return 0;
			}
			IntPtr intPtr;
			if (Bindings.LuauGameObjectList.TryGetValue(gameObject, out intPtr))
			{
				Luau.lua_class_push(L, "GameObject", intPtr);
			}
			else
			{
				Bindings.LuauGameObject* ptr = Luau.lua_class_push<Bindings.LuauGameObject>(L);
				ptr->Position = gameObject.transform.position;
				ptr->Rotation = gameObject.transform.rotation;
				ptr->Scale = gameObject.transform.localScale;
				Bindings.LuauGameObjectInitialState luauGameObjectInitialState = default(Bindings.LuauGameObjectInitialState);
				luauGameObjectInitialState.Position = gameObject.transform.localPosition;
				luauGameObjectInitialState.Rotation = gameObject.transform.localRotation;
				luauGameObjectInitialState.Scale = gameObject.transform.localScale;
				luauGameObjectInitialState.Visible = true;
				luauGameObjectInitialState.Collidable = true;
				luauGameObjectInitialState.Created = false;
				MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
				Collider component2 = gameObject.GetComponent<Collider>();
				if (component2.IsNotNull())
				{
					luauGameObjectInitialState.Collidable = component2.enabled;
				}
				if (component.IsNotNull())
				{
					luauGameObjectInitialState.Visible = component.enabled;
				}
				Bindings.LuauGameObjectList.TryAdd(gameObject, (IntPtr)((void*)ptr));
				Bindings.LuauGameObjectListReverse.TryAdd((IntPtr)((void*)ptr), gameObject);
				Bindings.LuauGameObjectStates.TryAdd(gameObject, luauGameObjectInitialState);
				Bindings.GameObjectFunctions.UpdateDepthList();
			}
			return 1;
		}

		public static Transform FindChild(Transform parent, string name)
		{
			foreach (object obj in parent)
			{
				Transform transform = (Transform)obj;
				if (transform.name == name)
				{
					return transform;
				}
				Transform transform2 = Bindings.GameObjectFunctions.FindChild(transform, name);
				if (transform2 != null)
				{
					return transform2;
				}
			}
			return null;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int FindChildGameObject(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				string text = new string((sbyte*)Luau.luaL_checkstring(L, 2));
				Transform transform = Bindings.GameObjectFunctions.FindChild(gameObject.transform, text);
				GameObject gameObject2 = ((transform != null) ? transform.gameObject : null);
				if (gameObject2.IsNotNull())
				{
					IntPtr intPtr;
					if (Bindings.LuauGameObjectList.TryGetValue(gameObject2, out intPtr))
					{
						Luau.lua_class_push(L, "GameObject", intPtr);
					}
					else
					{
						Bindings.LuauGameObject* ptr2 = Luau.lua_class_push<Bindings.LuauGameObject>(L);
						ptr2->Position = gameObject2.transform.position;
						ptr2->Rotation = gameObject2.transform.rotation;
						ptr2->Scale = gameObject2.transform.localScale;
						Bindings.LuauGameObjectInitialState luauGameObjectInitialState = default(Bindings.LuauGameObjectInitialState);
						luauGameObjectInitialState.Position = gameObject2.transform.localPosition;
						luauGameObjectInitialState.Rotation = gameObject2.transform.localRotation;
						luauGameObjectInitialState.Scale = gameObject2.transform.localScale;
						luauGameObjectInitialState.Visible = true;
						luauGameObjectInitialState.Collidable = true;
						luauGameObjectInitialState.Created = false;
						MeshRenderer component = gameObject2.GetComponent<MeshRenderer>();
						Collider component2 = gameObject2.GetComponent<Collider>();
						if (component2.IsNotNull())
						{
							luauGameObjectInitialState.Collidable = component2.enabled;
						}
						if (component.IsNotNull())
						{
							luauGameObjectInitialState.Visible = component.enabled;
						}
						Bindings.LuauGameObjectList.TryAdd(gameObject2, (IntPtr)((void*)ptr2));
						Bindings.LuauGameObjectListReverse.TryAdd((IntPtr)((void*)ptr2), gameObject2);
						Bindings.LuauGameObjectStates.TryAdd(gameObject2, luauGameObjectInitialState);
						Bindings.GameObjectFunctions.UpdateDepthList();
					}
					return 1;
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int FindComponent(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				if (gameObject == null)
				{
					return 0;
				}
				string text = new string((sbyte*)Luau.luaL_checkstring(L, 2));
				if (text == "ParticleSystem")
				{
					ParticleSystem component = gameObject.GetComponent<ParticleSystem>();
					if (component == null)
					{
						return 0;
					}
					Bindings.Components.LuauParticleSystemBindings.LuauParticleSystem* ptr2 = Luau.lua_class_push<Bindings.Components.LuauParticleSystemBindings.LuauParticleSystem>(L);
					Bindings.Components.ComponentList.TryAdd((IntPtr)((void*)ptr2), component);
					return 1;
				}
				else if (text == "AudioSource")
				{
					AudioSource component2 = gameObject.GetComponent<AudioSource>();
					if (component2 == null)
					{
						return 0;
					}
					Bindings.Components.LuauAudioSourceBindings.LuauAudioSource* ptr3 = Luau.lua_class_push<Bindings.Components.LuauAudioSourceBindings.LuauAudioSource>(L);
					Bindings.Components.ComponentList.TryAdd((IntPtr)((void*)ptr3), component2);
					return 1;
				}
				else if (text == "Light")
				{
					Light component3 = gameObject.GetComponent<Light>();
					if (component3 == null)
					{
						return 0;
					}
					Bindings.Components.LuauLightBindings.LuauLight* ptr4 = Luau.lua_class_push<Bindings.Components.LuauLightBindings.LuauLight>(L);
					Bindings.Components.ComponentList.TryAdd((IntPtr)((void*)ptr4), component3);
					return 1;
				}
				else if (text == "Animator")
				{
					Animator component4 = gameObject.GetComponent<Animator>();
					if (component4 == null)
					{
						return 0;
					}
					Bindings.Components.LuauAnimatorBindings.LuauAnimator* ptr5 = Luau.lua_class_push<Bindings.Components.LuauAnimatorBindings.LuauAnimator>(L);
					Bindings.Components.ComponentList.TryAdd((IntPtr)((void*)ptr5), component4);
					return 1;
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int CloneGameObject(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				GameObject gameObject2 = Object.Instantiate<GameObject>(gameObject, gameObject.transform.parent, false);
				Bindings.LuauGameObject* ptr2 = Luau.lua_class_push<Bindings.LuauGameObject>(L);
				ptr2->Position = gameObject2.transform.position;
				ptr2->Rotation = gameObject2.transform.rotation;
				ptr2->Scale = gameObject2.transform.localScale;
				Bindings.LuauGameObjectInitialState luauGameObjectInitialState = default(Bindings.LuauGameObjectInitialState);
				luauGameObjectInitialState.Position = gameObject2.transform.localPosition;
				luauGameObjectInitialState.Rotation = gameObject2.transform.localRotation;
				luauGameObjectInitialState.Scale = gameObject2.transform.localScale;
				luauGameObjectInitialState.Visible = true;
				luauGameObjectInitialState.Collidable = true;
				luauGameObjectInitialState.Created = true;
				MeshRenderer component = gameObject2.GetComponent<MeshRenderer>();
				Collider component2 = gameObject2.GetComponent<Collider>();
				if (component2.IsNotNull())
				{
					luauGameObjectInitialState.Collidable = component2.enabled;
				}
				if (component.IsNotNull())
				{
					luauGameObjectInitialState.Visible = component.enabled;
				}
				Bindings.LuauGameObjectList.TryAdd(gameObject2, (IntPtr)((void*)ptr2));
				Bindings.LuauGameObjectListReverse.TryAdd((IntPtr)((void*)ptr2), gameObject2);
				Bindings.LuauGameObjectStates.TryAdd(gameObject2, luauGameObjectInitialState);
				Bindings.GameObjectFunctions.UpdateDepthList();
				return 1;
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int DestroyGameObject(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			Bindings.LuauGameObjectInitialState luauGameObjectInitialState;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject) && Bindings.LuauGameObjectStates.TryGetValue(gameObject, out luauGameObjectInitialState))
			{
				if (!luauGameObjectInitialState.Created)
				{
					Luau.luaL_errorL(L, "Cannot destroy a non-instantiated GameObject.", Array.Empty<string>());
					return 0;
				}
				Queue<GameObject> queue = new Queue<GameObject>();
				queue.Enqueue(gameObject);
				while (queue.Count != 0)
				{
					GameObject gameObject2 = queue.Dequeue();
					IntPtr intPtr;
					if (Bindings.LuauGameObjectList.TryGetValue(gameObject2, out intPtr))
					{
						Bindings.LuauGameObjectList.Remove(gameObject2);
						Bindings.LuauGameObjectListReverse.Remove(intPtr);
						Bindings.LuauGameObjectStates.Remove(gameObject2);
						foreach (object obj in gameObject2.transform)
						{
							Transform transform = (Transform)obj;
							queue.Enqueue(transform.gameObject);
						}
					}
				}
				Bindings.GameObjectFunctions.UpdateDepthList();
				gameObject.Destroy();
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SetCollision(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				Collider component = gameObject.GetComponent<Collider>();
				if (component.IsNotNull())
				{
					component.enabled = Luau.lua_toboolean(L, 2) == 1;
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SetVisibility(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
				if (component.IsNotNull())
				{
					component.enabled = Luau.lua_toboolean(L, 2) == 1;
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SetActive(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				gameObject.SetActive(Luau.lua_toboolean(L, 2) == 1);
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SetText(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				string text = new string(Luau.lua_tostring(L, 2));
				TextMeshPro component = gameObject.GetComponent<TextMeshPro>();
				if (component.IsNotNull())
				{
					component.text = text;
				}
				else
				{
					TextMesh component2 = gameObject.GetComponent<TextMesh>();
					if (component2.IsNotNull())
					{
						component2.text = text;
					}
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int OnTouched(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				int num;
				if (Bindings.LuauTriggerCallbacks.TryGetValue(gameObject, out num))
				{
					Luau.lua_unref(L, num);
					Bindings.LuauTriggerCallbacks.Remove(gameObject);
				}
				if (Luau.lua_type(L, 2) == 7)
				{
					int num2 = Luau.lua_ref(L, 2);
					Bindings.LuauTriggerCallbacks.TryAdd(gameObject, num2);
				}
				else
				{
					FixedString32Bytes fixedString32Bytes = "Callback must be a function";
					Luau.luaL_errorL(L, (sbyte*)((byte*)UnsafeUtility.AddressOf<FixedString32Bytes>(ref fixedString32Bytes) + 2));
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SetVelocity(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				Vector3 vector = *Luau.lua_class_get<Vector3>(L, 2);
				Rigidbody component = gameObject.GetComponent<Rigidbody>();
				if (component.IsNotNull())
				{
					component.linearVelocity = vector;
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetVelocity(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				if (gameObject.IsNull())
				{
					return 0;
				}
				Rigidbody component = gameObject.GetComponent<Rigidbody>();
				Vector3* ptr2 = Luau.lua_class_push<Vector3>(L, "Vec3");
				if (component.IsNotNull())
				{
					*ptr2 = component.linearVelocity;
				}
				else
				{
					*ptr2 = Vector3.zero;
				}
			}
			return 1;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SetColor(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 2);
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				Color color = new Color(Mathf.Clamp01(vector.x / 255f), Mathf.Clamp01(vector.y / 255f), Mathf.Clamp01(vector.z / 255f), 1f);
				TextMeshPro component = gameObject.GetComponent<TextMeshPro>();
				if (component != null)
				{
					component.color = color;
					return 0;
				}
				TextMesh component2 = gameObject.GetComponent<TextMesh>();
				if (component2 != null)
				{
					component2.color = color;
					return 0;
				}
				Renderer component3 = gameObject.GetComponent<Renderer>();
				if (component3 != null)
				{
					component3.material.color = color;
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Equals(lua_State* L)
		{
			Bindings.LuauGameObject* ptr = Luau.lua_class_get<Bindings.LuauGameObject>(L, 1, "GameObject");
			GameObject gameObject;
			if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr), out gameObject))
			{
				Bindings.LuauGameObject* ptr2 = Luau.lua_class_get<Bindings.LuauGameObject>(L, 2, "GameObject");
				GameObject gameObject2;
				if (Bindings.LuauGameObjectListReverse.TryGetValue((IntPtr)((void*)ptr2), out gameObject2) && gameObject == gameObject2)
				{
					Luau.lua_pushboolean(L, 1);
					return 1;
				}
			}
			Luau.lua_pushboolean(L, 0);
			return 1;
		}
	}

	[BurstCompile]
	public struct LuauPlayer
	{
		public int PlayerID;

		public FixedString32Bytes PlayerName;

		public int PlayerMaterial;

		[MarshalAs(UnmanagedType.U1)]
		public bool IsMasterClient;

		public Vector3 BodyPosition;

		public float ScaleMultiplier;

		public Vector3 Velocity;

		[MarshalAs(UnmanagedType.U1)]
		public bool IsPCVR;

		public Vector3 LeftHandPosition;

		public Vector3 RightHandPosition;

		[MarshalAs(UnmanagedType.U1)]
		public bool IsEntityAuthority;

		public Quaternion HeadRotation;

		public Quaternion LeftHandRotation;

		public Quaternion RightHandRotation;

		[MarshalAs(UnmanagedType.U1)]
		public bool IsInVStump;
	}

	[BurstCompile]
	public static class PlayerFunctions
	{
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetPlayerByID(lua_State* L)
		{
			int num = (int)Luau.luaL_checknumber(L, 1);
			foreach (NetPlayer netPlayer in RoomSystem.PlayersInRoom)
			{
				if (netPlayer.ActorNumber == num)
				{
					IntPtr intPtr;
					if (Bindings.LuauPlayerList.TryGetValue(netPlayer.ActorNumber, out intPtr))
					{
						Luau.lua_class_push(L, "Player", intPtr);
					}
					else
					{
						Bindings.LuauPlayer* ptr = Luau.lua_class_push<Bindings.LuauPlayer>(L);
						ptr->PlayerID = netPlayer.ActorNumber;
						ptr->ScaleMultiplier = 1f;
						ptr->PlayerMaterial = 0;
						ptr->IsMasterClient = netPlayer.IsMasterClient;
						Bindings.LuauPlayerList[netPlayer.ActorNumber] = (IntPtr)((void*)ptr);
						GorillaGameManager instance = GorillaGameManager.instance;
						VRRig vrrig = ((instance != null) ? instance.FindPlayerVRRig(netPlayer) : null);
						if (vrrig != null)
						{
							ptr->PlayerName = vrrig.playerNameVisible;
							Bindings.LuauVRRigList[netPlayer.ActorNumber] = vrrig;
							Bindings.PlayerFunctions.UpdatePlayer(L, vrrig, ptr);
							Bindings.LuauPlayerList[netPlayer.ActorNumber] = (IntPtr)((void*)ptr);
						}
					}
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static void UpdatePlayer(lua_State* L, VRRig p, Bindings.LuauPlayer* data)
		{
			if (!string.IsNullOrWhiteSpace(p.playerNameVisible))
			{
				FixedString32Bytes fixedString32Bytes = p.playerNameVisible;
				if ((in data->PlayerName) != (in fixedString32Bytes))
				{
					data->PlayerName = p.playerNameVisible;
				}
			}
			data->BodyPosition = p.transform.position;
			data->Velocity = p.LatestVelocity();
			data->LeftHandPosition = p.leftHandTransform.position;
			data->RightHandPosition = p.rightHandTransform.position;
			data->HeadRotation = p.head.rigTarget.rotation;
			data->LeftHandRotation = p.leftHandTransform.rotation;
			data->RightHandRotation = p.rightHandTransform.rotation;
			if (p.isLocal)
			{
				data->IsInVStump = CustomMapManager.IsLocalPlayerInVirtualStump();
			}
			else if (p.creator != null)
			{
				data->IsInVStump = CustomMapManager.IsRemotePlayerInVirtualStump(p.creator.UserId);
			}
			else
			{
				data->IsInVStump = false;
			}
			data->IsEntityAuthority = CustomMapsGameManager.instance.IsNotNull() && CustomMapsGameManager.instance.gameEntityManager.IsNotNull() && CustomMapsGameManager.instance.gameEntityManager.IsZoneAuthority();
		}
	}

	[BurstCompile]
	public struct LuauAIAgent
	{
		public int EntityID;

		public Vector3 EntityPosition;

		public Quaternion EntityRotation;
	}

	[BurstCompile]
	public struct LuauGrabbableEntity
	{
		public int EntityID;

		public Vector3 EntityPosition;

		public Quaternion EntityRotation;
	}

	[BurstCompile]
	public static class GrabbableEntityFunctions
	{
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int ToString(lua_State* L)
		{
			string text = "NULL";
			Bindings.LuauGrabbableEntity* ptr = Luau.lua_class_get<Bindings.LuauGrabbableEntity>(L, 1);
			if (ptr != null)
			{
				text = string.Concat(new string[]
				{
					"ID: ",
					ptr->EntityID.ToString(),
					" | Pos: ",
					ptr->EntityPosition.ToString(),
					" | Rot: ",
					ptr->EntityRotation.ToString()
				});
			}
			Luau.lua_pushstring(L, text);
			return 1;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetGrabbableEntityByEntityID(lua_State* L)
		{
			int num = (int)Luau.luaL_checknumber(L, 1);
			Debug.Log(string.Format("[LuauBindings::GetGrabbableEntityByEntityID] ID: {0}", num));
			GameEntityManager gameEntityManager = CustomMapsGameManager.instance.gameEntityManager;
			if (gameEntityManager.IsNotNull())
			{
				GameEntityId entityIdFromNetId = gameEntityManager.GetEntityIdFromNetId(num);
				GameEntity gameEntity = gameEntityManager.GetGameEntity(entityIdFromNetId);
				if (gameEntity.IsNotNull())
				{
					if (gameEntity.gameObject.IsNull())
					{
						return 0;
					}
					Debug.Log("[LuauBindings::GetGrabbableEntityByEntityID] Found agent: " + gameEntity.gameObject.name);
					IntPtr intPtr;
					if (Bindings.LuauGrabbablesList.TryGetValue(num, out intPtr))
					{
						Bindings.GrabbableEntityFunctions.UpdateEntity(gameEntity, (Bindings.LuauGrabbableEntity*)(void*)intPtr);
						Luau.lua_class_push(L, "GrabbableEntity", intPtr);
					}
					else
					{
						Bindings.LuauGrabbableEntity* ptr = Luau.lua_class_push<Bindings.LuauGrabbableEntity>(L);
						Bindings.GrabbableEntityFunctions.UpdateEntity(gameEntity, ptr);
						Bindings.LuauGrabbablesList[num] = (IntPtr)((void*)ptr);
					}
					return 1;
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetHoldingActorNumberByLuauID(lua_State* L)
		{
			short num = (short)Luau.luaL_checknumber(L, 1);
			Debug.Log(string.Format("[LuauBindings::GetHoldingActorNumberByLuauID] ID: {0}", num));
			GameEntityManager gameEntityManager = CustomMapsGameManager.instance.gameEntityManager;
			if (gameEntityManager.IsNull())
			{
				return 0;
			}
			List<GameEntity> gameEntities = gameEntityManager.GetGameEntities();
			for (int i = 0; i < gameEntities.Count; i++)
			{
				if (!gameEntities[i].IsNull() && !gameEntities[i].gameObject.IsNull())
				{
					CustomMapsGrabbablesController component = gameEntities[i].gameObject.GetComponent<CustomMapsGrabbablesController>();
					if (!component.IsNull())
					{
						Debug.Log("[LuauBindings::GetHoldingActorNumberByLuauID] checking GrabbableController on " + string.Format("{0}, id: {1}", component.gameObject.name, component.luaAgentID));
						if (component.luaAgentID == num)
						{
							Luau.lua_pushnumber(L, (double)component.GetGrabbingActor());
							return 1;
						}
					}
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetHoldingActorNumberByEntityID(lua_State* L)
		{
			int num = (int)Luau.luaL_checknumber(L, 1);
			GameEntityManager gameEntityManager = CustomMapsGameManager.instance.gameEntityManager;
			if (gameEntityManager.IsNull())
			{
				return 0;
			}
			GameEntityId entityIdFromNetId = gameEntityManager.GetEntityIdFromNetId(num);
			GameEntity gameEntity = gameEntityManager.GetGameEntity(entityIdFromNetId);
			if (gameEntity.IsNull() || gameEntity.gameObject.IsNull())
			{
				return 0;
			}
			CustomMapsGrabbablesController component = gameEntity.gameObject.GetComponent<CustomMapsGrabbablesController>();
			if (component.IsNull())
			{
				return 0;
			}
			Luau.lua_pushnumber(L, (double)component.GetGrabbingActor());
			return 1;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int FindPrePlacedGrabbableEntityByID(lua_State* L)
		{
			short num = (short)Luau.luaL_checknumber(L, 1);
			Debug.Log(string.Format("[LuauBindings::FindPrePlacedGrabbableEntityByID] ID: {0}", num));
			GameEntityManager gameEntityManager = CustomMapsGameManager.instance.gameEntityManager;
			if (gameEntityManager.IsNotNull())
			{
				List<GameEntity> gameEntities = gameEntityManager.GetGameEntities();
				for (int i = 0; i < gameEntities.Count; i++)
				{
					if (!gameEntities[i].IsNull() && !gameEntities[i].gameObject.IsNull())
					{
						CustomMapsGrabbablesController component = gameEntities[i].gameObject.GetComponent<CustomMapsGrabbablesController>();
						if (!component.IsNull())
						{
							Debug.Log("[LuauBindings::FindPrePlacedGrabbableEntityByID] checking GrabbableController on " + string.Format("{0}, id: {1}", component.gameObject.name, component.luaAgentID));
							if (component.luaAgentID == num)
							{
								IntPtr intPtr;
								if (Bindings.LuauGrabbablesList.TryGetValue(gameEntities[i].GetNetId(), out intPtr))
								{
									Bindings.GrabbableEntityFunctions.UpdateEntity(gameEntities[i], (Bindings.LuauGrabbableEntity*)(void*)intPtr);
									Luau.lua_class_push(L, "GrabbableEntity", intPtr);
								}
								else
								{
									Bindings.LuauGrabbableEntity* ptr = Luau.lua_class_push<Bindings.LuauGrabbableEntity>(L);
									Bindings.GrabbableEntityFunctions.UpdateEntity(gameEntities[i], ptr);
									Bindings.LuauGrabbablesList[gameEntities[i].GetNetId()] = (IntPtr)((void*)ptr);
								}
								return 1;
							}
						}
					}
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SpawnGrabbableEntity(lua_State* L)
		{
			Debug.Log("[LuauBindings::SpawnGrabbableEntity]");
			CustomMapsGameManager instance = CustomMapsGameManager.instance;
			GameEntityManager gameEntityManager = (instance.IsNotNull() ? instance.gameEntityManager : null);
			if (gameEntityManager.IsNull())
			{
				LuauHud.Instance.LuauLog("SpawnGrabbableEntity failed. EntityManager is null.");
				return 0;
			}
			if (!gameEntityManager.IsZoneAuthority())
			{
				LuauHud.Instance.LuauLog("SpawnGrabbableEntity failed. Local Player doesn't have Entity Authority.");
				return 0;
			}
			if (Bindings.LuauAIAgentList.Count + Bindings.LuauGrabbablesList.Count == Constants.aiAgentLimit)
			{
				LuauHud.Instance.LuauLog(string.Format("SpawnGrabbableEntity failed, EntityLimit of {0}", Constants.aiAgentLimit) + " has already been reached.");
				return 0;
			}
			int num = (int)Luau.luaL_checknumber(L, 1);
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			Quaternion quaternion = *Luau.lua_class_get<Quaternion>(L, 3, "Quat");
			GameEntityId gameEntityId = instance.SpawnGrabbableAtLocation(num, vector, quaternion);
			Debug.Log("[LuauBindings::SpawnGrabbableEntity] spawnedGrabbable");
			if (!gameEntityId.IsValid())
			{
				LuauHud.Instance.LuauLog("SpawnGrabbableEntity failed to create entity.");
				return 0;
			}
			Debug.Log("[LuauBindings::SpawnGrabbableEntity] spawnedGrabbable ID valid");
			GameEntity gameEntity = gameEntityManager.GetGameEntity(gameEntityId);
			IntPtr intPtr;
			if (Bindings.LuauGrabbablesList.TryGetValue(gameEntity.GetNetId(), out intPtr))
			{
				Debug.Log("[LuauBindings::SpawnGrabbableEntity] fround grabbable");
				Bindings.GrabbableEntityFunctions.UpdateEntity(gameEntity, (Bindings.LuauGrabbableEntity*)(void*)intPtr);
				Luau.lua_class_push(L, "GrabbableEntity", intPtr);
				return 1;
			}
			Debug.Log("[LuauBindings::SpawnGrabbableEntity] grabbable not found");
			Luau.lua_getglobal(L, "GrabbableEntities");
			Bindings.LuauGrabbableEntity* ptr = Luau.lua_class_push<Bindings.LuauGrabbableEntity>(L);
			Bindings.GrabbableEntityFunctions.UpdateEntity(gameEntity, ptr);
			Bindings.LuauGrabbablesList[gameEntity.GetNetId()] = (IntPtr)((void*)ptr);
			Debug.Log("[LuauBindings::SpawnGrabbableEntity] created new grabbable");
			Luau.lua_rawseti(L, -2, Bindings.LuauGrabbablesList.Count);
			Luau.lua_pop(L, 1);
			Debug.Log("[LuauBindings::SpawnGrabbableEntity] pushing new grabbable");
			Luau.lua_class_push(L, "GrabbableEntity", (IntPtr)((void*)ptr));
			return 1;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static void UpdateEntity(GameEntity entity, Bindings.LuauGrabbableEntity* luaAgent)
		{
			luaAgent->EntityID = entity.GetNetId();
			luaAgent->EntityPosition = entity.transform.position;
			luaAgent->EntityRotation = entity.transform.rotation;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int DestroyEntity(lua_State* L)
		{
			Bindings.LuauGrabbableEntity* ptr = Luau.lua_class_get<Bindings.LuauGrabbableEntity>(L, 1);
			if (ptr != null)
			{
				GameEntityManager entityManager = CustomMapsGameManager.GetEntityManager();
				if (entityManager.IsNotNull())
				{
					GameEntityId entityIdFromNetId = entityManager.GetEntityIdFromNetId(ptr->EntityID);
					entityManager.RequestDestroyItem(entityIdFromNetId);
				}
			}
			return 0;
		}
	}

	[BurstCompile]
	public static class AIAgentFunctions
	{
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int ToString(lua_State* L)
		{
			string text = "NULL";
			Bindings.LuauAIAgent* ptr = Luau.lua_class_get<Bindings.LuauAIAgent>(L, 1);
			if (ptr != null)
			{
				text = string.Concat(new string[]
				{
					"ID: ",
					ptr->EntityID.ToString(),
					" | Pos: ",
					ptr->EntityPosition.ToString(),
					" | Rot: ",
					ptr->EntityRotation.ToString()
				});
			}
			Luau.lua_pushstring(L, text);
			return 1;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetAIAgentByEntityID(lua_State* L)
		{
			int num = (int)Luau.luaL_checknumber(L, 1);
			Debug.Log(string.Format("[LuauBindings::GetAIAgentByEntityID] ID: {0}", num));
			GameEntityManager gameEntityManager = CustomMapsGameManager.instance.gameEntityManager;
			if (gameEntityManager.IsNotNull())
			{
				GameEntityId entityIdFromNetId = gameEntityManager.GetEntityIdFromNetId(num);
				GameEntity gameEntity = gameEntityManager.GetGameEntity(entityIdFromNetId);
				if (gameEntity.IsNotNull())
				{
					if (gameEntity.gameObject.IsNull())
					{
						return 0;
					}
					if (gameEntity.gameObject.GetComponent<GameAgent>().IsNotNull())
					{
						Debug.Log("[LuauBindings::GetAIAgentByEntityID] Found agent: " + gameEntity.gameObject.name);
						IntPtr intPtr;
						if (Bindings.LuauAIAgentList.TryGetValue(num, out intPtr))
						{
							Bindings.AIAgentFunctions.UpdateEntity(gameEntity, (Bindings.LuauAIAgent*)(void*)intPtr);
							Luau.lua_class_push(L, "AIAgent", intPtr);
						}
						else
						{
							Bindings.LuauAIAgent* ptr = Luau.lua_class_push<Bindings.LuauAIAgent>(L);
							Bindings.AIAgentFunctions.UpdateEntity(gameEntity, ptr);
							Bindings.LuauAIAgentList[num] = (IntPtr)((void*)ptr);
						}
					}
					return 1;
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int FindPrePlacedAIAgentByID(lua_State* L)
		{
			short num = (short)Luau.luaL_checknumber(L, 1);
			GameAgentManager gameAgentManager = CustomMapsGameManager.instance.gameAgentManager;
			if (gameAgentManager.IsNotNull())
			{
				List<GameAgent> agents = gameAgentManager.GetAgents();
				for (int i = 0; i < agents.Count; i++)
				{
					if (!agents[i].gameObject.IsNull())
					{
						CustomMapsAIBehaviourController component = agents[i].gameObject.GetComponent<CustomMapsAIBehaviourController>();
						if (!component.IsNull() && component.luaAgentID == num)
						{
							IntPtr intPtr;
							if (Bindings.LuauAIAgentList.TryGetValue(agents[i].entity.GetNetId(), out intPtr))
							{
								Bindings.AIAgentFunctions.UpdateEntity(agents[i].entity, (Bindings.LuauAIAgent*)(void*)intPtr);
								Luau.lua_class_push(L, "AIAgent", intPtr);
							}
							else
							{
								Bindings.LuauAIAgent* ptr = Luau.lua_class_push<Bindings.LuauAIAgent>(L);
								Bindings.AIAgentFunctions.UpdateEntity(agents[i].entity, ptr);
								Bindings.LuauAIAgentList[agents[i].entity.GetNetId()] = (IntPtr)((void*)ptr);
							}
							return 1;
						}
					}
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SpawnAIAgent(lua_State* L)
		{
			CustomMapsGameManager instance = CustomMapsGameManager.instance;
			GameEntityManager gameEntityManager = (instance.IsNotNull() ? instance.gameEntityManager : null);
			if (gameEntityManager.IsNull())
			{
				LuauHud.Instance.LuauLog("SpawnAIAgent failed. EntityManager is null.");
				return 0;
			}
			if (!gameEntityManager.IsZoneAuthority())
			{
				LuauHud.Instance.LuauLog("SpawnAIAgent failed. Local Player doesn't have Entity Authority.");
				return 0;
			}
			if (Bindings.LuauAIAgentList.Count + Bindings.LuauGrabbablesList.Count == Constants.aiAgentLimit)
			{
				LuauHud.Instance.LuauLog(string.Format("SpawnAIAgent failed, AIAgentLimit of {0}", Constants.aiAgentLimit) + " has already been reached.");
				return 0;
			}
			int num = (int)Luau.luaL_checknumber(L, 1);
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			Quaternion quaternion = *Luau.lua_class_get<Quaternion>(L, 3, "Quat");
			GameEntityId gameEntityId = instance.SpawnEnemyAtLocation(num, vector, quaternion);
			if (gameEntityId.IsValid())
			{
				GameEntity gameEntity = gameEntityManager.GetGameEntity(gameEntityId);
				if ((gameEntity.IsNotNull() ? gameEntity.gameObject.GetComponent<GameAgent>() : null).IsNotNull())
				{
					IntPtr intPtr;
					if (Bindings.LuauAIAgentList.TryGetValue(gameEntity.GetNetId(), out intPtr))
					{
						Bindings.AIAgentFunctions.UpdateEntity(gameEntity, (Bindings.LuauAIAgent*)(void*)intPtr);
						Luau.lua_class_push(L, "AIAgent", intPtr);
						return 1;
					}
					Luau.lua_getglobal(L, "AIAgents");
					Bindings.LuauAIAgent* ptr = Luau.lua_class_push<Bindings.LuauAIAgent>(L);
					Bindings.AIAgentFunctions.UpdateEntity(gameEntity, ptr);
					Bindings.LuauAIAgentList[gameEntity.GetNetId()] = (IntPtr)((void*)ptr);
					Luau.lua_rawseti(L, -2, Bindings.LuauAIAgentList.Count);
					Luau.lua_pop(L, 1);
					Luau.lua_class_push(L, "AIAgent", (IntPtr)((void*)ptr));
					return 1;
				}
			}
			LuauHud.Instance.LuauLog("SpawnAIAgent failed to create entity.");
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SetDestination(lua_State* L)
		{
			Bindings.LuauAIAgent* ptr = Luau.lua_class_get<Bindings.LuauAIAgent>(L, 1);
			Vector3* ptr2 = Luau.lua_class_get<Vector3>(L, 2);
			GameEntityManager gameEntityManager = CustomMapsGameManager.instance.gameEntityManager;
			if (gameEntityManager.IsNotNull())
			{
				CustomMapsAIBehaviourController component = gameEntityManager.GetGameEntity(gameEntityManager.GetEntityIdFromNetId(ptr->EntityID)).gameObject.GetComponent<CustomMapsAIBehaviourController>();
				if (component.IsNotNull())
				{
					component.RequestDestination(*ptr2);
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int PlayAgentAnimation(lua_State* L)
		{
			Bindings.LuauAIAgent* ptr = Luau.lua_class_get<Bindings.LuauAIAgent>(L, 1);
			string text = Marshal.PtrToStringAnsi((IntPtr)((void*)Luau.luaL_checkstring(L, 2)));
			if (ptr != null)
			{
				GameEntityManager entityManager = CustomMapsGameManager.GetEntityManager();
				if (entityManager.IsNotNull())
				{
					CustomMapsAIBehaviourController behaviorControllerForEntity = CustomMapsGameManager.GetBehaviorControllerForEntity(entityManager.GetEntityIdFromNetId(ptr->EntityID));
					if (behaviorControllerForEntity.IsNotNull())
					{
						behaviorControllerForEntity.PlayAnimation(text, 0f);
					}
				}
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SetTarget(lua_State* L)
		{
			Bindings.LuauAIAgent* ptr = Luau.lua_class_get<Bindings.LuauAIAgent>(L, 1);
			if (ptr == null)
			{
				return 0;
			}
			GameEntityManager entityManager = CustomMapsGameManager.GetEntityManager();
			if (entityManager.IsNull() || !entityManager.IsAuthority())
			{
				return 0;
			}
			int num = (int)Luau.luaL_checknumber(L, 2);
			RigContainer rigContainer;
			if (!VRRigCache.Instance.TryGetVrrig(num, out rigContainer))
			{
				num = -1;
			}
			CustomMapsAIBehaviourController behaviorControllerForEntity = CustomMapsGameManager.GetBehaviorControllerForEntity(entityManager.GetEntityIdFromNetId(ptr->EntityID));
			if (behaviorControllerForEntity.IsNull())
			{
				return 0;
			}
			if (num == -1)
			{
				behaviorControllerForEntity.ClearTarget();
			}
			else
			{
				GRPlayer component = rigContainer.Rig.GetComponent<GRPlayer>();
				behaviorControllerForEntity.SetTarget(component);
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetTarget(lua_State* L)
		{
			Bindings.LuauAIAgent* ptr = Luau.lua_class_get<Bindings.LuauAIAgent>(L, 1);
			if (ptr != null)
			{
				GameEntityManager entityManager = CustomMapsGameManager.GetEntityManager();
				if (entityManager.IsNotNull() && entityManager.IsAuthority())
				{
					CustomMapsAIBehaviourController behaviorControllerForEntity = CustomMapsGameManager.GetBehaviorControllerForEntity(entityManager.GetEntityIdFromNetId(ptr->EntityID));
					if (behaviorControllerForEntity.IsNotNull() && behaviorControllerForEntity.TargetPlayer.IsNotNull() && behaviorControllerForEntity.TargetPlayer.MyRig.IsNotNull() && behaviorControllerForEntity.TargetPlayer.MyRig.Creator != null && !behaviorControllerForEntity.TargetPlayer.MyRig.Creator.IsNull)
					{
						Luau.lua_pushnumber(L, (double)behaviorControllerForEntity.TargetPlayer.MyRig.Creator.ActorNumber);
						return 1;
					}
				}
			}
			Luau.lua_pushnumber(L, -1.0);
			return 1;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static void UpdateEntity(GameEntity entity, Bindings.LuauAIAgent* luaAgent)
		{
			luaAgent->EntityID = entity.GetNetId();
			luaAgent->EntityPosition = entity.transform.position;
			luaAgent->EntityRotation = entity.transform.rotation;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int DestroyEntity(lua_State* L)
		{
			Bindings.LuauAIAgent* ptr = Luau.lua_class_get<Bindings.LuauAIAgent>(L, 1);
			if (ptr != null)
			{
				GameEntityManager entityManager = CustomMapsGameManager.GetEntityManager();
				if (entityManager.IsNotNull())
				{
					GameEntityId entityIdFromNetId = entityManager.GetEntityIdFromNetId(ptr->EntityID);
					entityManager.RequestDestroyItem(entityIdFromNetId);
				}
			}
			return 0;
		}
	}

	[BurstCompile]
	public static class Vec3Functions
	{
		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int New(lua_State* L)
		{
			return Bindings.Vec3Functions.New_00004DB8$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Add(lua_State* L)
		{
			return Bindings.Vec3Functions.Add_00004DB9$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Sub(lua_State* L)
		{
			return Bindings.Vec3Functions.Sub_00004DBA$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Mul(lua_State* L)
		{
			return Bindings.Vec3Functions.Mul_00004DBB$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Div(lua_State* L)
		{
			return Bindings.Vec3Functions.Div_00004DBC$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Unm(lua_State* L)
		{
			return Bindings.Vec3Functions.Unm_00004DBD$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Eq(lua_State* L)
		{
			return Bindings.Vec3Functions.Eq_00004DBE$BurstDirectCall.Invoke(L);
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int ToString(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Luau.lua_pushstring(L, vector.ToString());
			return 1;
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Dot(lua_State* L)
		{
			return Bindings.Vec3Functions.Dot_00004DC0$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Cross(lua_State* L)
		{
			return Bindings.Vec3Functions.Cross_00004DC1$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Project(lua_State* L)
		{
			return Bindings.Vec3Functions.Project_00004DC2$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Length(lua_State* L)
		{
			return Bindings.Vec3Functions.Length_00004DC3$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Normalize(lua_State* L)
		{
			return Bindings.Vec3Functions.Normalize_00004DC4$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SafeNormal(lua_State* L)
		{
			return Bindings.Vec3Functions.SafeNormal_00004DC5$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Distance(lua_State* L)
		{
			return Bindings.Vec3Functions.Distance_00004DC6$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Lerp(lua_State* L)
		{
			return Bindings.Vec3Functions.Lerp_00004DC7$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Rotate(lua_State* L)
		{
			return Bindings.Vec3Functions.Rotate_00004DC8$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int ZeroVector(lua_State* L)
		{
			return Bindings.Vec3Functions.ZeroVector_00004DC9$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int OneVector(lua_State* L)
		{
			return Bindings.Vec3Functions.OneVector_00004DCA$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int NearlyEqual(lua_State* L)
		{
			return Bindings.Vec3Functions.NearlyEqual_00004DCB$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int New$BurstManaged(lua_State* L)
		{
			Vector3* ptr = Luau.lua_class_push<Vector3>(L, "Vec3");
			ptr->x = (float)Luau.luaL_optnumber(L, 1, 0.0);
			ptr->y = (float)Luau.luaL_optnumber(L, 2, 0.0);
			ptr->z = (float)Luau.luaL_optnumber(L, 3, 0.0);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Add$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = vector + vector2;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Sub$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = vector - vector2;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Mul$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			float num = (float)Luau.luaL_checknumber(L, 2);
			*Luau.lua_class_push<Vector3>(L, "Vec3") = vector * num;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Div$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			float num = (float)Luau.luaL_checknumber(L, 2);
			*Luau.lua_class_push<Vector3>(L, "Vec3") = vector / num;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Unm$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = -vector;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Eq$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			int num = ((vector == vector2) ? 1 : 0);
			Luau.lua_pushnumber(L, (double)num);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Dot$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			double num = (double)Vector3.Dot(vector, vector2);
			Luau.lua_pushnumber(L, num);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Cross$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = Vector3.Cross(vector, vector2);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Project$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = Vector3.Project(vector, vector2);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Length$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Luau.lua_pushnumber(L, (double)Vector3.Magnitude(vector));
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Normalize$BurstManaged(lua_State* L)
		{
			Luau.lua_class_get<Vector3>(L, 1, "Vec3")->Normalize();
			return 0;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int SafeNormal$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = vector.normalized;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Distance$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			Luau.lua_pushnumber(L, (double)Vector3.Distance(vector, vector2));
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Lerp$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			double num = Luau.luaL_checknumber(L, 3);
			*Luau.lua_class_push<Vector3>(L, "Vec3") = Vector3.Lerp(vector, vector2, (float)num);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Rotate$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Quaternion quaternion = *Luau.lua_class_get<Quaternion>(L, 2, "Quat");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = quaternion * vector;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int ZeroVector$BurstManaged(lua_State* L)
		{
			Vector3* ptr = Luau.lua_class_push<Vector3>(L, "Vec3");
			ptr->x = 0f;
			ptr->y = 0f;
			ptr->z = 0f;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int OneVector$BurstManaged(lua_State* L)
		{
			Vector3* ptr = Luau.lua_class_push<Vector3>(L, "Vec3");
			ptr->x = 1f;
			ptr->y = 1f;
			ptr->z = 1f;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int NearlyEqual$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			float num = (float)Luau.luaL_optnumber(L, 3, 0.0001);
			bool flag = Math.Abs(vector.x - vector2.x) <= num;
			if (flag && Math.Abs(vector.y - vector2.y) > num)
			{
				flag = false;
			}
			if (flag && Math.Abs(vector.z - vector2.z) > num)
			{
				flag = false;
			}
			Luau.lua_pushboolean(L, flag ? 1 : 0);
			return 1;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int New_00004DB8$PostfixBurstDelegate(lua_State* L);

		internal static class New_00004DB8$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.New_00004DB8$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.New_00004DB8$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.New_00004DB8$PostfixBurstDelegate>(new Bindings.Vec3Functions.New_00004DB8$PostfixBurstDelegate(Bindings.Vec3Functions.New)).Value;
				}
				A_0 = Bindings.Vec3Functions.New_00004DB8$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.New_00004DB8$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.New_00004DB8$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.New$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Add_00004DB9$PostfixBurstDelegate(lua_State* L);

		internal static class Add_00004DB9$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Add_00004DB9$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Add_00004DB9$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Add_00004DB9$PostfixBurstDelegate>(new Bindings.Vec3Functions.Add_00004DB9$PostfixBurstDelegate(Bindings.Vec3Functions.Add)).Value;
				}
				A_0 = Bindings.Vec3Functions.Add_00004DB9$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Add_00004DB9$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Add_00004DB9$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Add$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Sub_00004DBA$PostfixBurstDelegate(lua_State* L);

		internal static class Sub_00004DBA$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Sub_00004DBA$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Sub_00004DBA$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Sub_00004DBA$PostfixBurstDelegate>(new Bindings.Vec3Functions.Sub_00004DBA$PostfixBurstDelegate(Bindings.Vec3Functions.Sub)).Value;
				}
				A_0 = Bindings.Vec3Functions.Sub_00004DBA$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Sub_00004DBA$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Sub_00004DBA$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Sub$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Mul_00004DBB$PostfixBurstDelegate(lua_State* L);

		internal static class Mul_00004DBB$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Mul_00004DBB$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Mul_00004DBB$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Mul_00004DBB$PostfixBurstDelegate>(new Bindings.Vec3Functions.Mul_00004DBB$PostfixBurstDelegate(Bindings.Vec3Functions.Mul)).Value;
				}
				A_0 = Bindings.Vec3Functions.Mul_00004DBB$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Mul_00004DBB$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Mul_00004DBB$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Mul$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Div_00004DBC$PostfixBurstDelegate(lua_State* L);

		internal static class Div_00004DBC$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Div_00004DBC$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Div_00004DBC$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Div_00004DBC$PostfixBurstDelegate>(new Bindings.Vec3Functions.Div_00004DBC$PostfixBurstDelegate(Bindings.Vec3Functions.Div)).Value;
				}
				A_0 = Bindings.Vec3Functions.Div_00004DBC$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Div_00004DBC$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Div_00004DBC$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Div$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Unm_00004DBD$PostfixBurstDelegate(lua_State* L);

		internal static class Unm_00004DBD$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Unm_00004DBD$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Unm_00004DBD$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Unm_00004DBD$PostfixBurstDelegate>(new Bindings.Vec3Functions.Unm_00004DBD$PostfixBurstDelegate(Bindings.Vec3Functions.Unm)).Value;
				}
				A_0 = Bindings.Vec3Functions.Unm_00004DBD$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Unm_00004DBD$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Unm_00004DBD$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Unm$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Eq_00004DBE$PostfixBurstDelegate(lua_State* L);

		internal static class Eq_00004DBE$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Eq_00004DBE$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Eq_00004DBE$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Eq_00004DBE$PostfixBurstDelegate>(new Bindings.Vec3Functions.Eq_00004DBE$PostfixBurstDelegate(Bindings.Vec3Functions.Eq)).Value;
				}
				A_0 = Bindings.Vec3Functions.Eq_00004DBE$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Eq_00004DBE$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Eq_00004DBE$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Eq$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Dot_00004DC0$PostfixBurstDelegate(lua_State* L);

		internal static class Dot_00004DC0$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Dot_00004DC0$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Dot_00004DC0$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Dot_00004DC0$PostfixBurstDelegate>(new Bindings.Vec3Functions.Dot_00004DC0$PostfixBurstDelegate(Bindings.Vec3Functions.Dot)).Value;
				}
				A_0 = Bindings.Vec3Functions.Dot_00004DC0$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Dot_00004DC0$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Dot_00004DC0$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Dot$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Cross_00004DC1$PostfixBurstDelegate(lua_State* L);

		internal static class Cross_00004DC1$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Cross_00004DC1$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Cross_00004DC1$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Cross_00004DC1$PostfixBurstDelegate>(new Bindings.Vec3Functions.Cross_00004DC1$PostfixBurstDelegate(Bindings.Vec3Functions.Cross)).Value;
				}
				A_0 = Bindings.Vec3Functions.Cross_00004DC1$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Cross_00004DC1$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Cross_00004DC1$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Cross$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Project_00004DC2$PostfixBurstDelegate(lua_State* L);

		internal static class Project_00004DC2$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Project_00004DC2$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Project_00004DC2$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Project_00004DC2$PostfixBurstDelegate>(new Bindings.Vec3Functions.Project_00004DC2$PostfixBurstDelegate(Bindings.Vec3Functions.Project)).Value;
				}
				A_0 = Bindings.Vec3Functions.Project_00004DC2$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Project_00004DC2$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Project_00004DC2$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Project$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Length_00004DC3$PostfixBurstDelegate(lua_State* L);

		internal static class Length_00004DC3$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Length_00004DC3$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Length_00004DC3$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Length_00004DC3$PostfixBurstDelegate>(new Bindings.Vec3Functions.Length_00004DC3$PostfixBurstDelegate(Bindings.Vec3Functions.Length)).Value;
				}
				A_0 = Bindings.Vec3Functions.Length_00004DC3$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Length_00004DC3$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Length_00004DC3$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Length$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Normalize_00004DC4$PostfixBurstDelegate(lua_State* L);

		internal static class Normalize_00004DC4$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Normalize_00004DC4$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Normalize_00004DC4$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Normalize_00004DC4$PostfixBurstDelegate>(new Bindings.Vec3Functions.Normalize_00004DC4$PostfixBurstDelegate(Bindings.Vec3Functions.Normalize)).Value;
				}
				A_0 = Bindings.Vec3Functions.Normalize_00004DC4$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Normalize_00004DC4$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Normalize_00004DC4$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Normalize$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int SafeNormal_00004DC5$PostfixBurstDelegate(lua_State* L);

		internal static class SafeNormal_00004DC5$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.SafeNormal_00004DC5$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.SafeNormal_00004DC5$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.SafeNormal_00004DC5$PostfixBurstDelegate>(new Bindings.Vec3Functions.SafeNormal_00004DC5$PostfixBurstDelegate(Bindings.Vec3Functions.SafeNormal)).Value;
				}
				A_0 = Bindings.Vec3Functions.SafeNormal_00004DC5$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.SafeNormal_00004DC5$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.SafeNormal_00004DC5$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.SafeNormal$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Distance_00004DC6$PostfixBurstDelegate(lua_State* L);

		internal static class Distance_00004DC6$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Distance_00004DC6$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Distance_00004DC6$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Distance_00004DC6$PostfixBurstDelegate>(new Bindings.Vec3Functions.Distance_00004DC6$PostfixBurstDelegate(Bindings.Vec3Functions.Distance)).Value;
				}
				A_0 = Bindings.Vec3Functions.Distance_00004DC6$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Distance_00004DC6$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Distance_00004DC6$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Distance$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Lerp_00004DC7$PostfixBurstDelegate(lua_State* L);

		internal static class Lerp_00004DC7$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Lerp_00004DC7$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Lerp_00004DC7$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Lerp_00004DC7$PostfixBurstDelegate>(new Bindings.Vec3Functions.Lerp_00004DC7$PostfixBurstDelegate(Bindings.Vec3Functions.Lerp)).Value;
				}
				A_0 = Bindings.Vec3Functions.Lerp_00004DC7$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Lerp_00004DC7$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Lerp_00004DC7$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Lerp$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Rotate_00004DC8$PostfixBurstDelegate(lua_State* L);

		internal static class Rotate_00004DC8$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.Rotate_00004DC8$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.Rotate_00004DC8$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.Rotate_00004DC8$PostfixBurstDelegate>(new Bindings.Vec3Functions.Rotate_00004DC8$PostfixBurstDelegate(Bindings.Vec3Functions.Rotate)).Value;
				}
				A_0 = Bindings.Vec3Functions.Rotate_00004DC8$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.Rotate_00004DC8$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.Rotate_00004DC8$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.Rotate$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int ZeroVector_00004DC9$PostfixBurstDelegate(lua_State* L);

		internal static class ZeroVector_00004DC9$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.ZeroVector_00004DC9$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.ZeroVector_00004DC9$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.ZeroVector_00004DC9$PostfixBurstDelegate>(new Bindings.Vec3Functions.ZeroVector_00004DC9$PostfixBurstDelegate(Bindings.Vec3Functions.ZeroVector)).Value;
				}
				A_0 = Bindings.Vec3Functions.ZeroVector_00004DC9$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.ZeroVector_00004DC9$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.ZeroVector_00004DC9$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.ZeroVector$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int OneVector_00004DCA$PostfixBurstDelegate(lua_State* L);

		internal static class OneVector_00004DCA$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.OneVector_00004DCA$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.OneVector_00004DCA$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.OneVector_00004DCA$PostfixBurstDelegate>(new Bindings.Vec3Functions.OneVector_00004DCA$PostfixBurstDelegate(Bindings.Vec3Functions.OneVector)).Value;
				}
				A_0 = Bindings.Vec3Functions.OneVector_00004DCA$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.OneVector_00004DCA$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.OneVector_00004DCA$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.OneVector$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int NearlyEqual_00004DCB$PostfixBurstDelegate(lua_State* L);

		internal static class NearlyEqual_00004DCB$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.Vec3Functions.NearlyEqual_00004DCB$BurstDirectCall.Pointer == 0)
				{
					Bindings.Vec3Functions.NearlyEqual_00004DCB$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.Vec3Functions.NearlyEqual_00004DCB$PostfixBurstDelegate>(new Bindings.Vec3Functions.NearlyEqual_00004DCB$PostfixBurstDelegate(Bindings.Vec3Functions.NearlyEqual)).Value;
				}
				A_0 = Bindings.Vec3Functions.NearlyEqual_00004DCB$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.Vec3Functions.NearlyEqual_00004DCB$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.Vec3Functions.NearlyEqual_00004DCB$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.Vec3Functions.NearlyEqual$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}
	}

	[BurstCompile]
	public static class QuatFunctions
	{
		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int New(lua_State* L)
		{
			return Bindings.QuatFunctions.New_00004DCC$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Mul(lua_State* L)
		{
			return Bindings.QuatFunctions.Mul_00004DCD$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Eq(lua_State* L)
		{
			return Bindings.QuatFunctions.Eq_00004DCE$BurstDirectCall.Invoke(L);
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int ToString(lua_State* L)
		{
			Quaternion quaternion = *Luau.lua_class_get<Quaternion>(L, 1, "Quat");
			Luau.lua_pushstring(L, quaternion.ToString());
			return 1;
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int FromEuler(lua_State* L)
		{
			return Bindings.QuatFunctions.FromEuler_00004DD0$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int FromDirection(lua_State* L)
		{
			return Bindings.QuatFunctions.FromDirection_00004DD1$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetUpVector(lua_State* L)
		{
			return Bindings.QuatFunctions.GetUpVector_00004DD2$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int Euler(lua_State* L)
		{
			return Bindings.QuatFunctions.Euler_00004DD3$BurstDirectCall.Invoke(L);
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int New$BurstManaged(lua_State* L)
		{
			Quaternion* ptr = Luau.lua_class_push<Quaternion>(L, "Quat");
			ptr->x = (float)Luau.luaL_optnumber(L, 1, 0.0);
			ptr->y = (float)Luau.luaL_optnumber(L, 2, 0.0);
			ptr->z = (float)Luau.luaL_optnumber(L, 3, 0.0);
			ptr->w = (float)Luau.luaL_optnumber(L, 4, 0.0);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Mul$BurstManaged(lua_State* L)
		{
			Quaternion quaternion = *Luau.lua_class_get<Quaternion>(L, 1, "Quat");
			Quaternion quaternion2 = *Luau.lua_class_get<Quaternion>(L, 2, "Quat");
			*Luau.lua_class_push<Quaternion>(L, "Quat") = quaternion * quaternion2;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Eq$BurstManaged(lua_State* L)
		{
			Quaternion quaternion = *Luau.lua_class_get<Quaternion>(L, 1, "Quat");
			Quaternion quaternion2 = *Luau.lua_class_get<Quaternion>(L, 2, "Quat");
			int num = ((quaternion == quaternion2) ? 1 : 0);
			Luau.lua_pushnumber(L, (double)num);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int FromEuler$BurstManaged(lua_State* L)
		{
			float num = (float)Luau.luaL_optnumber(L, 1, 0.0);
			float num2 = (float)Luau.luaL_optnumber(L, 2, 0.0);
			float num3 = (float)Luau.luaL_optnumber(L, 3, 0.0);
			Luau.lua_class_push<Quaternion>(L, "Quat")->eulerAngles = new Vector3(num, num2, num3);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int FromDirection$BurstManaged(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Luau.lua_class_push<Quaternion>(L, "Quat")->SetLookRotation(vector);
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int GetUpVector$BurstManaged(lua_State* L)
		{
			Quaternion quaternion = *Luau.lua_class_get<Quaternion>(L, 1, "Quat");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = quaternion * Vector3.up;
			return 1;
		}

		[BurstCompile]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal unsafe static int Euler$BurstManaged(lua_State* L)
		{
			Quaternion quaternion = *Luau.lua_class_get<Quaternion>(L, 1, "Quat");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = quaternion.eulerAngles;
			return 1;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int New_00004DCC$PostfixBurstDelegate(lua_State* L);

		internal static class New_00004DCC$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.QuatFunctions.New_00004DCC$BurstDirectCall.Pointer == 0)
				{
					Bindings.QuatFunctions.New_00004DCC$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.QuatFunctions.New_00004DCC$PostfixBurstDelegate>(new Bindings.QuatFunctions.New_00004DCC$PostfixBurstDelegate(Bindings.QuatFunctions.New)).Value;
				}
				A_0 = Bindings.QuatFunctions.New_00004DCC$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.QuatFunctions.New_00004DCC$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.QuatFunctions.New_00004DCC$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.QuatFunctions.New$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Mul_00004DCD$PostfixBurstDelegate(lua_State* L);

		internal static class Mul_00004DCD$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.QuatFunctions.Mul_00004DCD$BurstDirectCall.Pointer == 0)
				{
					Bindings.QuatFunctions.Mul_00004DCD$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.QuatFunctions.Mul_00004DCD$PostfixBurstDelegate>(new Bindings.QuatFunctions.Mul_00004DCD$PostfixBurstDelegate(Bindings.QuatFunctions.Mul)).Value;
				}
				A_0 = Bindings.QuatFunctions.Mul_00004DCD$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.QuatFunctions.Mul_00004DCD$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.QuatFunctions.Mul_00004DCD$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.QuatFunctions.Mul$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Eq_00004DCE$PostfixBurstDelegate(lua_State* L);

		internal static class Eq_00004DCE$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.QuatFunctions.Eq_00004DCE$BurstDirectCall.Pointer == 0)
				{
					Bindings.QuatFunctions.Eq_00004DCE$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.QuatFunctions.Eq_00004DCE$PostfixBurstDelegate>(new Bindings.QuatFunctions.Eq_00004DCE$PostfixBurstDelegate(Bindings.QuatFunctions.Eq)).Value;
				}
				A_0 = Bindings.QuatFunctions.Eq_00004DCE$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.QuatFunctions.Eq_00004DCE$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.QuatFunctions.Eq_00004DCE$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.QuatFunctions.Eq$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int FromEuler_00004DD0$PostfixBurstDelegate(lua_State* L);

		internal static class FromEuler_00004DD0$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.QuatFunctions.FromEuler_00004DD0$BurstDirectCall.Pointer == 0)
				{
					Bindings.QuatFunctions.FromEuler_00004DD0$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.QuatFunctions.FromEuler_00004DD0$PostfixBurstDelegate>(new Bindings.QuatFunctions.FromEuler_00004DD0$PostfixBurstDelegate(Bindings.QuatFunctions.FromEuler)).Value;
				}
				A_0 = Bindings.QuatFunctions.FromEuler_00004DD0$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.QuatFunctions.FromEuler_00004DD0$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.QuatFunctions.FromEuler_00004DD0$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.QuatFunctions.FromEuler$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int FromDirection_00004DD1$PostfixBurstDelegate(lua_State* L);

		internal static class FromDirection_00004DD1$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.QuatFunctions.FromDirection_00004DD1$BurstDirectCall.Pointer == 0)
				{
					Bindings.QuatFunctions.FromDirection_00004DD1$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.QuatFunctions.FromDirection_00004DD1$PostfixBurstDelegate>(new Bindings.QuatFunctions.FromDirection_00004DD1$PostfixBurstDelegate(Bindings.QuatFunctions.FromDirection)).Value;
				}
				A_0 = Bindings.QuatFunctions.FromDirection_00004DD1$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.QuatFunctions.FromDirection_00004DD1$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.QuatFunctions.FromDirection_00004DD1$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.QuatFunctions.FromDirection$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int GetUpVector_00004DD2$PostfixBurstDelegate(lua_State* L);

		internal static class GetUpVector_00004DD2$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.QuatFunctions.GetUpVector_00004DD2$BurstDirectCall.Pointer == 0)
				{
					Bindings.QuatFunctions.GetUpVector_00004DD2$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.QuatFunctions.GetUpVector_00004DD2$PostfixBurstDelegate>(new Bindings.QuatFunctions.GetUpVector_00004DD2$PostfixBurstDelegate(Bindings.QuatFunctions.GetUpVector)).Value;
				}
				A_0 = Bindings.QuatFunctions.GetUpVector_00004DD2$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.QuatFunctions.GetUpVector_00004DD2$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.QuatFunctions.GetUpVector_00004DD2$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.QuatFunctions.GetUpVector$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}

		[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
		internal unsafe delegate int Euler_00004DD3$PostfixBurstDelegate(lua_State* L);

		internal static class Euler_00004DD3$BurstDirectCall
		{
			[BurstDiscard]
			private static void GetFunctionPointerDiscard(ref IntPtr A_0)
			{
				if (Bindings.QuatFunctions.Euler_00004DD3$BurstDirectCall.Pointer == 0)
				{
					Bindings.QuatFunctions.Euler_00004DD3$BurstDirectCall.Pointer = BurstCompiler.CompileFunctionPointer<Bindings.QuatFunctions.Euler_00004DD3$PostfixBurstDelegate>(new Bindings.QuatFunctions.Euler_00004DD3$PostfixBurstDelegate(Bindings.QuatFunctions.Euler)).Value;
				}
				A_0 = Bindings.QuatFunctions.Euler_00004DD3$BurstDirectCall.Pointer;
			}

			private static IntPtr GetFunctionPointer()
			{
				IntPtr intPtr = (IntPtr)0;
				Bindings.QuatFunctions.Euler_00004DD3$BurstDirectCall.GetFunctionPointerDiscard(ref intPtr);
				return intPtr;
			}

			public unsafe static int Invoke(lua_State* L)
			{
				if (BurstCompiler.IsEnabled)
				{
					IntPtr functionPointer = Bindings.QuatFunctions.Euler_00004DD3$BurstDirectCall.GetFunctionPointer();
					if (functionPointer != 0)
					{
						return calli(System.Int32(lua_State*), L, functionPointer);
					}
				}
				return Bindings.QuatFunctions.Euler$BurstManaged(L);
			}

			private static IntPtr Pointer;
		}
	}

	public struct GorillaLocomotionSettings
	{
		public float velocityLimit;

		public float slideVelocityLimit;

		public float maxJumpSpeed;

		public float jumpMultiplier;
	}

	[BurstCompile]
	public struct PlayerInput
	{
		public float leftXAxis;

		[MarshalAs(UnmanagedType.U1)]
		public bool leftPrimaryButton;

		public float rightXAxis;

		[MarshalAs(UnmanagedType.U1)]
		public bool rightPrimaryButton;

		public float leftYAxis;

		[MarshalAs(UnmanagedType.U1)]
		public bool leftSecondaryButton;

		public float rightYAxis;

		[MarshalAs(UnmanagedType.U1)]
		public bool rightSecondaryButton;

		public float leftTrigger;

		public float rightTrigger;

		public float leftGrip;

		public float rightGrip;
	}

	public static class JSON
	{
		public unsafe static Dictionary<object, object> ConsumeTable(lua_State* L, int tableIndex)
		{
			Dictionary<object, object> dictionary = new Dictionary<object, object>();
			Luau.lua_pushnil(L);
			if (tableIndex < 0)
			{
				tableIndex--;
			}
			while (Luau.lua_next(L, tableIndex) != 0)
			{
				Luau.lua_Types lua_Types = (Luau.lua_Types)Luau.lua_type(L, -1);
				Luau.lua_Types lua_Types2 = (Luau.lua_Types)Luau.lua_type(L, -2);
				object obj;
				if (lua_Types2 == Luau.lua_Types.LUA_TSTRING)
				{
					obj = new string(Luau.lua_tostring(L, -2));
				}
				else
				{
					if (lua_Types2 != Luau.lua_Types.LUA_TNUMBER)
					{
						FixedString64Bytes fixedString64Bytes = "Invalid key in table, key must be a string or a number";
						Luau.luaL_errorL(L, (sbyte*)((byte*)UnsafeUtility.AddressOf<FixedString64Bytes>(ref fixedString64Bytes) + 2));
						return null;
					}
					obj = Luau.lua_tonumber(L, -2);
				}
				switch (lua_Types)
				{
				case Luau.lua_Types.LUA_TBOOLEAN:
					dictionary.Add(obj, Luau.lua_toboolean(L, -1) == 1);
					Luau.lua_pop(L, 1);
					continue;
				case Luau.lua_Types.LUA_TNUMBER:
					dictionary.Add(obj, Luau.luaL_checknumber(L, -1));
					Luau.lua_pop(L, 1);
					continue;
				case Luau.lua_Types.LUA_TSTRING:
					dictionary.Add(obj, new string(Luau.lua_tostring(L, -1)));
					Luau.lua_pop(L, 1);
					continue;
				case Luau.lua_Types.LUA_TTABLE:
				case Luau.lua_Types.LUA_TUSERDATA:
					if (Luau.luaL_getmetafield(L, -1, "metahash") == 1)
					{
						BurstClassInfo.ClassInfo classInfo;
						if (!BurstClassInfo.ClassList.InfoFields.Data.TryGetValue((int)Luau.luaL_checknumber(L, -1), out classInfo))
						{
							FixedString64Bytes fixedString64Bytes2 = "\"Internal Class Info Error No Metatable Found\"";
							Luau.luaL_errorL(L, (sbyte*)((byte*)UnsafeUtility.AddressOf<FixedString64Bytes>(ref fixedString64Bytes2) + 2));
							return null;
						}
						Luau.lua_pop(L, 1);
						FixedString32Bytes fixedString32Bytes = "Vec3";
						if ((in classInfo.Name) == (in fixedString32Bytes))
						{
							dictionary.Add(obj, *Luau.lua_class_get<Vector3>(L, -1));
							Luau.lua_pop(L, 1);
							continue;
						}
						fixedString32Bytes = "Quat";
						if ((in classInfo.Name) == (in fixedString32Bytes))
						{
							dictionary.Add(obj, *Luau.lua_class_get<Quaternion>(L, -1));
							Luau.lua_pop(L, 1);
							continue;
						}
						FixedString32Bytes fixedString32Bytes2 = "Invalid type in table";
						Luau.luaL_errorL(L, (sbyte*)((byte*)UnsafeUtility.AddressOf<FixedString32Bytes>(ref fixedString32Bytes2) + 2));
						return null;
					}
					else
					{
						object obj2 = Bindings.JSON.ConsumeTable(L, -1);
						Luau.lua_pop(L, 1);
						if (obj2 != null)
						{
							dictionary.Add(obj, obj2);
							continue;
						}
						return null;
					}
					break;
				}
				FixedString32Bytes fixedString32Bytes3 = "Unknown type in table";
				Luau.luaL_errorL(L, (sbyte*)((byte*)UnsafeUtility.AddressOf<FixedString32Bytes>(ref fixedString32Bytes3) + 2));
				return null;
			}
			return dictionary;
		}

		private static int ParseStrictInt(string input)
		{
			if (string.IsNullOrEmpty(input) || input != input.Trim())
			{
				return -1;
			}
			int num;
			if (!int.TryParse(input, out num))
			{
				return -1;
			}
			return num;
		}

		private static bool CompareKeys(JObject obj, HashSet<string> set)
		{
			HashSet<string> hashSet = new HashSet<string>(from p in obj.Properties()
				select p.Name);
			return set.SetEquals(hashSet);
		}

		private unsafe static bool TryPushValue(lua_State* L, JToken value)
		{
			JObject jobject = value as JObject;
			if (jobject != null)
			{
				if (Bindings.JSON.CompareKeys(jobject, new HashSet<string> { "x", "y", "z" }))
				{
					float num = jobject["x"].ToObject<float>();
					float num2 = jobject["y"].ToObject<float>();
					float num3 = jobject["z"].ToObject<float>();
					Vector3 vector = new Vector3(num, num2, num3);
					*Luau.lua_class_push<Vector3>(L) = vector;
				}
				else if (Bindings.JSON.CompareKeys(jobject, new HashSet<string> { "x", "y", "z", "w" }))
				{
					float num4 = jobject["x"].ToObject<float>();
					float num5 = jobject["y"].ToObject<float>();
					float num6 = jobject["z"].ToObject<float>();
					float num7 = jobject["w"].ToObject<float>();
					Quaternion quaternion = new Quaternion(num4, num5, num6, num7);
					*Luau.lua_class_push<Quaternion>(L) = quaternion;
				}
				else
				{
					Bindings.JSON.PushTable(L, jobject);
				}
				return true;
			}
			JArray jarray = value as JArray;
			if (jarray != null)
			{
				Luau.lua_createtable(L, jarray.Count, 0);
				int num8 = 0;
				foreach (JToken jtoken in jarray)
				{
					if (jtoken != null && Bindings.JSON.TryPushValue(L, jtoken))
					{
						Luau.lua_rawseti(L, -2, ++num8);
					}
				}
				return true;
			}
			if (value is JValue)
			{
				JTokenType type = value.Type;
				if (type == JTokenType.Integer || type == JTokenType.Float)
				{
					Luau.lua_pushnumber(L, value.ToObject<double>());
					return true;
				}
				if (type == JTokenType.Boolean)
				{
					Luau.lua_pushboolean(L, value.ToObject<bool>() ? 1 : 0);
					return true;
				}
				if (type == JTokenType.String)
				{
					Luau.lua_pushstring(L, value.ToString());
					return true;
				}
			}
			return false;
		}

		public unsafe static bool PushTable(lua_State* L, JObject table)
		{
			Luau.lua_createtable(L, 0, 0);
			foreach (KeyValuePair<string, JToken> keyValuePair in table)
			{
				if (keyValuePair.Key != null && keyValuePair.Value != null)
				{
					int num = Bindings.JSON.ParseStrictInt(keyValuePair.Key);
					if (num == -1)
					{
						Luau.lua_pushstring(L, keyValuePair.Key);
					}
					if (!Bindings.JSON.TryPushValue(L, keyValuePair.Value))
					{
						if (num == -1)
						{
							Luau.lua_pop(L, 1);
						}
					}
					else if (num == -1)
					{
						Luau.lua_rawset(L, -3);
					}
					else
					{
						Luau.lua_rawseti(L, -2, num);
					}
				}
			}
			return true;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int DataSave(lua_State* L)
		{
			int num;
			try
			{
				string text = Bindings.DataSaveUtils.ConvertForSave(Bindings.JSON.ConsumeTable(L, 1)).ToString(Formatting.Indented, Array.Empty<JsonConverter>());
				if (text.Length > 10000)
				{
					Luau.luaL_errorL(L, "Save exceeds 10000 bytes", Array.Empty<string>());
					num = 0;
				}
				else
				{
					DirectoryInfo directoryInfo = new DirectoryInfo(Path.Join(Bindings.JSON.ModIODirectory, "saves", CustomMapLoader.LoadedMapModId.ToString()));
					if (!directoryInfo.Exists)
					{
						directoryInfo.Create();
					}
					File.WriteAllText(Path.Join(directoryInfo.FullName, "luau.json"), text);
					num = 0;
				}
			}
			catch (Exception ex)
			{
				Debug.LogError(string.Format("DataSave failed: {0}", ex));
				Luau.luaL_errorL(L, "DataSave failed", Array.Empty<string>());
				num = 0;
			}
			return num;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int DataLoad(lua_State* L)
		{
			int num;
			try
			{
				DirectoryInfo directoryInfo = new DirectoryInfo(Path.Join(Bindings.JSON.ModIODirectory, "saves", CustomMapLoader.LoadedMapModId.ToString()));
				if (!directoryInfo.Exists)
				{
					Luau.lua_createtable(L, 0, 0);
					num = 1;
				}
				else
				{
					FileInfo[] files = directoryInfo.GetFiles("luau.json");
					if (files.Length == 0)
					{
						Luau.lua_createtable(L, 0, 0);
						num = 1;
					}
					else
					{
						JObject jobject = JsonConvert.DeserializeObject<JObject>(File.ReadAllText(files[0].FullName));
						if (Bindings.JSON.PushTable(L, jobject))
						{
							num = 1;
						}
						else
						{
							num = 0;
						}
					}
				}
			}
			catch
			{
				Luau.luaL_errorL(L, "Error while loading data", Array.Empty<string>());
				num = 0;
			}
			return num;
		}

		private static string ModIODirectory = ((Application.platform == RuntimePlatform.WindowsPlayer) ? Path.Join(Application.persistentDataPath, "luauDataSaves") : Path.Join(Path.Join(Application.persistentDataPath, "mod.io", "06657"), "data"));
	}

	[BurstCompile]
	public struct LuauRoomState
	{
		[MarshalAs(UnmanagedType.U1)]
		public bool IsQuest;

		public float FPS;

		[MarshalAs(UnmanagedType.U1)]
		public bool IsPrivate;

		public FixedString32Bytes RoomCode;
	}

	public static class PlayerUtils
	{
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int TeleportPlayer(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			bool flag = Luau.lua_toboolean(L, 2) == 1;
			if (GTPlayer.hasInstance)
			{
				GTPlayer instance = GTPlayer.Instance;
				Vector3 position = instance.transform.position;
				Vector3 vector2 = instance.mainCamera.transform.position - position;
				Vector3 vector3 = vector - vector2;
				instance.TeleportTo(vector3, instance.transform.rotation, flag, false);
			}
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int SetVelocity(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1);
			if (GTPlayer.hasInstance)
			{
				GTPlayer.Instance.SetVelocity(vector);
			}
			return 0;
		}
	}

	public static class DataSaveUtils
	{
		public static JToken ConvertForSave(object value)
		{
			if (value == null)
			{
				return JValue.CreateNull();
			}
			if (value is Vector3)
			{
				return Bindings.DataSaveUtils.SerializeVector3((Vector3)value);
			}
			if (value is Quaternion)
			{
				return Bindings.DataSaveUtils.SerializeQuaternion((Quaternion)value);
			}
			if (value is Dictionary<object, object>)
			{
				Dictionary<object, object> dictionary = (Dictionary<object, object>)value;
				JObject jobject = new JObject();
				foreach (KeyValuePair<object, object> keyValuePair in dictionary)
				{
					if (keyValuePair.Key != null)
					{
						jobject[keyValuePair.Key.ToString()] = Bindings.DataSaveUtils.ConvertForSave(keyValuePair.Value);
					}
				}
				return jobject;
			}
			return JToken.FromObject(value);
		}

		private static JObject SerializeVector3(Vector3 value)
		{
			JObject jobject = new JObject();
			jobject["x"] = value.x;
			jobject["y"] = value.y;
			jobject["z"] = value.z;
			return jobject;
		}

		private static JObject SerializeQuaternion(Quaternion value)
		{
			JObject jobject = new JObject();
			jobject["x"] = value.x;
			jobject["y"] = value.y;
			jobject["z"] = value.z;
			jobject["w"] = value.w;
			return jobject;
		}
	}

	public static class RayCastUtils
	{
		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int RayCast(lua_State* L)
		{
			Vector3 vector = *Luau.lua_class_get<Vector3>(L, 1, "Vec3");
			Vector3 vector2 = *Luau.lua_class_get<Vector3>(L, 2, "Vec3");
			if (!Physics.Raycast(vector, vector2, out Bindings.RayCastUtils.rayHit))
			{
				return 0;
			}
			Luau.lua_createtable(L, 0, 0);
			Luau.lua_pushstring(L, "distance");
			Luau.lua_pushnumber(L, (double)Bindings.RayCastUtils.rayHit.distance);
			Luau.lua_rawset(L, -3);
			Luau.lua_pushstring(L, "point");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = Bindings.RayCastUtils.rayHit.point;
			Luau.lua_rawset(L, -3);
			Luau.lua_pushstring(L, "normal");
			*Luau.lua_class_push<Vector3>(L, "Vec3") = Bindings.RayCastUtils.rayHit.normal;
			Luau.lua_rawset(L, -3);
			Luau.lua_pushstring(L, "object");
			IntPtr intPtr;
			if (Bindings.LuauGameObjectList.TryGetValue(Bindings.RayCastUtils.rayHit.transform.gameObject, out intPtr))
			{
				Luau.lua_class_push(L, "GameObject", intPtr);
			}
			else
			{
				Luau.lua_pushnil(L);
			}
			Luau.lua_rawset(L, -3);
			Luau.lua_pushstring(L, "player");
			Collider collider = Bindings.RayCastUtils.rayHit.collider;
			VRRig vrrig = ((collider != null) ? collider.GetComponentInParent<VRRig>() : null);
			if (vrrig != null)
			{
				NetPlayer creator = vrrig.creator;
				if (creator != null)
				{
					IntPtr intPtr2;
					if (Bindings.LuauPlayerList.TryGetValue(creator.ActorNumber, out intPtr2))
					{
						Luau.lua_class_push(L, "Player", intPtr2);
					}
					else
					{
						Luau.lua_pushnil(L);
					}
				}
				else
				{
					Luau.lua_pushnil(L);
				}
			}
			else
			{
				Luau.lua_pushnil(L);
			}
			Luau.lua_rawset(L, -3);
			return 1;
		}

		public static RaycastHit rayHit;
	}

	public static class Components
	{
		public unsafe static void Build(lua_State* L)
		{
			Bindings.Components.LuauParticleSystemBindings.Builder(L);
			Bindings.Components.LuauAudioSourceBindings.Builder(L);
			Bindings.Components.LuauLightBindings.Builder(L);
			Bindings.Components.LuauAnimatorBindings.Builder(L);
		}

		public static Dictionary<IntPtr, object> ComponentList = new Dictionary<IntPtr, object>();

		public static class LuauParticleSystemBindings
		{
			public unsafe static void Builder(lua_State* L)
			{
				LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.Components.LuauParticleSystemBindings.LuauParticleSystem>("ParticleSystem").AddFunction("play", new lua_CFunction(Bindings.Components.LuauParticleSystemBindings.play)).AddFunction("stop", new lua_CFunction(Bindings.Components.LuauParticleSystemBindings.stop)).AddFunction("clear", new lua_CFunction(Bindings.Components.LuauParticleSystemBindings.clear))
					.Build(L, false));
			}

			public unsafe static ParticleSystem GetParticleSystem(lua_State* L)
			{
				Bindings.Components.LuauParticleSystemBindings.LuauParticleSystem* ptr = Luau.lua_class_get<Bindings.Components.LuauParticleSystemBindings.LuauParticleSystem>(L, 1);
				object obj;
				if (Bindings.Components.ComponentList.TryGetValue((IntPtr)((void*)ptr), out obj))
				{
					ParticleSystem particleSystem = obj as ParticleSystem;
					if (particleSystem != null)
					{
						return particleSystem;
					}
				}
				return null;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int play(lua_State* L)
			{
				ParticleSystem particleSystem = Bindings.Components.LuauParticleSystemBindings.GetParticleSystem(L);
				if (particleSystem != null)
				{
					particleSystem.Play();
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int stop(lua_State* L)
			{
				ParticleSystem particleSystem = Bindings.Components.LuauParticleSystemBindings.GetParticleSystem(L);
				if (particleSystem != null)
				{
					particleSystem.Stop();
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int clear(lua_State* L)
			{
				ParticleSystem particleSystem = Bindings.Components.LuauParticleSystemBindings.GetParticleSystem(L);
				if (particleSystem != null)
				{
					particleSystem.Clear();
				}
				return 0;
			}

			public struct LuauParticleSystem
			{
				public int x;
			}
		}

		public static class LuauAudioSourceBindings
		{
			public unsafe static void Builder(lua_State* L)
			{
				LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.Components.LuauAudioSourceBindings.LuauAudioSource>("AudioSource").AddFunction("play", new lua_CFunction(Bindings.Components.LuauAudioSourceBindings.play)).AddFunction("setVolume", new lua_CFunction(Bindings.Components.LuauAudioSourceBindings.setVolume)).AddFunction("setLoop", new lua_CFunction(Bindings.Components.LuauAudioSourceBindings.setLoop))
					.AddFunction("setPitch", new lua_CFunction(Bindings.Components.LuauAudioSourceBindings.setPitch))
					.AddFunction("setMinDistance", new lua_CFunction(Bindings.Components.LuauAudioSourceBindings.setMinDistance))
					.AddFunction("setMaxDistance", new lua_CFunction(Bindings.Components.LuauAudioSourceBindings.setMaxDistance))
					.Build(L, false));
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static AudioSource GetAudioSource(lua_State* L)
			{
				Bindings.Components.LuauAudioSourceBindings.LuauAudioSource* ptr = Luau.lua_class_get<Bindings.Components.LuauAudioSourceBindings.LuauAudioSource>(L, 1);
				object obj;
				if (Bindings.Components.ComponentList.TryGetValue((IntPtr)((void*)ptr), out obj))
				{
					AudioSource audioSource = obj as AudioSource;
					if (audioSource != null)
					{
						return audioSource;
					}
				}
				return null;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int play(lua_State* L)
			{
				AudioSource audioSource = Bindings.Components.LuauAudioSourceBindings.GetAudioSource(L);
				if (audioSource != null)
				{
					audioSource.Play();
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int setVolume(lua_State* L)
			{
				AudioSource audioSource = Bindings.Components.LuauAudioSourceBindings.GetAudioSource(L);
				double num = Luau.luaL_checknumber(L, 2);
				if (audioSource != null)
				{
					audioSource.volume = (float)num;
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int setLoop(lua_State* L)
			{
				AudioSource audioSource = Bindings.Components.LuauAudioSourceBindings.GetAudioSource(L);
				bool flag = Luau.lua_toboolean(L, 2) == 1;
				if (audioSource != null)
				{
					audioSource.loop = flag;
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int setPitch(lua_State* L)
			{
				AudioSource audioSource = Bindings.Components.LuauAudioSourceBindings.GetAudioSource(L);
				double num = Luau.luaL_checknumber(L, 2);
				if (audioSource != null)
				{
					audioSource.pitch = (float)num;
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int setMinDistance(lua_State* L)
			{
				AudioSource audioSource = Bindings.Components.LuauAudioSourceBindings.GetAudioSource(L);
				double num = Luau.luaL_checknumber(L, 2);
				if (audioSource != null)
				{
					audioSource.minDistance = (float)num;
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int setMaxDistance(lua_State* L)
			{
				AudioSource audioSource = Bindings.Components.LuauAudioSourceBindings.GetAudioSource(L);
				double num = Luau.luaL_checknumber(L, 2);
				if (audioSource != null)
				{
					audioSource.maxDistance = (float)num;
				}
				return 0;
			}

			public struct LuauAudioSource
			{
				public int x;
			}
		}

		public static class LuauLightBindings
		{
			public unsafe static void Builder(lua_State* L)
			{
				LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.Components.LuauLightBindings.LuauLight>("Light").AddFunction("setColor", new lua_CFunction(Bindings.Components.LuauLightBindings.setColor)).AddFunction("setIntensity", new lua_CFunction(Bindings.Components.LuauLightBindings.setIntensity)).AddFunction("setRange", new lua_CFunction(Bindings.Components.LuauLightBindings.setRange))
					.Build(L, false));
			}

			public unsafe static Light GetLight(lua_State* L)
			{
				Bindings.Components.LuauLightBindings.LuauLight* ptr = Luau.lua_class_get<Bindings.Components.LuauLightBindings.LuauLight>(L, 1);
				object obj;
				if (Bindings.Components.ComponentList.TryGetValue((IntPtr)((void*)ptr), out obj))
				{
					Light light = obj as Light;
					if (light != null)
					{
						return light;
					}
				}
				return null;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int setColor(lua_State* L)
			{
				Light light = Bindings.Components.LuauLightBindings.GetLight(L);
				Vector3 vector = *Luau.lua_class_get<Vector3>(L, 2);
				if (light != null)
				{
					light.color = new Color(vector.x, vector.y, vector.z);
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int setIntensity(lua_State* L)
			{
				Light light = Bindings.Components.LuauLightBindings.GetLight(L);
				double num = Luau.luaL_checknumber(L, 2);
				if (light != null)
				{
					light.intensity = (float)num;
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int setRange(lua_State* L)
			{
				Light light = Bindings.Components.LuauLightBindings.GetLight(L);
				double num = Luau.luaL_checknumber(L, 2);
				if (light != null)
				{
					light.range = (float)num;
				}
				return 0;
			}

			public struct LuauLight
			{
				public int x;
			}
		}

		public static class LuauAnimatorBindings
		{
			public unsafe static void Builder(lua_State* L)
			{
				LuauVm.ClassBuilders.Append(new LuauClassBuilder<Bindings.Components.LuauAnimatorBindings.LuauAnimator>("Animator").AddFunction("setSpeed", new lua_CFunction(Bindings.Components.LuauAnimatorBindings.setSpeed)).AddFunction("startPlayback", new lua_CFunction(Bindings.Components.LuauAnimatorBindings.startPlayback)).AddFunction("stopPlayback", new lua_CFunction(Bindings.Components.LuauAnimatorBindings.stopPlayback))
					.AddFunction("reset", new lua_CFunction(Bindings.Components.LuauAnimatorBindings.reset))
					.Build(L, false));
			}

			public unsafe static Animator GetAnimator(lua_State* L)
			{
				Bindings.Components.LuauAnimatorBindings.LuauAnimator* ptr = Luau.lua_class_get<Bindings.Components.LuauAnimatorBindings.LuauAnimator>(L, 1);
				object obj;
				if (Bindings.Components.ComponentList.TryGetValue((IntPtr)((void*)ptr), out obj))
				{
					Animator animator = obj as Animator;
					if (animator != null)
					{
						return animator;
					}
				}
				return null;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int setSpeed(lua_State* L)
			{
				Animator animator = Bindings.Components.LuauAnimatorBindings.GetAnimator(L);
				double num = Luau.luaL_checknumber(L, 2);
				if (animator != null)
				{
					animator.speed = (float)num;
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int startPlayback(lua_State* L)
			{
				Animator animator = Bindings.Components.LuauAnimatorBindings.GetAnimator(L);
				if (animator != null)
				{
					animator.StartPlayback();
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int stopPlayback(lua_State* L)
			{
				Animator animator = Bindings.Components.LuauAnimatorBindings.GetAnimator(L);
				if (animator != null)
				{
					animator.StopPlayback();
				}
				return 0;
			}

			[MonoPInvokeCallback(typeof(lua_CFunction))]
			public unsafe static int reset(lua_State* L)
			{
				Animator animator = Bindings.Components.LuauAnimatorBindings.GetAnimator(L);
				if (animator != null)
				{
					animator.ResetToEntryState();
				}
				return 0;
			}

			public struct LuauAnimator
			{
				public int x;
			}
		}
	}

	[BurstCompile]
	public struct MInventoryItem
	{
		public FixedString512Bytes Name;

		public int Quantity;

		public FixedString512Bytes InGameId;

		public FixedString512Bytes DisplayName;

		public FixedString512Bytes DisplayDescription;

		public FixedString512Bytes ID;
	}

	[BurstCompile]
	public struct MOnlineError
	{
		public FixedString512Bytes Name;

		public FixedString512Bytes Message;

		public FixedString64Bytes ErrorCode;

		public int HttpCode;
	}

	[BurstCompile]
	public static class OnlineFunctions
	{
		private unsafe static void DispatchOnlineError(lua_State* L, int errorCallbackRID, LuauScriptRunner runner, string name, string message, string errorCode, int httpCode)
		{
			Luau.lua_getref(L, errorCallbackRID);
			if (Luau.lua_type(L, -1) == 7)
			{
				Bindings.MOnlineError* ptr = Luau.lua_class_push<Bindings.MOnlineError>(L);
				(ref ptr->Name).CopyFromTruncated<FixedString512Bytes>(name);
				(ref ptr->Message).CopyFromTruncated<FixedString512Bytes>(message);
				(ref ptr->ErrorCode).CopyFromTruncated<FixedString64Bytes>(errorCode);
				ptr->HttpCode = httpCode;
				int num = Luau.lua_pcall(L, 1, 0, 0);
				if (num != 0)
				{
					if (runner != null)
					{
						if (LuauScriptRunner.ErrorCheck(L, num))
						{
							runner.ShouldTick = false;
							return;
						}
					}
					else
					{
						sbyte* ptr2 = Luau.lua_tostring(L, -1);
						LuauHud.Instance.LuauLog(new string(ptr2));
						Luau.lua_pop(L, 1);
					}
				}
			}
			else
			{
				Luau.lua_pop(L, 1);
			}
			Luau.lua_unref(L, errorCallbackRID);
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetLocalPlayerInventory(lua_State* L)
		{
			if (Luau.lua_type(L, 1) != 7)
			{
				Luau.luaL_errorL(L, "getInventory expects a callback function", Array.Empty<string>());
				return 0;
			}
			if (Luau.lua_type(L, 2) != 7)
			{
				Luau.luaL_errorL(L, "getInventory expects an error callback function", Array.Empty<string>());
				return 0;
			}
			bool flag = Bindings.OnlineFunctions.RateLimitBackendFunction(delegate
			{
				int callbackRID = Luau.lua_ref(L, 1);
				int errorCallbackRID = Luau.lua_ref(L, 2);
				bool userInventory = MothershipClientApiUnity.GetUserInventory(delegate(MothershipGetInventoryResponse Response)
				{
					Bindings.OnlineFunctions.ClearBackendFunctionInFlight("GetInventory");
					LuauScriptRunner luauScriptRunner = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
					if (luauScriptRunner == null)
					{
						return;
					}
					Bindings.OnlineFunctions.CachedInventory = new Dictionary<string, Bindings.OnlineFunctions.CachedInventoryItem>();
					Luau.lua_getref(L, callbackRID);
					if (Luau.lua_type(L, -1) == 7)
					{
						foreach (KeyValuePair<string, MothershipPlayerInventorySummary> keyValuePair in Response.Results)
						{
							foreach (MothershipInventoryItemSummary mothershipInventoryItemSummary in keyValuePair.Value.entitlements)
							{
								if (Bindings.OnlineFunctions.CachedInventory.ContainsKey(mothershipInventoryItemSummary.entitlement_id))
								{
									Bindings.OnlineFunctions.CachedInventory[mothershipInventoryItemSummary.entitlement_id].Quantity += mothershipInventoryItemSummary.quantity;
								}
								else
								{
									Bindings.OnlineFunctions.CachedInventory.Add(mothershipInventoryItemSummary.entitlement_id, new Bindings.OnlineFunctions.CachedInventoryItem
									{
										DisplayDescription = mothershipInventoryItemSummary.display_description,
										DisplayName = mothershipInventoryItemSummary.display_name,
										ID = mothershipInventoryItemSummary.entitlement_id,
										InGameId = mothershipInventoryItemSummary.in_game_id,
										Name = mothershipInventoryItemSummary.name,
										Quantity = mothershipInventoryItemSummary.quantity
									});
								}
							}
						}
						Luau.lua_createtable(L, 0, 0);
						int num = 0;
						foreach (KeyValuePair<string, Bindings.OnlineFunctions.CachedInventoryItem> keyValuePair2 in Bindings.OnlineFunctions.CachedInventory)
						{
							if (keyValuePair2.Value.InGameId.Contains(CustomMapLoader.LoadedMapModId.ToString()) || keyValuePair2.Value.InGameId.Equals("geodes", StringComparison.OrdinalIgnoreCase))
							{
								Bindings.MInventoryItem* ptr = Luau.lua_class_push<Bindings.MInventoryItem>(L);
								(ref ptr->InGameId).CopyFromTruncated<FixedString512Bytes>(keyValuePair2.Value.InGameId);
								ptr->Quantity = keyValuePair2.Value.Quantity;
								(ref ptr->Name).CopyFromTruncated<FixedString512Bytes>(keyValuePair2.Value.Name);
								(ref ptr->DisplayDescription).CopyFromTruncated<FixedString512Bytes>(keyValuePair2.Value.DisplayDescription);
								(ref ptr->DisplayName).CopyFromTruncated<FixedString512Bytes>(keyValuePair2.Value.DisplayName);
								(ref ptr->ID).CopyFromTruncated<FixedString512Bytes>(keyValuePair2.Value.ID);
								Luau.lua_rawseti(L, -2, ++num);
							}
						}
						int num2 = Luau.lua_pcall(L, 1, 0, 0);
						if (LuauScriptRunner.ErrorCheck(L, num2))
						{
							luauScriptRunner.ShouldTick = false;
							return;
						}
					}
					else
					{
						Luau.lua_pop(L, 1);
					}
					Luau.lua_unref(L, callbackRID);
					Luau.lua_unref(L, errorCallbackRID);
				}, delegate(MothershipError Error, int code)
				{
					Bindings.OnlineFunctions.ClearBackendFunctionInFlight("GetInventory");
					LuauScriptRunner luauScriptRunner2 = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
					if (luauScriptRunner2 == null)
					{
						return;
					}
					Luau.lua_unref(L, callbackRID);
					Luau.lua_getref(L, errorCallbackRID);
					if (Luau.lua_type(L, -1) == 7)
					{
						Bindings.MOnlineError* ptr2 = Luau.lua_class_push<Bindings.MOnlineError>(L);
						(ref ptr2->Name).CopyFromTruncated<FixedString512Bytes>(Error.Name);
						(ref ptr2->Message).CopyFromTruncated<FixedString512Bytes>(Error.Message);
						(ref ptr2->ErrorCode).CopyFromTruncated<FixedString64Bytes>(Error.MothershipErrorCode);
						ptr2->HttpCode = code;
						int num3 = Luau.lua_pcall(L, 1, 0, 0);
						if (LuauScriptRunner.ErrorCheck(L, num3))
						{
							luauScriptRunner2.ShouldTick = false;
							return;
						}
					}
					else
					{
						Luau.lua_pop(L, 1);
					}
					Luau.lua_unref(L, errorCallbackRID);
				});
				if (!userInventory)
				{
					Luau.lua_unref(L, callbackRID);
					Luau.lua_unref(L, errorCallbackRID);
				}
				return userInventory;
			}, "GetInventory");
			Luau.lua_pushboolean(L, flag ? 1 : 0);
			return 1;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int GetInventoryForPlayer(lua_State* L)
		{
			Debug.Log("In get inventory for player");
			if (Luau.lua_type(L, 1) != 3)
			{
				Luau.luaL_errorL(L, "getInventoryForPlayer expects a number as the first argument", Array.Empty<string>());
				return 0;
			}
			if (Luau.lua_type(L, 2) != 7)
			{
				Luau.luaL_errorL(L, "getInventoryForPlayer expects a callback function", Array.Empty<string>());
				return 0;
			}
			if (Luau.lua_type(L, 3) != 7)
			{
				Luau.luaL_errorL(L, "getInventoryForPlayer expects an error callback function", Array.Empty<string>());
				return 0;
			}
			Debug.Log("Past get inventory for player param validation");
			bool flag = Bindings.OnlineFunctions.RateLimitBackendFunction(delegate
			{
				int num = (int)Luau.luaL_checknumber(L, 1);
				int callbackRID = Luau.lua_ref(L, 2);
				int errorCallbackRID = Luau.lua_ref(L, 3);
				string playerMothershipId = NetworkSystem.Instance.GetPlayerMothershipId(num);
				Debug.Log("Target Mothership ID " + playerMothershipId);
				if (!playerMothershipId.IsNullOrEmpty())
				{
					bool userInventory = MothershipClientApiUnity.GetUserInventory(playerMothershipId, delegate(MothershipGetMergedInventoryResponse Response)
					{
						Debug.Log("In get user inventory success callback");
						Bindings.OnlineFunctions.ClearBackendFunctionInFlight("GetInventoryForUser");
						LuauScriptRunner luauScriptRunner2 = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
						if (luauScriptRunner2 == null)
						{
							return;
						}
						Luau.lua_getref(L, callbackRID);
						if (Luau.lua_type(L, -1) == 7)
						{
							Luau.lua_createtable(L, 0, 0);
							int num3 = 0;
							foreach (MothershipInventoryItemSummary mothershipInventoryItemSummary in Response.Results)
							{
								if (mothershipInventoryItemSummary.in_game_id.Contains(CustomMapLoader.LoadedMapModId.ToString()) || mothershipInventoryItemSummary.in_game_id.Equals("geodes", StringComparison.OrdinalIgnoreCase))
								{
									Bindings.MInventoryItem* ptr2 = Luau.lua_class_push<Bindings.MInventoryItem>(L);
									(ref ptr2->InGameId).CopyFromTruncated<FixedString512Bytes>(mothershipInventoryItemSummary.in_game_id);
									ptr2->Quantity = mothershipInventoryItemSummary.quantity;
									(ref ptr2->Name).CopyFromTruncated<FixedString512Bytes>(mothershipInventoryItemSummary.name);
									(ref ptr2->DisplayDescription).CopyFromTruncated<FixedString512Bytes>(mothershipInventoryItemSummary.display_description);
									(ref ptr2->DisplayName).CopyFromTruncated<FixedString512Bytes>(mothershipInventoryItemSummary.display_name);
									(ref ptr2->ID).CopyFromTruncated<FixedString512Bytes>(mothershipInventoryItemSummary.entitlement_id);
									Luau.lua_rawseti(L, -2, ++num3);
								}
							}
							Debug.Log("In get user inventory success callback, calling back lua now");
							int num4 = Luau.lua_pcall(L, 1, 0, 0);
							if (LuauScriptRunner.ErrorCheck(L, num4))
							{
								luauScriptRunner2.ShouldTick = false;
								return;
							}
						}
						else
						{
							Luau.lua_pop(L, 1);
						}
						Luau.lua_unref(L, callbackRID);
						Luau.lua_unref(L, errorCallbackRID);
					}, delegate(MothershipError Error, int code)
					{
						Bindings.OnlineFunctions.ClearBackendFunctionInFlight("GetInventoryForUser");
						LuauScriptRunner luauScriptRunner3 = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
						if (luauScriptRunner3 == null)
						{
							return;
						}
						Luau.lua_unref(L, callbackRID);
						Luau.lua_getref(L, errorCallbackRID);
						if (Luau.lua_type(L, -1) == 7)
						{
							Bindings.MOnlineError* ptr3 = Luau.lua_class_push<Bindings.MOnlineError>(L);
							(ref ptr3->Name).CopyFromTruncated<FixedString512Bytes>(Error.Name);
							(ref ptr3->Message).CopyFromTruncated<FixedString512Bytes>(Error.Message);
							(ref ptr3->ErrorCode).CopyFromTruncated<FixedString64Bytes>(Error.MothershipErrorCode);
							ptr3->HttpCode = code;
							int num5 = Luau.lua_pcall(L, 1, 0, 0);
							if (LuauScriptRunner.ErrorCheck(L, num5))
							{
								luauScriptRunner3.ShouldTick = false;
								return;
							}
						}
						else
						{
							Luau.lua_pop(L, 1);
						}
						Luau.lua_unref(L, errorCallbackRID);
					});
					if (!userInventory)
					{
						Luau.lua_unref(L, callbackRID);
						Luau.lua_unref(L, errorCallbackRID);
					}
					return userInventory;
				}
				Bindings.OnlineFunctions.ClearBackendFunctionInFlight("GetInventoryForUser");
				LuauScriptRunner luauScriptRunner = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
				Luau.lua_unref(L, callbackRID);
				if (luauScriptRunner == null)
				{
					Luau.lua_unref(L, errorCallbackRID);
					return false;
				}
				Luau.lua_getref(L, errorCallbackRID);
				if (Luau.lua_type(L, -1) == 7)
				{
					Bindings.MOnlineError* ptr = Luau.lua_class_push<Bindings.MOnlineError>(L);
					(ref ptr->Name).CopyFromTruncated<FixedString512Bytes>("No Mothership Player found for that actor ID");
					(ref ptr->Message).CopyFromTruncated<FixedString512Bytes>("Is that actor ID in this room?");
					(ref ptr->ErrorCode).CopyFromTruncated<FixedString64Bytes>("99999");
					ptr->HttpCode = 0;
					int num2 = Luau.lua_pcall(L, 1, 0, 0);
					if (LuauScriptRunner.ErrorCheck(L, num2))
					{
						luauScriptRunner.ShouldTick = false;
						return false;
					}
				}
				Luau.lua_unref(L, errorCallbackRID);
				return false;
			}, "GetInventoryForUser");
			Luau.lua_pushboolean(L, flag ? 1 : 0);
			return 1;
		}

		private unsafe static LuauScriptRunner FindAliveScriptRunner(lua_State* L)
		{
			foreach (LuauScriptRunner luauScriptRunner in LuauScriptRunner.ScriptRunners)
			{
				if (luauScriptRunner.L == L)
				{
					return luauScriptRunner.ShouldTick ? luauScriptRunner : null;
				}
			}
			return null;
		}

		public static void ResetOnlineFunctionsState()
		{
			Bindings.OnlineFunctions.VStumpMothershipOfferDisplayId = "";
			Bindings.OnlineFunctions.CachedStore = null;
			Bindings.OnlineFunctions.CachedInventory = null;
			Bindings.OnlineFunctions._consentInFlight = false;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int LoadStorefront(lua_State* L)
		{
			if (Luau.lua_type(L, 1) != 7)
			{
				Luau.luaL_errorL(L, "getStore expects a callback function", Array.Empty<string>());
				return 0;
			}
			if (Luau.lua_type(L, 2) != 7)
			{
				Luau.luaL_errorL(L, "getStore expects an error callback function", Array.Empty<string>());
				return 0;
			}
			bool flag = Bindings.OnlineFunctions.RateLimitBackendFunction(delegate
			{
				int callbackRID = Luau.lua_ref(L, 1);
				int errorCallbackRID = Luau.lua_ref(L, 2);
				bool storefront = MothershipClientApiUnity.GetStorefront(new string[0], delegate(MothershipGetStorefrontResponse Response)
				{
					Bindings.OnlineFunctions.ClearBackendFunctionInFlight("GetStore");
					LuauScriptRunner luauScriptRunner = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
					if (luauScriptRunner == null)
					{
						return;
					}
					Bindings.OnlineFunctions.CachedStore = new Dictionary<string, Bindings.OnlineFunctions.CachedOffer>();
					Luau.lua_getref(L, callbackRID);
					if (Luau.lua_type(L, -1) == 7)
					{
						JObject jobject = new JObject();
						foreach (KeyValuePair<string, MothershipBoundOfferDisplay> keyValuePair in Response.Results)
						{
							JArray jarray = new JArray();
							if (!keyValuePair.Key.Equals("vstump", StringComparison.OrdinalIgnoreCase))
							{
								Debug.Log("Skipping offer display " + keyValuePair.Key + " because it wasn't vstump");
							}
							else
							{
								if (Bindings.OnlineFunctions.VStumpMothershipOfferDisplayId.IsNullOrEmpty())
								{
									Bindings.OnlineFunctions.VStumpMothershipOfferDisplayId = keyValuePair.Value.offer_display_id;
								}
								foreach (MothershipNormalizedOffer mothershipNormalizedOffer in keyValuePair.Value.offers)
								{
									Bindings.OnlineFunctions.CachedOffer cachedOffer = new Bindings.OnlineFunctions.CachedOffer
									{
										OfferId = mothershipNormalizedOffer.OfferId,
										DisplayIndex = mothershipNormalizedOffer.DisplayIndex,
										PurchaseAllowed = mothershipNormalizedOffer.PurchaseAllowed,
										DisplayName = mothershipNormalizedOffer.DisplayName,
										DisplayDescription = mothershipNormalizedOffer.DisplayDescription
									};
									foreach (KeyValuePair<string, MothershipEntitlementDeltaSummary> keyValuePair2 in mothershipNormalizedOffer.PersonalCredits)
									{
										cachedOffer.Credits.Add(new Bindings.OnlineFunctions.CachedOfferDelta
										{
											Name = keyValuePair2.Value.name,
											InGameId = keyValuePair2.Value.in_game_id,
											Change = keyValuePair2.Value.change,
											DisplayDescription = keyValuePair2.Value.display_description,
											DisplayName = keyValuePair2.Value.display_name
										});
									}
									foreach (KeyValuePair<string, MothershipEntitlementDeltaSummary> keyValuePair3 in mothershipNormalizedOffer.PersonalDebits)
									{
										cachedOffer.Debits.Add(new Bindings.OnlineFunctions.CachedOfferDelta
										{
											Name = keyValuePair3.Value.name,
											InGameId = keyValuePair3.Value.in_game_id,
											Change = keyValuePair3.Value.change,
											DisplayDescription = keyValuePair3.Value.display_description,
											DisplayName = keyValuePair3.Value.display_name
										});
									}
									Bindings.OnlineFunctions.CachedStore[mothershipNormalizedOffer.OfferId] = cachedOffer;
									if (mothershipNormalizedOffer.OfferName.Contains(CustomMapLoader.LoadedMapModId.ToString()))
									{
										JObject jobject2 = new JObject
										{
											{ "name", mothershipNormalizedOffer.OfferName },
											{ "displayIndex", mothershipNormalizedOffer.DisplayIndex },
											{ "purchasable", mothershipNormalizedOffer.PurchaseAllowed },
											{
												"displayId",
												keyValuePair.Value.offer_display_id
											},
											{ "id", mothershipNormalizedOffer.OfferId },
											{ "displayName", mothershipNormalizedOffer.DisplayName },
											{ "displayDescription", mothershipNormalizedOffer.DisplayDescription }
										};
										JObject jobject3 = new JObject();
										foreach (KeyValuePair<string, MothershipEntitlementDeltaSummary> keyValuePair4 in mothershipNormalizedOffer.PersonalCredits)
										{
											jobject3.Add(keyValuePair4.Key, new JObject
											{
												{
													"inGameId",
													keyValuePair4.Value.in_game_id
												},
												{
													"change",
													keyValuePair4.Value.change
												},
												{
													"displayName",
													keyValuePair4.Value.display_name
												},
												{
													"displayDescription",
													keyValuePair4.Value.display_description
												}
											});
										}
										jobject2.Add("credits", jobject3);
										JObject jobject4 = new JObject();
										foreach (KeyValuePair<string, MothershipEntitlementDeltaSummary> keyValuePair5 in mothershipNormalizedOffer.PersonalDebits)
										{
											jobject4.Add(keyValuePair5.Key, new JObject
											{
												{
													"inGameId",
													keyValuePair5.Value.in_game_id
												},
												{
													"change",
													keyValuePair5.Value.change
												},
												{
													"displayName",
													keyValuePair5.Value.display_name
												},
												{
													"displayDescription",
													keyValuePair5.Value.display_description
												}
											});
										}
										jobject2.Add("debits", jobject4);
										jarray.Add(jobject2);
									}
								}
								jobject.Add(keyValuePair.Key, jarray);
							}
						}
						Bindings.JSON.PushTable(L, jobject);
						int num = Luau.lua_pcall(L, 1, 0, 0);
						if (LuauScriptRunner.ErrorCheck(L, num))
						{
							luauScriptRunner.ShouldTick = false;
							return;
						}
					}
					else
					{
						Luau.lua_pop(L, 1);
					}
					Luau.lua_unref(L, callbackRID);
					Luau.lua_unref(L, errorCallbackRID);
				}, delegate(MothershipError Error, int StatusCode)
				{
					Bindings.OnlineFunctions.ClearBackendFunctionInFlight("GetStore");
					LuauScriptRunner luauScriptRunner2 = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
					if (luauScriptRunner2 == null)
					{
						return;
					}
					Luau.lua_unref(L, callbackRID);
					Luau.lua_getref(L, errorCallbackRID);
					if (Luau.lua_type(L, -1) == 7)
					{
						Bindings.MOnlineError* ptr = Luau.lua_class_push<Bindings.MOnlineError>(L);
						(ref ptr->Name).CopyFromTruncated<FixedString512Bytes>(Error.Name);
						(ref ptr->Message).CopyFromTruncated<FixedString512Bytes>(Error.Message);
						(ref ptr->ErrorCode).CopyFromTruncated<FixedString64Bytes>(Error.MothershipErrorCode);
						ptr->HttpCode = StatusCode;
						int num2 = Luau.lua_pcall(L, 1, 0, 0);
						if (LuauScriptRunner.ErrorCheck(L, num2))
						{
							luauScriptRunner2.ShouldTick = false;
							return;
						}
					}
					else
					{
						Luau.lua_pop(L, 1);
					}
					Luau.lua_unref(L, errorCallbackRID);
				});
				if (!storefront)
				{
					Luau.lua_unref(L, callbackRID);
					Luau.lua_unref(L, errorCallbackRID);
				}
				return storefront;
			}, "GetStore");
			Luau.lua_pushboolean(L, flag ? 1 : 0);
			return 1;
		}

		private static bool IsGeodeCurrency(string id)
		{
			return !id.IsNullOrEmpty() && id.Equals("geodes", StringComparison.OrdinalIgnoreCase);
		}

		private static void PostGeodeSpendTelemetry(string offerId, Bindings.OnlineFunctions.CachedOffer offer, List<ConsentScreen.ConsentCost> consentCosts, MothershipPurchaseOfferResponse response)
		{
			int num = 0;
			int num2 = -1;
			for (int i = 0; i < offer.Debits.Count; i++)
			{
				if (Bindings.OnlineFunctions.IsGeodeCurrency(offer.Debits[i].InGameId))
				{
					num += Mathf.Abs(offer.Debits[i].Change);
					if (num2 < 0 && i < consentCosts.Count && consentCosts[i].HasBalance)
					{
						num2 = consentCosts[i].CurrentBalance;
					}
				}
			}
			if (num <= 0)
			{
				return;
			}
			int num3 = -1;
			foreach (KeyValuePair<string, MothershipEntitlementUpdate> keyValuePair in response.Changes)
			{
				if (Bindings.OnlineFunctions.IsGeodeCurrency(keyValuePair.Value.in_game_id))
				{
					num3 = ((num3 < 0) ? keyValuePair.Value.quantity : (num3 + keyValuePair.Value.quantity));
				}
			}
			string text = "";
			for (int j = 0; j < offer.Credits.Count; j++)
			{
				if (!Bindings.OnlineFunctions.IsGeodeCurrency(offer.Credits[j].InGameId) && !offer.Credits[j].InGameId.IsNullOrEmpty())
				{
					text = (text.IsNullOrEmpty() ? offer.Credits[j].InGameId : (text + "," + offer.Credits[j].InGameId));
				}
			}
			GorillaTelemetry.PostGeodeSpendEvent(offerId, text, num, num2, num3);
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int TryPurchase(lua_State* L)
		{
			if (Luau.lua_type(L, 1) != 5)
			{
				Luau.luaL_errorL(L, "tryPurchase expects a string offer id first parameter", Array.Empty<string>());
				return 0;
			}
			if (Luau.lua_type(L, 2) != 7)
			{
				Luau.luaL_errorL(L, "tryPurchase expects a callback function second parameter", Array.Empty<string>());
				return 0;
			}
			if (Luau.lua_type(L, 3) != 7)
			{
				Luau.luaL_errorL(L, "tryPurchase expects an error callback function third parameter", Array.Empty<string>());
				return 0;
			}
			string offerId = Marshal.PtrToStringAnsi((IntPtr)((void*)Luau.luaL_checkstring(L, 1)));
			int callbackRID = Luau.lua_ref(L, 2);
			int errorCallbackRID = Luau.lua_ref(L, 3);
			if (Bindings.OnlineFunctions.VStumpMothershipOfferDisplayId.IsNullOrEmpty() || Bindings.OnlineFunctions.CachedStore == null)
			{
				Debug.LogError("Need to fetch store before purchase");
				Luau.lua_unref(L, callbackRID);
				Bindings.OnlineFunctions.DispatchOnlineError(L, errorCallbackRID, null, "StoreFetchRequired", "You must fetch the store before attempting a purchase", "0", 0);
				return 0;
			}
			if (!Bindings.OnlineFunctions.CachedStore.ContainsKey(offerId))
			{
				Debug.LogError("Tried to purchase an offer not in the store cache");
				Luau.lua_unref(L, callbackRID);
				Bindings.OnlineFunctions.DispatchOnlineError(L, errorCallbackRID, null, "StoreOfferMismatch", "Tried to purchase an offer not in the store cache, try re-fetching the store and look at the script.", "0", 0);
				return 0;
			}
			if (Bindings.OnlineFunctions._consentInFlight || ConsentScreen.IsBusy)
			{
				Debug.LogError("Must close other consent ui before invoking a new consent UI");
				Luau.lua_unref(L, callbackRID);
				Bindings.OnlineFunctions.DispatchOnlineError(L, errorCallbackRID, null, "OtherOperationInProgress", "Only 1 consent operation is allowed at a time. Make sure that you're not spamming", "0", 0);
				return 0;
			}
			Bindings.OnlineFunctions._consentInFlight = true;
			Bindings.OnlineFunctions.CachedOffer offerToPurchase = Bindings.OnlineFunctions.CachedStore[offerId];
			List<ConsentScreen.ConsentCost> consentCosts = new List<ConsentScreen.ConsentCost>(offerToPurchase.Debits.Count);
			foreach (Bindings.OnlineFunctions.CachedOfferDelta cachedOfferDelta in offerToPurchase.Debits)
			{
				int num = 0;
				bool flag = false;
				if (Bindings.OnlineFunctions.CachedInventory != null)
				{
					foreach (Bindings.OnlineFunctions.CachedInventoryItem cachedInventoryItem in Bindings.OnlineFunctions.CachedInventory.Values)
					{
						if (cachedInventoryItem.Name == cachedOfferDelta.Name)
						{
							num = cachedInventoryItem.Quantity;
							flag = true;
							break;
						}
					}
				}
				consentCosts.Add(new ConsentScreen.ConsentCost
				{
					DisplayName = cachedOfferDelta.DisplayName,
					Amount = Mathf.Abs(cachedOfferDelta.Change),
					CurrentBalance = num,
					HasBalance = flag
				});
			}
			ConsentScreen.StartConsentFlow(offerToPurchase.DisplayName, consentCosts, delegate(bool Consented, Action<string> AsyncWorkComplete)
			{
				if (Consented)
				{
					MothershipClientApiUnity.PurchaseOffer(Bindings.OnlineFunctions.VStumpMothershipOfferDisplayId, offerId, offerToPurchase.DisplayIndex, delegate(MothershipPurchaseOfferResponse Response)
					{
						Bindings.OnlineFunctions._consentInFlight = false;
						Bindings.OnlineFunctions.CachedInventory = null;
						GeodeAtm.InvalidateGeodeBalance();
						AsyncWorkComplete("Purchase Completed!");
						try
						{
							Bindings.OnlineFunctions.PostGeodeSpendTelemetry(offerId, offerToPurchase, consentCosts, Response);
						}
						catch (Exception ex)
						{
							Debug.LogError(string.Format("[GeodeTelemetry] geode_spend failed to post: {0}", ex));
						}
						LuauScriptRunner luauScriptRunner2 = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
						if (luauScriptRunner2 == null)
						{
							return;
						}
						Luau.lua_unref(L, errorCallbackRID);
						Luau.lua_getref(L, callbackRID);
						if (Luau.lua_type(L, -1) == 7)
						{
							Luau.lua_createtable(L, 0, 0);
							int num2 = 0;
							foreach (KeyValuePair<string, MothershipEntitlementUpdate> keyValuePair in Response.Changes)
							{
								Bindings.MInventoryItem* ptr = Luau.lua_class_push<Bindings.MInventoryItem>(L);
								(ref ptr->InGameId).CopyFromTruncated<FixedString512Bytes>(keyValuePair.Value.in_game_id);
								ptr->Quantity = keyValuePair.Value.quantity;
								(ref ptr->Name).CopyFromTruncated<FixedString512Bytes>(keyValuePair.Value.name);
								(ref ptr->DisplayDescription).CopyFromTruncated<FixedString512Bytes>(keyValuePair.Value.display_description);
								(ref ptr->DisplayName).CopyFromTruncated<FixedString512Bytes>(keyValuePair.Value.display_name);
								(ref ptr->ID).CopyFromTruncated<FixedString512Bytes>(keyValuePair.Value.entitlement_id);
								Luau.lua_rawseti(L, -2, ++num2);
							}
							int num3 = Luau.lua_pcall(L, 1, 0, 0);
							if (LuauScriptRunner.ErrorCheck(L, num3))
							{
								luauScriptRunner2.ShouldTick = false;
								return;
							}
						}
						else
						{
							Luau.lua_pop(L, 1);
						}
						Luau.lua_unref(L, callbackRID);
					}, delegate(MothershipError Error, int StatusCode)
					{
						Bindings.OnlineFunctions._consentInFlight = false;
						Debug.LogError(string.Format("{0}: {1} {2} Http Status: {3} Offer: {4} Trace ID: {5} Session ID: {6}", new object[]
						{
							Error.Name,
							Error.Message,
							Error.MothershipErrorCode,
							StatusCode,
							offerId,
							Error.TraceId,
							MothershipClientApiUnity.SessionId
						}));
						AsyncWorkComplete("Purchase Failed: " + Error.MothershipErrorCode + ": " + Error.Message);
						LuauScriptRunner luauScriptRunner3 = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
						if (luauScriptRunner3 == null)
						{
							return;
						}
						Luau.lua_unref(L, callbackRID);
						Bindings.OnlineFunctions.DispatchOnlineError(L, errorCallbackRID, luauScriptRunner3, Error.Name, Error.Message, Error.MothershipErrorCode, StatusCode);
					});
					return;
				}
				Bindings.OnlineFunctions._consentInFlight = false;
				AsyncWorkComplete("");
				Debug.LogError("Consent Denied");
				LuauScriptRunner luauScriptRunner = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
				if (luauScriptRunner == null)
				{
					return;
				}
				Luau.lua_unref(L, callbackRID);
				Bindings.OnlineFunctions.DispatchOnlineError(L, errorCallbackRID, luauScriptRunner, "ConsentDenied", "The player did not consent to this purchase. They can re-open the UI and try again.", "0", 0);
			});
			return 0;
		}

		[MonoPInvokeCallback(typeof(lua_CFunction))]
		public unsafe static int TryConsume(lua_State* L)
		{
			if (Luau.lua_type(L, 1) != 5)
			{
				Luau.luaL_errorL(L, "tryConsume expects a string entitlement id first parameter", Array.Empty<string>());
				return 0;
			}
			if (Luau.lua_type(L, 2) != 7)
			{
				Luau.luaL_errorL(L, "tryConsume expects a callback function second parameter", Array.Empty<string>());
				return 0;
			}
			if (Luau.lua_type(L, 3) != 7)
			{
				Luau.luaL_errorL(L, "tryConsume expects an error callback function third parameter", Array.Empty<string>());
				return 0;
			}
			string entitlementId = Marshal.PtrToStringAnsi((IntPtr)((void*)Luau.luaL_checkstring(L, 1)));
			int callbackRID = Luau.lua_ref(L, 2);
			int errorCallbackRID = Luau.lua_ref(L, 3);
			if (Bindings.OnlineFunctions.CachedInventory == null || !Bindings.OnlineFunctions.CachedInventory.ContainsKey(entitlementId) || Bindings.OnlineFunctions.CachedInventory[entitlementId].Quantity < 1)
			{
				Debug.LogError("Need to fetch inventory before consumption, and this player must have this entitlement in their inventory");
				Luau.lua_unref(L, callbackRID);
				Bindings.OnlineFunctions.DispatchOnlineError(L, errorCallbackRID, null, "InventoryFetchRequired", "Need to fetch inventory before consumption, and this player must have this entitlement in their inventory", "0", 0);
				return 0;
			}
			MothershipClientApiUnity.ConsumeConsumable(entitlementId, delegate(MothershipConsumeConsumableResponse Response)
			{
				LuauScriptRunner luauScriptRunner = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
				if (luauScriptRunner == null)
				{
					return;
				}
				Luau.lua_unref(L, errorCallbackRID);
				Luau.lua_getref(L, callbackRID);
				if (Luau.lua_type(L, -1) == 7)
				{
					Bindings.MInventoryItem* ptr = Luau.lua_class_push<Bindings.MInventoryItem>(L);
					(ref ptr->InGameId).CopyFromTruncated<FixedString512Bytes>(Response.Entitlement.inGameId);
					ptr->Quantity = Response.NewQuantity;
					(ref ptr->Name).CopyFromTruncated<FixedString512Bytes>(Response.Entitlement.name);
					(ref ptr->DisplayDescription).CopyFromTruncated<FixedString512Bytes>(Response.Entitlement.display_description);
					(ref ptr->DisplayName).CopyFromTruncated<FixedString512Bytes>(Response.Entitlement.display_name);
					(ref ptr->ID).CopyFromTruncated<FixedString512Bytes>(Response.Entitlement.entitlementId);
					if (Bindings.OnlineFunctions.CachedInventory != null && Bindings.OnlineFunctions.CachedInventory.ContainsKey(entitlementId))
					{
						Bindings.OnlineFunctions.CachedInventory[entitlementId].Quantity--;
					}
					int num = Luau.lua_pcall(L, 1, 0, 0);
					if (LuauScriptRunner.ErrorCheck(L, num))
					{
						luauScriptRunner.ShouldTick = false;
						return;
					}
				}
				else
				{
					Luau.lua_pop(L, 1);
				}
				Luau.lua_unref(L, callbackRID);
			}, delegate(MothershipError Error, int StatusCode)
			{
				Debug.LogError(string.Concat(new string[] { Error.Name, ": ", Error.Message, " ", Error.MothershipErrorCode }));
				LuauScriptRunner luauScriptRunner2 = Bindings.OnlineFunctions.FindAliveScriptRunner(L);
				if (luauScriptRunner2 == null)
				{
					return;
				}
				Luau.lua_unref(L, callbackRID);
				Bindings.OnlineFunctions.DispatchOnlineError(L, errorCallbackRID, luauScriptRunner2, Error.Name, Error.Message, Error.MothershipErrorCode, StatusCode);
			});
			return 0;
		}

		private static bool RateLimitBackendFunction(Func<bool> Action, string Key)
		{
			if (!CustomMapLoader.LoadedMapModId.IsValid())
			{
				Debug.LogError("Tried to call an online function with an invalid map id");
				return false;
			}
			if (CustomMapLoader.LoadedMapModId._id == 9999999999L)
			{
				Debug.LogError("Tried to call an online function with a map id that indicates this map is sideloaded or otherwise local");
				return false;
			}
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			Bindings.OnlineFunctions.BackendCallState backendCallState;
			if (Bindings.OnlineFunctions.BackendCallStates.TryGetValue(Key, out backendCallState))
			{
				if (backendCallState.InFlight && realtimeSinceStartup - backendCallState.LastCallTime < 30f)
				{
					return false;
				}
				if (realtimeSinceStartup - backendCallState.LastCallTime < 5f)
				{
					return false;
				}
			}
			bool flag = Action();
			if (flag)
			{
				Bindings.OnlineFunctions.BackendCallStates[Key] = new Bindings.OnlineFunctions.BackendCallState
				{
					InFlight = flag,
					LastCallTime = realtimeSinceStartup
				};
			}
			return flag;
		}

		private static void ClearBackendFunctionInFlight(string Key)
		{
			Bindings.OnlineFunctions.BackendCallState backendCallState;
			if (Bindings.OnlineFunctions.BackendCallStates.TryGetValue(Key, out backendCallState))
			{
				backendCallState.InFlight = false;
				Bindings.OnlineFunctions.BackendCallStates[Key] = backendCallState;
			}
		}

		private static Dictionary<string, Bindings.OnlineFunctions.CachedInventoryItem> CachedInventory = null;

		private static string VStumpMothershipOfferDisplayId = "";

		private static Dictionary<string, Bindings.OnlineFunctions.CachedOffer> CachedStore = null;

		private static bool _consentInFlight = false;

		private const string GeodeCurrencyId = "geodes";

		private const float BackendFunctionCooldownSeconds = 5f;

		private const float BackendFunctionInFlightTimeoutSeconds = 30f;

		private static readonly Dictionary<string, Bindings.OnlineFunctions.BackendCallState> BackendCallStates = new Dictionary<string, Bindings.OnlineFunctions.BackendCallState>();

		private class CachedInventoryItem
		{
			public string Name;

			public int Quantity;

			public string InGameId;

			public string DisplayName;

			public string DisplayDescription;

			public string ID;
		}

		private struct CachedOfferDelta
		{
			public string Name;

			public string InGameId;

			public int Change;

			public string DisplayName;

			public string DisplayDescription;
		}

		private class CachedOffer
		{
			public string OfferId;

			public int DisplayIndex;

			public bool PurchaseAllowed;

			public string DisplayName;

			public string DisplayDescription;

			public List<Bindings.OnlineFunctions.CachedOfferDelta> Credits = new List<Bindings.OnlineFunctions.CachedOfferDelta>();

			public List<Bindings.OnlineFunctions.CachedOfferDelta> Debits = new List<Bindings.OnlineFunctions.CachedOfferDelta>();
		}

		private struct BackendCallState
		{
			public bool InFlight;

			public float LastCallTime;
		}
	}
}
