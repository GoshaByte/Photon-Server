using System;
using System.Collections.Generic;
using GorillaNetworking;
using PlayFab;
using UnityEngine;

public class SignPlacementManager : MonoBehaviour
{
	private void Start()
	{
		PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, new Action<string>(this.OnTitleDataRequestComplete), new Action<PlayFabError>(this.OnTitleDataError), false);
	}

	private void OnTitleDataRequestComplete(string titleDataResult)
	{
		this.json = titleDataResult;
		SignPlacementManager.SignDataList signDataList;
		if (!this.TryParseSignData(titleDataResult, out signDataList))
		{
			return;
		}
		this.signData = signDataList;
		this.SpawnSigns(this.signData.signs);
	}

	public bool TryParseSignData(string source, out SignPlacementManager.SignDataList parsed)
	{
		parsed = default(SignPlacementManager.SignDataList);
		if (string.IsNullOrWhiteSpace(source))
		{
			return false;
		}
		try
		{
			parsed = JsonUtility.FromJson<SignPlacementManager.SignDataList>(source);
		}
		catch (Exception ex)
		{
			Debug.LogException(ex, this);
			return false;
		}
		if (parsed.signs == null)
		{
			return false;
		}
		for (int i = parsed.signs.Count - 1; i >= 0; i--)
		{
			if (!parsed.signs[i].IsValid)
			{
				parsed.signs.RemoveAt(i);
			}
		}
		return parsed.signs.Count != 0;
	}

	private void OnTitleDataError(PlayFabError error)
	{
		GTDev.LogError<string>("Error retrieving TitleData key " + this.titleDataKey + ": " + error.GenerateErrorReport(), null);
	}

	public void SpawnSigns(List<SignPlacementManager.SignData> signs)
	{
		RuntimePlaceableSign[] array = Object.FindObjectsByType<RuntimePlaceableSign>(FindObjectsSortMode.None);
		for (int i = 0; i < array.Length; i++)
		{
			array[i].gameObject.Destroy();
		}
		if (signs == null)
		{
			return;
		}
		foreach (SignPlacementManager.SignData signData in signs)
		{
			this.SpawnSign(signData);
		}
	}

	public RuntimePlaceableSign SpawnSign(SignPlacementManager.SignData data)
	{
		RuntimePlaceableSign runtimePlaceableSign = this.signPrefab.Instantiate<RuntimePlaceableSign>();
		runtimePlaceableSign.Init(data);
		return runtimePlaceableSign;
	}

	[SerializeField]
	private RuntimePlaceableSign signPrefab;

	[SerializeField]
	private string titleDataKey = "SignPlacement";

	private SignPlacementManager.SignDataList signData;

	private string json;

	[Serializable]
	public struct SignData
	{
		public bool IsValid
		{
			get
			{
				return !string.IsNullOrEmpty(this.text);
			}
		}

		public Vector3 position;

		public Quaternion rotation;

		[TextArea(1, 10)]
		public string text;
	}

	[Serializable]
	public struct SignDataList
	{
		public List<SignPlacementManager.SignData> signs;
	}
}
