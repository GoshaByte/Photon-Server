using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Cysharp.Text;
using GorillaExtensions;
using GorillaLocomotion;
using GorillaNetworking;
using GorillaNetworking.Store;
using GorillaTag;
using GorillaTag.CosmeticSystem;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class CosmeticsV2Spawner_Dirty : IDelayedExecListener
{
	public static bool isPrepared { get; private set; }

	void IDelayedExecListener.OnDelayedAction(int contextId)
	{
		if (contextId == -Mathf.Abs("_Step5_InitializeVRRigsAndCosmeticsControllerFinalize".GetHashCode()))
		{
			CosmeticsV2Spawner_Dirty._Step5_InitializeVRRigsAndCosmeticsControllerFinalize();
		}
	}

	public static void PrepareLoadOpInfos()
	{
		if (CosmeticsV2Spawner_Dirty.isPrepared)
		{
			return;
		}
		if (ApplicationQuittingState.IsQuitting)
		{
			return;
		}
		if (CosmeticsV2Spawner_Dirty._instance == null)
		{
			CosmeticsV2Spawner_Dirty._instance = new CosmeticsV2Spawner_Dirty();
		}
		CosmeticsV2Spawner_Dirty.k_stopwatch.Restart();
		CosmeticsV2Spawner_Dirty.g_gorillaPlayer = Object.FindAnyObjectByType<GTPlayer>();
		foreach (SnowballMaker snowballMaker in CosmeticsV2Spawner_Dirty.g_gorillaPlayer.GetComponentsInChildren<SnowballMaker>(true))
		{
			if (snowballMaker.isLeftHand)
			{
				CosmeticsV2Spawner_Dirty._gSnowballMakerLeft = snowballMaker;
			}
			else
			{
				CosmeticsV2Spawner_Dirty._gSnowballMakerRight = snowballMaker;
			}
		}
		if (!CosmeticsController.hasInstance)
		{
			Debug.LogError("(Should never happen) Cannot instantiate prefabs before cosmetics controller instance is available.");
			return;
		}
		if (!CosmeticsController.instance.v2_allCosmeticsInfoAssetRef.IsValid())
		{
			Debug.LogError("(Should never happen) Cannot load prefabs before v2_allCosmeticsInfoAssetRef is loaded.");
			return;
		}
		AllCosmeticsArraySO allCosmeticsArraySO = CosmeticsController.instance.v2_allCosmeticsInfoAssetRef.Asset as AllCosmeticsArraySO;
		if (allCosmeticsArraySO == null)
		{
			Debug.LogError("(Should never happen) v2_allCosmeticsInfoAssetRef is valid but null.");
			return;
		}
		Transform[] array;
		string text;
		if (!GTHardCodedBones.TryGetBoneXforms(VRRig.LocalRig, out array, out text))
		{
			Debug.LogError("CosmeticsV2Spawner_Dirty: Error getting bone Transforms from local VRRig: " + text, VRRig.LocalRig);
			return;
		}
		CosmeticsV2Spawner_Dirty._gVRRigDatas.Add(new CosmeticsV2Spawner_Dirty.VRRigData(VRRig.LocalRig, array));
		CosmeticsV2Spawner_Dirty._gVRRigDatasIndexByRig[VRRig.LocalRig] = 0;
		foreach (VRRig vrrig in VRRigCache.Instance.GetAllRigs())
		{
			Transform[] array2;
			if (!GTHardCodedBones.TryGetBoneXforms(vrrig, out array2, out text))
			{
				Debug.LogError("CosmeticsV2Spawner_Dirty: Error getting bone Transforms from cached VRRig: " + text, VRRig.LocalRig);
				return;
			}
			CosmeticsV2Spawner_Dirty._gVRRigDatasIndexByRig[vrrig] = CosmeticsV2Spawner_Dirty._gVRRigDatas.Count;
			CosmeticsV2Spawner_Dirty._gVRRigDatas.Add(new CosmeticsV2Spawner_Dirty.VRRigData(vrrig, array2));
		}
		CosmeticsV2Spawner_Dirty._gDeactivatedSpawnParent = GlobalDeactivatedSpawnRoot.GetOrCreate();
		GTDelayedExec.Add(CosmeticsV2Spawner_Dirty._instance, 2f, -100);
		CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringLeft = new Dictionary<int, string>();
		CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringRight = new Dictionary<int, string>();
		CosmeticsV2Spawner_Dirty.throwableIndexPlayfabIdStringLeft = new Dictionary<int, string>();
		CosmeticsV2Spawner_Dirty.throwableIndexPlayfabIdStringRight = new Dictionary<int, string>();
		CosmeticsV2Spawner_Dirty._g_cosmeticSOByID = new Dictionary<string, CosmeticSO>(allCosmeticsArraySO.sturdyAssetRefs.Length);
		CosmeticsV2Spawner_Dirty._g_recordsByRig = new Dictionary<string, CosmeticsV2Spawner_Dirty.CosmeticRecord>[20];
		CosmeticsV2Spawner_Dirty._g_releaseWhenLoaded = new bool[20];
		foreach (GTDirectAssetRef<CosmeticSO> gtdirectAssetRef in allCosmeticsArraySO.sturdyAssetRefs)
		{
			CosmeticSO obj = gtdirectAssetRef.obj;
			CosmeticsV2Spawner_Dirty._g_cosmeticSOByID.TryAdd(obj.info.playFabID, obj);
			CosmeticsV2Spawner_Dirty._g_loadOpInfosScratch.Clear();
			CosmeticsV2Spawner_Dirty._GetLoadOpInfos(obj, true, true, CosmeticsV2Spawner_Dirty._g_loadOpInfosScratch);
			if (obj.info.isThrowable)
			{
				foreach (CosmeticsV2Spawner_Dirty.LoadOpInfo loadOpInfo in CosmeticsV2Spawner_Dirty._g_loadOpInfosScratch)
				{
					CosmeticsV2Spawner_Dirty._RegisterThrowableIndices(loadOpInfo);
				}
			}
		}
		CosmeticsV2Spawner_Dirty._g_loadOpInfosScratch.Clear();
		CosmeticsV2Spawner_Dirty._Step4_PopulateAllArrays();
	}

	private static void _GetLoadOpInfos(CosmeticSO cosmeticSO, bool includeLocalRigParts, bool logMissingParts, List<CosmeticsV2Spawner_Dirty.LoadOpInfo> outLoadOpInfos)
	{
		CosmeticInfoV2 info = cosmeticSO.info;
		if (info.hasHoldableParts)
		{
			CosmeticsV2Spawner_Dirty._AddPartLoadOpInfos(cosmeticSO, info.holdableParts, logMissingParts ? "wearable" : null, outLoadOpInfos);
		}
		if (info.hasFunctionalParts)
		{
			CosmeticsV2Spawner_Dirty._AddPartLoadOpInfos(cosmeticSO, info.functionalParts, logMissingParts ? "functional" : null, outLoadOpInfos);
		}
		if (!includeLocalRigParts)
		{
			return;
		}
		if (info.hasFirstPersonViewParts)
		{
			CosmeticsV2Spawner_Dirty._AddPartLoadOpInfos(cosmeticSO, info.firstPersonViewParts, logMissingParts ? "first person" : null, outLoadOpInfos);
		}
		if (info.hasLocalRigParts)
		{
			CosmeticsV2Spawner_Dirty._AddPartLoadOpInfos(cosmeticSO, info.localRigParts, logMissingParts ? "local rig" : null, outLoadOpInfos);
		}
	}

	private static void _AddPartLoadOpInfos(CosmeticSO cosmeticSO, CosmeticPart[] parts, string logMissingPartsKind, List<CosmeticsV2Spawner_Dirty.LoadOpInfo> outLoadOpInfos)
	{
		for (int i = 0; i < parts.Length; i++)
		{
			CosmeticPart cosmeticPart = parts[i];
			if (!cosmeticPart.prefabAssetRef.RuntimeKeyIsValid())
			{
				if (logMissingPartsKind != null)
				{
					GTDev.LogError<string>(string.Concat(new string[]
					{
						"Cosmetic ",
						cosmeticSO.info.displayName,
						" has missing object reference in ",
						logMissingPartsKind,
						" parts, skipping load"
					}), null);
				}
			}
			else
			{
				for (int j = 0; j < cosmeticPart.attachAnchors.Length; j++)
				{
					outLoadOpInfos.Add(new CosmeticsV2Spawner_Dirty.LoadOpInfo(cosmeticPart.attachAnchors[j], cosmeticPart, i, cosmeticSO));
					if (cosmeticPart.partType == ECosmeticPartType.Holdable)
					{
						break;
					}
				}
			}
		}
	}

	private static void _RegisterThrowableIndices(CosmeticsV2Spawner_Dirty.LoadOpInfo loadOpInfo)
	{
		readonly ref CosmeticInfoV2 cosmeticInfoV = ref loadOpInfo.cosmeticInfoV2;
		if (GTHardCodedBones.GetHandednessFromBone(loadOpInfo.attachInfo.parentBone) == EHandedness.Right)
		{
			for (int i = 0; i < cosmeticInfoV.throwableMaterialGrabIndices.Length; i++)
			{
				int num = cosmeticInfoV.throwableMaterialGrabIndices[i];
				if (!CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringRight.ContainsKey(num))
				{
					CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringRight[num] = cosmeticInfoV.playFabID;
				}
			}
			CosmeticsV2Spawner_Dirty.throwableIndexPlayfabIdStringRight.TryAdd(cosmeticInfoV.throwableIndex, cosmeticInfoV.playFabID);
			return;
		}
		for (int j = 0; j < cosmeticInfoV.throwableMaterialGrabIndices.Length; j++)
		{
			int num2 = cosmeticInfoV.throwableMaterialGrabIndices[j];
			if (!CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringLeft.ContainsKey(num2))
			{
				CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringLeft[num2] = cosmeticInfoV.playFabID;
			}
		}
		CosmeticsV2Spawner_Dirty.throwableIndexPlayfabIdStringLeft.TryAdd(cosmeticInfoV.throwableIndex, cosmeticInfoV.playFabID);
	}

	public static bool GetPlayfabIdFromThrowableIndex(bool isLeft, int throwableIndex, out string playfabId)
	{
		if (CosmeticsV2Spawner_Dirty.throwableIndexPlayfabIdStringLeft == null || CosmeticsV2Spawner_Dirty.throwableIndexPlayfabIdStringRight == null)
		{
			playfabId = "null";
			return false;
		}
		if (isLeft && CosmeticsV2Spawner_Dirty.throwableIndexPlayfabIdStringLeft.TryGetValue(throwableIndex, out playfabId))
		{
			return true;
		}
		if (!isLeft && CosmeticsV2Spawner_Dirty.throwableIndexPlayfabIdStringRight.TryGetValue(throwableIndex, out playfabId))
		{
			return true;
		}
		playfabId = "null";
		return false;
	}

	public static bool GetThrowableIDFromMaterialIndex(bool isLeft, int matIndex, out string throwableId)
	{
		if (CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringLeft == null || CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringRight == null)
		{
			throwableId = "null";
			return false;
		}
		if (isLeft && CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringLeft.TryGetValue(matIndex, out throwableId))
		{
			return true;
		}
		if (!isLeft && CosmeticsV2Spawner_Dirty.materialIndexToSnowballThrowablePlayfabIdStringRight.TryGetValue(matIndex, out throwableId))
		{
			return true;
		}
		throwableId = "null";
		return false;
	}

	public static void ProcessLoadOpInfos(VRRig rig, string playfabId, CosmeticItemRegistry registry)
	{
		if (ApplicationQuittingState.IsQuitting || CosmeticsV2Spawner_Dirty._g_recordsByRig == null)
		{
			return;
		}
		int num;
		if (!CosmeticsV2Spawner_Dirty._gVRRigDatasIndexByRig.TryGetValue(rig, out num))
		{
			return;
		}
		if (rig.gameObject.activeInHierarchy)
		{
			CosmeticsV2Spawner_Dirty._g_releaseWhenLoaded[num] = false;
		}
		Dictionary<string, CosmeticsV2Spawner_Dirty.CosmeticRecord>[] g_recordsByRig = CosmeticsV2Spawner_Dirty._g_recordsByRig;
		int num2 = num;
		Dictionary<string, CosmeticsV2Spawner_Dirty.CosmeticRecord> dictionary;
		if ((dictionary = g_recordsByRig[num2]) == null)
		{
			dictionary = (g_recordsByRig[num2] = new Dictionary<string, CosmeticsV2Spawner_Dirty.CosmeticRecord>());
		}
		Dictionary<string, CosmeticsV2Spawner_Dirty.CosmeticRecord> dictionary2 = dictionary;
		if (dictionary2.ContainsKey(playfabId))
		{
			return;
		}
		CosmeticsV2Spawner_Dirty.CosmeticRecord cosmeticRecord = new CosmeticsV2Spawner_Dirty.CosmeticRecord
		{
			playFabId = playfabId,
			rigIndex = num,
			rig = rig,
			registry = registry,
			state = CosmeticsV2Spawner_Dirty.ERecordState.Loading,
			pinned = (playfabId == "Slingshot")
		};
		dictionary2.Add(playfabId, cosmeticRecord);
		CosmeticSO cosmeticSO;
		if (!CosmeticsV2Spawner_Dirty._g_cosmeticSOByID.TryGetValue(playfabId, out cosmeticSO))
		{
			cosmeticRecord.state = CosmeticsV2Spawner_Dirty.ERecordState.Loaded;
			return;
		}
		CosmeticsV2Spawner_Dirty._g_loadOpInfosScratch.Clear();
		CosmeticsV2Spawner_Dirty._GetLoadOpInfos(cosmeticSO, num == 0, false, CosmeticsV2Spawner_Dirty._g_loadOpInfosScratch);
		foreach (CosmeticsV2Spawner_Dirty.LoadOpInfo loadOpInfo in CosmeticsV2Spawner_Dirty._g_loadOpInfosScratch)
		{
			cosmeticRecord.parts.Add(new CosmeticsV2Spawner_Dirty.SpawnedPart
			{
				info = loadOpInfo,
				owner = cosmeticRecord
			});
		}
		CosmeticsV2Spawner_Dirty._g_loadOpInfosScratch.Clear();
		if (cosmeticRecord.parts.Count == 0)
		{
			cosmeticRecord.state = CosmeticsV2Spawner_Dirty.ERecordState.Loaded;
			return;
		}
		cosmeticRecord.pending = cosmeticRecord.parts.Count;
		int i = 0;
		while (i < cosmeticRecord.parts.Count)
		{
			CosmeticsV2Spawner_Dirty.SpawnedPart spawnedPart = cosmeticRecord.parts[i];
			try
			{
				spawnedPart.handle = spawnedPart.info.part.prefabAssetRef.InstantiateAsync(CosmeticsV2Spawner_Dirty._gDeactivatedSpawnParent, false);
			}
			catch (InvalidKeyException ex)
			{
				Debug.LogError("CosmeticsV2Spawner_Dirty: Missing Addressable for " + string.Format("\"{0}\" part index {1}. Skipping. {2}", spawnedPart.info.cosmeticInfoV2.displayName, spawnedPart.info.partIndex, ex.Message));
				spawnedPart.failed = true;
				cosmeticRecord.pending--;
				goto IL_0278;
			}
			catch (ArgumentException ex2)
			{
				Debug.LogError("CosmeticsV2Spawner_Dirty: Invalid Addressable key/config for " + string.Format("\"{0}\" part index {1}. Skipping. {2}", spawnedPart.info.cosmeticInfoV2.displayName, spawnedPart.info.partIndex, ex2.Message));
				spawnedPart.failed = true;
				cosmeticRecord.pending--;
				goto IL_0278;
			}
			goto IL_024D;
			IL_0278:
			i++;
			continue;
			IL_024D:
			CosmeticsV2Spawner_Dirty._g_partByHandle[spawnedPart.handle] = spawnedPart;
			spawnedPart.handle.Completed += CosmeticsV2Spawner_Dirty._Step3_HandleLoadOpCompleted;
			goto IL_0278;
		}
		if (cosmeticRecord.pending == 0)
		{
			CosmeticsV2Spawner_Dirty._FinalizeRecord(cosmeticRecord);
		}
	}

	private static void _Step3_HandleLoadOpCompleted(AsyncOperationHandle<GameObject> loadOp)
	{
		if (ApplicationQuittingState.IsQuitting)
		{
			return;
		}
		CosmeticsV2Spawner_Dirty.SpawnedPart spawnedPart;
		if (!CosmeticsV2Spawner_Dirty._g_partByHandle.TryGetValue(loadOp, out spawnedPart))
		{
			return;
		}
		CosmeticsV2Spawner_Dirty._g_loadOpsCountCompleted++;
		if (loadOp.Status != AsyncOperationStatus.Succeeded)
		{
			Debug.LogWarning("CosmeticsV2Spawner_Dirty: Failed to load part " + string.Format("\"{0}\" (key: {1}). Skipping.", spawnedPart.info.cosmeticInfoV2.displayName, spawnedPart.info.part.prefabAssetRef.RuntimeKey));
			spawnedPart.failed = true;
			CosmeticsV2Spawner_Dirty._g_partByHandle.Remove(loadOp);
			if (loadOp.IsValid())
			{
				Addressables.Release<GameObject>(loadOp);
			}
		}
		else
		{
			try
			{
				CosmeticsV2Spawner_Dirty._AttachPart(spawnedPart, loadOp.Result);
			}
			catch (Exception ex)
			{
				Debug.LogException(ex);
			}
		}
		CosmeticsV2Spawner_Dirty.CosmeticRecord owner = spawnedPart.owner;
		int num = owner.pending - 1;
		owner.pending = num;
		if (num == 0)
		{
			CosmeticsV2Spawner_Dirty._FinalizeRecord(spawnedPart.owner);
		}
	}

	private static void _AttachPart(CosmeticsV2Spawner_Dirty.SpawnedPart part, GameObject resultGObj)
	{
		CosmeticsV2Spawner_Dirty.LoadOpInfo info = part.info;
		ECosmeticSelectSide ecosmeticSelectSide = info.attachInfo.selectSide;
		string text = info.cosmeticInfoV2.playFabID;
		if (ecosmeticSelectSide != ECosmeticSelectSide.Both)
		{
			string playFabID = info.cosmeticInfoV2.playFabID;
			string text2;
			if (ecosmeticSelectSide != ECosmeticSelectSide.Left)
			{
				if (ecosmeticSelectSide != ECosmeticSelectSide.Right)
				{
					text2 = "";
				}
				else
				{
					text2 = " RIGHT.";
				}
			}
			else
			{
				text2 = " LEFT.";
			}
			text = ZString.Concat<string, string>(playFabID, text2);
		}
		part.root = resultGObj;
		resultGObj.SetActive(false);
		Transform transform = resultGObj.transform;
		Transform transform2 = transform;
		CosmeticPart[] holdableParts = info.cosmeticInfoV2.holdableParts;
		if (holdableParts != null && holdableParts.Length > 0)
		{
			TransferrableObject componentInChildren = resultGObj.GetComponentInChildren<TransferrableObject>(true);
			if (componentInChildren && componentInChildren.gameObject != resultGObj)
			{
				transform2 = componentInChildren.transform;
				transform2.gameObject.SetActive(false);
				resultGObj.SetActive(true);
			}
		}
		if (info.cosmeticInfoV2.isThrowable)
		{
			SnowballThrowable componentInChildren2 = resultGObj.GetComponentInChildren<SnowballThrowable>(true);
			if (componentInChildren2 && componentInChildren2.gameObject != resultGObj)
			{
				transform2 = componentInChildren2.transform;
				transform2.gameObject.SetActive(false);
				resultGObj.SetActive(true);
			}
		}
		transform2.name = text;
		part.inner = transform2.gameObject;
		CosmeticsV2Spawner_Dirty.VRRigData vrrigData = CosmeticsV2Spawner_Dirty._gVRRigDatas[part.owner.rigIndex];
		if (info.cosmeticInfoV2.category != CosmeticsController.CosmeticCategory.Collectable)
		{
			Transform transform3;
			switch (info.part.partType)
			{
			case ECosmeticPartType.Holdable:
				transform3 = ((info.attachInfo.parentBone != GTHardCodedBones.EBone.body_AnchorFront_StowSlot) ? vrrigData.parentOfDeactivatedHoldables : vrrigData.boneXforms[(int)info.attachInfo.parentBone]);
				goto IL_0224;
			case ECosmeticPartType.Functional:
				transform3 = vrrigData.boneXforms[(int)info.attachInfo.parentBone];
				goto IL_0224;
			case ECosmeticPartType.FirstPerson:
				transform3 = CosmeticsV2Spawner_Dirty.g_gorillaPlayer.CosmeticsHeadTarget;
				goto IL_0224;
			case ECosmeticPartType.LocalRig:
				transform3 = vrrigData.boneXforms[(int)info.attachInfo.parentBone];
				goto IL_0224;
			}
			throw new ArgumentOutOfRangeException("partType", "unhandled part type.");
			IL_0224:
			Transform transform4 = transform3;
			if (transform4)
			{
				transform.SetParent(transform4, false);
				transform.localPosition = info.attachInfo.offset.pos;
				Transform transform5 = transform;
				XformOffset offset = info.attachInfo.offset;
				transform5.localRotation = offset.rot;
				transform.localScale = info.attachInfo.offset.scale;
			}
			else
			{
				Debug.LogError(string.Concat(new string[]
				{
					string.Format("Bone transform not found for cosmetic part type {0}. Cosmetic: ", info.part.partType),
					"\"",
					info.cosmeticInfoV2.displayName,
					"\",",
					string.Format("part: \"{0}\"", info.part.prefabAssetRef.RuntimeKey)
				}));
			}
		}
		switch (info.part.partType)
		{
		case ECosmeticPartType.Holdable:
		{
			vrrigData.vrRig_cosmetics.Add(transform2.gameObject);
			HoldableObject componentInChildren3 = resultGObj.GetComponentInChildren<HoldableObject>(true);
			SnowballThrowable snowballThrowable = componentInChildren3 as SnowballThrowable;
			if (snowballThrowable != null)
			{
				part.throwable = snowballThrowable;
				part.throwableHand = CosmeticsV2Spawner_Dirty.AddPartToThrowableLists(info, part.owner.rigIndex, snowballThrowable);
				goto IL_05C7;
			}
			TransferrableObject transferrableObject = componentInChildren3 as TransferrableObject;
			if (transferrableObject == null)
			{
				if (componentInChildren3 != null)
				{
					throw new Exception("Encountered unexpected HoldableObject derived type on cosmetic part: \"" + info.cosmeticInfoV2.displayName + "\"");
				}
				goto IL_05C7;
			}
			else
			{
				part.transferrable = transferrableObject;
				string text3 = info.cosmeticInfoV2.playFabID;
				int[] array;
				if (CosmeticsLegacyV1Info.TryGetBodyDockAllObjectsIndexes(text3, out array))
				{
					if (info.partIndex < array.Length && info.partIndex >= 0)
					{
						transferrableObject.myIndex = array[info.partIndex];
					}
				}
				else if (text3.Length >= 5 && text3[0] == 'L')
				{
					if (text3[1] != 'M')
					{
						throw new Exception("(this should never happen) A TransferrableObject cosmetic added sometime after 2024-06 does not use the expected PlayFabID format where the string starts with \"LM\" and ends with \".\". Path: " + transform2.GetPathQ());
					}
					string text4 = text3;
					text3 = ((text4[text4.Length - 1] == '.') ? text3 : (text3 + "."));
					int num = 224;
					transferrableObject.myIndex = num + CosmeticIDUtils.PlayFabIdToIndexInCategory(text3);
				}
				else
				{
					transferrableObject.myIndex = -2;
					if (!(text3 == "STICKABLE TARGET"))
					{
						Debug.LogError(string.Concat(new string[]
						{
							"Cosmetic \"",
							info.cosmeticInfoV2.displayName,
							"\" cannot derive `TransferrableObject.myIndex` from playFabId \"",
							text3,
							"\" and so will not be included in `BodyDockPositions.allObjects` array."
						}));
					}
				}
				ProjectileWeapon projectileWeapon = transferrableObject as ProjectileWeapon;
				if (projectileWeapon != null && info.cosmeticInfoV2.playFabID == "Slingshot")
				{
					vrrigData.vrRig.projectileWeapon = projectileWeapon;
				}
				if (transferrableObject.myIndex <= 0 || transferrableObject.myIndex >= vrrigData.bdPositions_allObjects_length)
				{
					goto IL_05C7;
				}
				vrrigData.bdPositionsComp._allObjects[transferrableObject.myIndex] = transferrableObject;
				part.allObjectsIndex = transferrableObject.myIndex;
				if (!vrrigData.vrRig.isOfflineVRRig)
				{
					vrrigData.bdPositionsComp.RefreshTransferrableItems();
					goto IL_05C7;
				}
				goto IL_05C7;
			}
			break;
		}
		case ECosmeticPartType.Functional:
			vrrigData.vrRig_cosmetics.Add(transform2.gameObject);
			goto IL_05C7;
		case ECosmeticPartType.FirstPerson:
		case ECosmeticPartType.LocalRig:
			vrrigData.vrRig_override.Add(transform2.gameObject);
			goto IL_05C7;
		}
		throw new ArgumentOutOfRangeException("Unexpected ECosmeticPartType value encountered: " + string.Format("{0}, ", info.part.partType) + string.Format("int: {0}.", (int)info.part.partType));
		IL_05C7:
		CosmeticsV2Spawner_Dirty._gVRRigDatas[part.owner.rigIndex] = vrrigData;
		CosmeticRefRegistry cosmeticReferences = vrrigData.vrRig.cosmeticReferences;
		CosmeticRefTarget[] componentsInChildren = resultGObj.GetComponentsInChildren<CosmeticRefTarget>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			cosmeticReferences.Register(componentsInChildren[i].id, componentsInChildren[i].gameObject);
			part.refTargets.Add(componentsInChildren[i]);
		}
	}

	private static void _FinalizeRecord(CosmeticsV2Spawner_Dirty.CosmeticRecord record)
	{
		if (record.state != CosmeticsV2Spawner_Dirty.ERecordState.Loading)
		{
			return;
		}
		record.state = CosmeticsV2Spawner_Dirty.ERecordState.Loaded;
		CosmeticItemRegistry registry = record.registry;
		for (int i = 0; i < 2; i++)
		{
			bool flag = i == 0;
			foreach (CosmeticsV2Spawner_Dirty.SpawnedPart spawnedPart in record.parts)
			{
				if (!(spawnedPart.inner == null) && spawnedPart.IsOverride == flag)
				{
					try
					{
						registry.InitializeCosmetic(spawnedPart.inner, flag);
					}
					catch (Exception ex)
					{
						Debug.LogError(string.Concat(new string[]
						{
							"CosmeticsV2Spawner_Dirty._FinalizeRecord: InitializeCosmetic",
							flag ? " (override)" : "",
							" threw for \"",
							spawnedPart.inner.name,
							"\" on rig \"",
							(registry.Rig != null) ? registry.Rig.name : "<null rig>",
							"\". Skipping this part so the rest still initialize. Exception follows:"
						}), spawnedPart.inner);
						Debug.LogException(ex, spawnedPart.inner);
					}
				}
			}
		}
		foreach (CosmeticsV2Spawner_Dirty.SpawnedPart spawnedPart2 in record.parts)
		{
			if (!(spawnedPart2.inner == null))
			{
				ISpawnable[] componentsInChildren = spawnedPart2.inner.GetComponentsInChildren<ISpawnable>(true);
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					if (!componentsInChildren[j].IsSpawned)
					{
						try
						{
							componentsInChildren[j].IsSpawned = true;
							componentsInChildren[j].CosmeticSelectedSide = spawnedPart2.info.attachInfo.selectSide;
							componentsInChildren[j].OnSpawn(registry.Rig);
						}
						catch (Exception ex2)
						{
							Debug.LogException(ex2);
						}
					}
				}
			}
		}
		if (CosmeticsV2Spawner_Dirty._g_releaseWhenLoaded[record.rigIndex] && !record.rig.gameObject.activeInHierarchy)
		{
			CosmeticsV2Spawner_Dirty._Release(record);
			return;
		}
		registry.RefreshRig();
		if (registry.Rig != null && registry.Rig.myBodyDockPositions != null)
		{
			registry.Rig.myBodyDockPositions.RefreshTransferrableItems();
		}
	}

	public static void OnLocalPlayerLeftRoom()
	{
		if (CosmeticsV2Spawner_Dirty._g_recordsByRig == null)
		{
			return;
		}
		CosmeticsV2Spawner_Dirty._g_releaseScratch.Clear();
		for (int i = 1; i < CosmeticsV2Spawner_Dirty._g_recordsByRig.Length; i++)
		{
			CosmeticsV2Spawner_Dirty._g_releaseWhenLoaded[i] = true;
			Dictionary<string, CosmeticsV2Spawner_Dirty.CosmeticRecord> dictionary = CosmeticsV2Spawner_Dirty._g_recordsByRig[i];
			if (dictionary != null)
			{
				foreach (CosmeticsV2Spawner_Dirty.CosmeticRecord cosmeticRecord in dictionary.Values)
				{
					if (cosmeticRecord.state == CosmeticsV2Spawner_Dirty.ERecordState.Loaded && !cosmeticRecord.pinned)
					{
						CosmeticsV2Spawner_Dirty._g_releaseScratch.Add(cosmeticRecord);
					}
				}
			}
		}
		for (int j = 0; j < CosmeticsV2Spawner_Dirty._g_releaseScratch.Count; j++)
		{
			try
			{
				CosmeticsV2Spawner_Dirty._Release(CosmeticsV2Spawner_Dirty._g_releaseScratch[j]);
			}
			catch (Exception ex)
			{
				Debug.LogException(ex);
			}
		}
		CosmeticsV2Spawner_Dirty._g_releaseScratch.Clear();
	}

	private static void _Release(CosmeticsV2Spawner_Dirty.CosmeticRecord record)
	{
		if (record.state != CosmeticsV2Spawner_Dirty.ERecordState.Loaded || record.pinned)
		{
			return;
		}
		record.state = CosmeticsV2Spawner_Dirty.ERecordState.Releasing;
		CosmeticsV2Spawner_Dirty.VRRigData vrrigData = CosmeticsV2Spawner_Dirty._gVRRigDatas[record.rigIndex];
		foreach (CosmeticsV2Spawner_Dirty.SpawnedPart spawnedPart in record.parts)
		{
			if (!(spawnedPart.inner == null))
			{
				ISpawnable[] componentsInChildren = spawnedPart.inner.GetComponentsInChildren<ISpawnable>(true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					if (componentsInChildren[i].IsSpawned)
					{
						try
						{
							componentsInChildren[i].IsSpawned = false;
							componentsInChildren[i].OnDespawn();
						}
						catch (Exception ex)
						{
							Debug.LogException(ex);
						}
					}
				}
			}
		}
		record.registry.ReleaseCosmetic(record.playFabId, record.parts.ConvertAll<GameObject>((CosmeticsV2Spawner_Dirty.SpawnedPart p) => p.inner));
		foreach (CosmeticsV2Spawner_Dirty.SpawnedPart spawnedPart2 in record.parts)
		{
			if (spawnedPart2.inner != null)
			{
				vrrigData.vrRig_cosmetics.Remove(spawnedPart2.inner);
				vrrigData.vrRig_override.Remove(spawnedPart2.inner);
			}
			if (spawnedPart2.allObjectsIndex >= 0 && spawnedPart2.allObjectsIndex < vrrigData.bdPositionsComp._allObjects.Length && vrrigData.bdPositionsComp._allObjects[spawnedPart2.allObjectsIndex] == spawnedPart2.transferrable)
			{
				vrrigData.bdPositionsComp._allObjects[spawnedPart2.allObjectsIndex] = null;
			}
			if (spawnedPart2.throwable != null)
			{
				CosmeticsV2Spawner_Dirty.RemovePartFromThrowableLists(vrrigData, spawnedPart2.throwable, spawnedPart2.throwableHand);
			}
			ProjectileWeapon projectileWeapon = spawnedPart2.transferrable as ProjectileWeapon;
			if (projectileWeapon != null && vrrigData.vrRig.projectileWeapon == projectileWeapon)
			{
				vrrigData.vrRig.projectileWeapon = CosmeticsV2Spawner_Dirty._FindRigSlingshot(record.rigIndex);
			}
			foreach (CosmeticRefTarget cosmeticRefTarget in spawnedPart2.refTargets)
			{
				if (cosmeticRefTarget != null)
				{
					vrrigData.vrRig.cosmeticReferences.Unregister(cosmeticRefTarget.id, cosmeticRefTarget.gameObject);
				}
			}
			if (spawnedPart2.inner != null && spawnedPart2.root != null && !spawnedPart2.inner.transform.IsChildOf(spawnedPart2.root.transform))
			{
				spawnedPart2.inner.transform.SetParent(spawnedPart2.root.transform, false);
			}
			if (!spawnedPart2.failed && spawnedPart2.handle.IsValid())
			{
				CosmeticsV2Spawner_Dirty._g_partByHandle.Remove(spawnedPart2.handle);
				Addressables.ReleaseInstance(spawnedPart2.handle);
			}
		}
		CosmeticsV2Spawner_Dirty._g_recordsByRig[record.rigIndex].Remove(record.playFabId);
		CosmeticsV2Spawner_Dirty._g_releasedSinceAssetGC++;
	}

	private static ProjectileWeapon _FindRigSlingshot(int rigIndex)
	{
		CosmeticsV2Spawner_Dirty.CosmeticRecord cosmeticRecord;
		if (CosmeticsV2Spawner_Dirty._g_recordsByRig[rigIndex] == null || !CosmeticsV2Spawner_Dirty._g_recordsByRig[rigIndex].TryGetValue("Slingshot", out cosmeticRecord))
		{
			return null;
		}
		foreach (CosmeticsV2Spawner_Dirty.SpawnedPart spawnedPart in cosmeticRecord.parts)
		{
			ProjectileWeapon projectileWeapon = spawnedPart.transferrable as ProjectileWeapon;
			if (projectileWeapon != null && projectileWeapon != null)
			{
				return projectileWeapon;
			}
		}
		return null;
	}

	public static AsyncOperation UnloadReleasedCosmeticAssets()
	{
		if (CosmeticsV2Spawner_Dirty._g_releasedSinceAssetGC == 0)
		{
			return null;
		}
		CosmeticsV2Spawner_Dirty._g_releasedSinceAssetGC = 0;
		return Resources.UnloadUnusedAssets();
	}

	public static string DebugDumpLoadedCosmetics()
	{
		if (CosmeticsV2Spawner_Dirty._g_recordsByRig == null)
		{
			return "Cosmetics not prepared yet.";
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < CosmeticsV2Spawner_Dirty._g_recordsByRig.Length; i++)
		{
			Dictionary<string, CosmeticsV2Spawner_Dirty.CosmeticRecord> dictionary = CosmeticsV2Spawner_Dirty._g_recordsByRig[i];
			if (dictionary != null && dictionary.Count != 0)
			{
				string text = ((i < CosmeticsV2Spawner_Dirty._gVRRigDatas.Count) ? CosmeticsV2Spawner_Dirty._gVRRigDatas[i].vrRig.name : "?");
				stringBuilder.Append(string.Format("Rig {0} \"{1}\"{2}: {3} cosmetics\n", new object[]
				{
					i,
					text,
					CosmeticsV2Spawner_Dirty._g_releaseWhenLoaded[i] ? " (releasing)" : "",
					dictionary.Count
				}));
				foreach (CosmeticsV2Spawner_Dirty.CosmeticRecord cosmeticRecord in dictionary.Values)
				{
					stringBuilder.Append(string.Format("    {0} {1}{2}, {3} parts\n", new object[]
					{
						cosmeticRecord.playFabId,
						cosmeticRecord.state,
						cosmeticRecord.pinned ? " pinned" : "",
						cosmeticRecord.parts.Count
					}));
				}
			}
		}
		stringBuilder.Append(string.Format("Releases since last asset GC: {0}", CosmeticsV2Spawner_Dirty._g_releasedSinceAssetGC));
		return stringBuilder.ToString();
	}

	private static EHandedness AddPartToThrowableLists(CosmeticsV2Spawner_Dirty.LoadOpInfo loadOpInfo, int rigIndex, SnowballThrowable throwable)
	{
		CosmeticsV2Spawner_Dirty.VRRigData vrrigData = CosmeticsV2Spawner_Dirty._gVRRigDatas[rigIndex];
		EHandedness handednessFromBone = GTHardCodedBones.GetHandednessFromBone(loadOpInfo.attachInfo.parentBone);
		bool flag = vrrigData.vrRig == CosmeticsV2Spawner_Dirty._gVRRigDatas[0].vrRig;
		throwable.SpawnOffset = loadOpInfo.attachInfo.offset;
		switch (handednessFromBone)
		{
		case EHandedness.None:
			throw new ArgumentException(string.Concat(new string[]
			{
				"Encountered throwable cosmetic \"",
				loadOpInfo.cosmeticInfoV2.displayName,
				"\" where handedness ",
				string.Format("could not be determined from bone `{0}`. ", loadOpInfo.attachInfo.parentBone),
				"Path: \"",
				throwable.transform.GetPath(),
				"\""
			}));
		case EHandedness.Left:
			CosmeticsV2Spawner_Dirty.ResizeAndSetAtIndex<GameObject>(vrrigData.bdPositions_leftHandThrowables, throwable.gameObject, throwable.throwableMakerIndex);
			if (flag)
			{
				CosmeticsV2Spawner_Dirty.ResizeAndSetAtIndex<SnowballThrowable>(CosmeticsV2Spawner_Dirty._gSnowballMakerLeft_throwables, throwable, throwable.throwableMakerIndex);
			}
			vrrigData.bdPositionsComp.leftHandThrowables = vrrigData.bdPositions_leftHandThrowables.ToArray();
			CosmeticsV2Spawner_Dirty._gSnowballMakerLeft.SetupThrowables(CosmeticsV2Spawner_Dirty._gSnowballMakerLeft_throwables.ToArray());
			break;
		case EHandedness.Right:
			CosmeticsV2Spawner_Dirty.ResizeAndSetAtIndex<GameObject>(vrrigData.bdPositions_rightHandThrowables, throwable.gameObject, throwable.throwableMakerIndex);
			if (flag)
			{
				CosmeticsV2Spawner_Dirty.ResizeAndSetAtIndex<SnowballThrowable>(CosmeticsV2Spawner_Dirty._gSnowballMakerRight_throwables, throwable, throwable.throwableMakerIndex);
			}
			vrrigData.bdPositionsComp.rightHandThrowables = vrrigData.bdPositions_rightHandThrowables.ToArray();
			CosmeticsV2Spawner_Dirty._gSnowballMakerRight.SetupThrowables(CosmeticsV2Spawner_Dirty._gSnowballMakerRight_throwables.ToArray());
			break;
		default:
			throw new ArgumentOutOfRangeException("Unexpected ECosmeticSelectSide value encountered: " + string.Format("{0}, ", handednessFromBone) + string.Format("int: {0}.", (int)handednessFromBone));
		}
		return handednessFromBone;
	}

	private static void RemovePartFromThrowableLists(CosmeticsV2Spawner_Dirty.VRRigData vrRigData, SnowballThrowable throwable, EHandedness handedness)
	{
		List<GameObject> list = ((handedness == EHandedness.Left) ? vrRigData.bdPositions_leftHandThrowables : vrRigData.bdPositions_rightHandThrowables);
		int throwableMakerIndex = throwable.throwableMakerIndex;
		if (throwableMakerIndex < 0 || throwableMakerIndex >= list.Count || list[throwableMakerIndex] != throwable.gameObject)
		{
			return;
		}
		list[throwableMakerIndex] = null;
		if (handedness == EHandedness.Left)
		{
			vrRigData.bdPositionsComp.leftHandThrowables = list.ToArray();
			return;
		}
		vrRigData.bdPositionsComp.rightHandThrowables = list.ToArray();
	}

	private static void ResizeAndSetAtIndex<T>(List<T> list, T item, int index)
	{
		if (index >= list.Count)
		{
			int num = index - list.Count + 1;
			for (int i = 0; i < num; i++)
			{
				list.Add(default(T));
			}
		}
		list[index] = item;
	}

	private static void _Step4_PopulateAllArrays()
	{
		foreach (CosmeticsV2Spawner_Dirty.VRRigData vrrigData in CosmeticsV2Spawner_Dirty._gVRRigDatas)
		{
			vrrigData.bdPositionsComp._allObjects = new TransferrableObject[2000];
		}
		GTDelayedExec.Add(CosmeticsV2Spawner_Dirty._instance, 1f, -Mathf.Abs("_Step5_InitializeVRRigsAndCosmeticsControllerFinalize".GetHashCode()));
	}

	private static void _Step5_InitializeVRRigsAndCosmeticsControllerFinalize()
	{
		CosmeticsController.instance.UpdateWardrobeModelsAndButtons();
		try
		{
			Action onPostInstantiateAllPrefabs = CosmeticsV2Spawner_Dirty.OnPostInstantiateAllPrefabs;
			if (onPostInstantiateAllPrefabs != null)
			{
				onPostInstantiateAllPrefabs();
			}
		}
		catch (Exception ex)
		{
			Debug.LogException(ex);
		}
		try
		{
			CosmeticsController.instance.InitializeCosmeticStands();
		}
		catch (Exception ex2)
		{
			Debug.LogException(ex2);
		}
		try
		{
			CosmeticsController.instance.UpdateWornCosmetics();
			CosmeticsV2Spawner_Dirty.<_Step5_InitializeVRRigsAndCosmeticsControllerFinalize>g__StartupRerun|55_0();
		}
		catch (Exception ex3)
		{
			Debug.LogException(ex3);
		}
		foreach (CosmeticsV2Spawner_Dirty.VRRigData vrrigData in CosmeticsV2Spawner_Dirty._gVRRigDatas)
		{
			try
			{
				if (vrrigData.bdPositionsComp.isActiveAndEnabled)
				{
					vrrigData.bdPositionsComp.RefreshTransferrableItems();
				}
			}
			catch (Exception ex4)
			{
				Debug.LogException(ex4, vrrigData.vrRig);
			}
		}
		try
		{
			StoreController.instance.InitalizeCosmeticStands();
		}
		catch (Exception ex5)
		{
			Debug.LogException(ex5);
		}
		CosmeticsV2Spawner_Dirty.isPrepared = true;
		CosmeticsV2Spawner_Dirty.k_stopwatch.Stop();
		Debug.Log("_Step5_InitializeVRRigsAndCosmeticsControllerFinalize" + string.Format(": Done preparing cosmetics system in {0:0.0000} seconds.", (double)CosmeticsV2Spawner_Dirty.k_stopwatch.ElapsedMilliseconds / 1000.0));
	}

	public static CosmeticsV2Spawner_Dirty.VRRigData RigDataForRig(VRRig rig)
	{
		return CosmeticsV2Spawner_Dirty._gVRRigDatas[CosmeticsV2Spawner_Dirty._gVRRigDatasIndexByRig[rig]];
	}

	[CompilerGenerated]
	internal static async void <_Step5_InitializeVRRigsAndCosmeticsControllerFinalize>g__StartupRerun|55_0()
	{
		await Awaitable.WaitForSecondsAsync(2f, default(CancellationToken));
		CosmeticsController.instance.UpdateWornCosmetics();
	}

	private static CosmeticsV2Spawner_Dirty _instance;

	public static Action OnPostInstantiateAllPrefabs;

	[OnEnterPlay_SetNull]
	private static Transform _gDeactivatedSpawnParent;

	[OnEnterPlay_Set(0)]
	private static int _g_loadOpsCountCompleted = 0;

	private const int _k_maxActiveLoadOps = 1000000;

	private const int _k_maxTotalLoadOps = 1000000;

	private const int _k_delayedStatusCheckContextId = -100;

	[OnEnterPlay_SetNull]
	private static Dictionary<string, CosmeticSO> _g_cosmeticSOByID;

	[OnEnterPlay_Clear]
	private static readonly List<CosmeticsV2Spawner_Dirty.LoadOpInfo> _g_loadOpInfosScratch = new List<CosmeticsV2Spawner_Dirty.LoadOpInfo>(8);

	[OnEnterPlay_SetNull]
	private static SnowballMaker _gSnowballMakerLeft;

	[OnEnterPlay_Clear]
	private static readonly List<SnowballThrowable> _gSnowballMakerLeft_throwables = new List<SnowballThrowable>(20);

	[OnEnterPlay_SetNull]
	private static SnowballMaker _gSnowballMakerRight;

	[OnEnterPlay_Clear]
	private static readonly List<SnowballThrowable> _gSnowballMakerRight_throwables = new List<SnowballThrowable>(20);

	[OnEnterPlay_SetNull]
	private static GTPlayer g_gorillaPlayer;

	private static Stopwatch k_stopwatch = new Stopwatch();

	[OnEnterPlay_Clear]
	public static readonly List<CosmeticsV2Spawner_Dirty.VRRigData> _gVRRigDatas = new List<CosmeticsV2Spawner_Dirty.VRRigData>(20);

	private static Dictionary<VRRig, int> _gVRRigDatasIndexByRig = new Dictionary<VRRig, int>();

	[OnEnterPlay_Clear]
	private static Dictionary<int, string> materialIndexToSnowballThrowablePlayfabIdStringLeft;

	[OnEnterPlay_Clear]
	private static Dictionary<int, string> materialIndexToSnowballThrowablePlayfabIdStringRight;

	[OnEnterPlay_Clear]
	private static Dictionary<int, string> throwableIndexPlayfabIdStringRight;

	[OnEnterPlay_Clear]
	private static Dictionary<int, string> throwableIndexPlayfabIdStringLeft;

	[OnEnterPlay_SetNull]
	private static Dictionary<string, CosmeticsV2Spawner_Dirty.CosmeticRecord>[] _g_recordsByRig;

	[OnEnterPlay_Clear]
	private static readonly Dictionary<AsyncOperationHandle<GameObject>, CosmeticsV2Spawner_Dirty.SpawnedPart> _g_partByHandle = new Dictionary<AsyncOperationHandle<GameObject>, CosmeticsV2Spawner_Dirty.SpawnedPart>(512);

	[OnEnterPlay_SetNull]
	private static bool[] _g_releaseWhenLoaded;

	[OnEnterPlay_Clear]
	private static readonly List<CosmeticsV2Spawner_Dirty.CosmeticRecord> _g_releaseScratch = new List<CosmeticsV2Spawner_Dirty.CosmeticRecord>(64);

	[OnEnterPlay_Set(0)]
	private static int _g_releasedSinceAssetGC;

	private readonly struct LoadOpInfo
	{
		public readonly ref CosmeticInfoV2 cosmeticInfoV2
		{
			get
			{
				return ref this.cosmeticSO.info;
			}
		}

		public LoadOpInfo(CosmeticAttachInfo attachInfo, CosmeticPart part, int partIndex, CosmeticSO cosmeticSO)
		{
			this.attachInfo = attachInfo;
			this.part = part;
			this.partIndex = partIndex;
			this.cosmeticSO = cosmeticSO;
		}

		public readonly CosmeticAttachInfo attachInfo;

		public readonly CosmeticPart part;

		public readonly int partIndex;

		public readonly CosmeticSO cosmeticSO;
	}

	public struct VRRigData
	{
		public VRRigData(VRRig vrRig, Transform[] boneXforms)
		{
			this.vrRig = vrRig;
			this.boneXforms = boneXforms;
			if (!vrRig.transform.TryFindByPath("./**/Holdables", out this.parentOfDeactivatedHoldables, false))
			{
				Debug.LogError("Could not find parent for deactivated holdables. Falling back to VRRig transform: \"" + vrRig.transform.GetPath() + "\"");
			}
			this.bdPositionsComp = vrRig.GetComponentInChildren<BodyDockPositions>(true);
			this.vrRig_cosmetics = new List<GameObject>(500);
			this.vrRig_override = new List<GameObject>(500);
			this.bdPositions_leftHandThrowables = new List<GameObject>(20);
			this.bdPositions_rightHandThrowables = new List<GameObject>(20);
			this.bdPositions_allObjects_length = 2000;
		}

		public readonly VRRig vrRig;

		public readonly Transform[] boneXforms;

		public readonly BodyDockPositions bdPositionsComp;

		public readonly List<GameObject> vrRig_cosmetics;

		public readonly List<GameObject> vrRig_override;

		public readonly Transform parentOfDeactivatedHoldables;

		public int bdPositions_allObjects_length;

		public readonly List<GameObject> bdPositions_leftHandThrowables;

		public readonly List<GameObject> bdPositions_rightHandThrowables;
	}

	private enum ERecordState
	{
		Loading,
		Loaded,
		Releasing
	}

	private sealed class SpawnedPart
	{
		public bool IsOverride
		{
			get
			{
				ECosmeticPartType partType = this.info.part.partType;
				return partType == ECosmeticPartType.FirstPerson || partType == ECosmeticPartType.LocalRig;
			}
		}

		public CosmeticsV2Spawner_Dirty.LoadOpInfo info;

		public AsyncOperationHandle<GameObject> handle;

		public CosmeticsV2Spawner_Dirty.CosmeticRecord owner;

		public bool failed;

		public GameObject root;

		public GameObject inner;

		public TransferrableObject transferrable;

		public int allObjectsIndex = -1;

		public SnowballThrowable throwable;

		public EHandedness throwableHand;

		public readonly List<CosmeticRefTarget> refTargets = new List<CosmeticRefTarget>(2);
	}

	private sealed class CosmeticRecord
	{
		public string playFabId;

		public int rigIndex;

		public VRRig rig;

		public CosmeticItemRegistry registry;

		public readonly List<CosmeticsV2Spawner_Dirty.SpawnedPart> parts = new List<CosmeticsV2Spawner_Dirty.SpawnedPart>(4);

		public int pending;

		public CosmeticsV2Spawner_Dirty.ERecordState state;

		public bool pinned;
	}
}
