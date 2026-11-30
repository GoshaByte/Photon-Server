using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using GorillaExtensions;
using GorillaUtil;
using LitJson;
using PlayFab;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaNetworking
{
	public class PlayFabTitleDataCache : MonoBehaviour
	{
		public static PlayFabTitleDataCache Instance { get; private set; }

		private static string FilePath
		{
			get
			{
				return Path.Combine(Application.persistentDataPath, "TitleDataCache.json");
			}
		}

		public void GetTitleData(string name, Action<string> callback, Action<PlayFabError> errorCallback, bool ignoreCache = false)
		{
			Dictionary<string, string> dictionary;
			string text;
			if (ignoreCache || this.isFirstLoad || !this.localizedTitleData.TryGetValue(LocalisationManager.CurrentLanguage.Identifier.Code, out dictionary) || !dictionary.TryGetValue(name, out text))
			{
				PlayFabTitleDataCache.DataRequest dataRequest = new PlayFabTitleDataCache.DataRequest
				{
					Name = name,
					Callback = callback,
					ErrorCallback = errorCallback
				};
				this.requests.Add(dataRequest);
				this.TryUpdateData();
				return;
			}
			callback.SafeInvoke(text);
			Action<string, string> onCachedValueRetieved = PlayFabTitleDataCache.OnCachedValueRetieved;
			if (onCachedValueRetieved == null)
			{
				return;
			}
			onCachedValueRetieved(name, text);
		}

		private void Awake()
		{
			if (PlayFabTitleDataCache.Instance != null)
			{
				Object.Destroy(this);
				return;
			}
			PlayFabTitleDataCache.Instance = this;
			Action<PlayFabTitleDataCache> action = PlayFabTitleDataCache.k_onnLoaded;
			if (action != null)
			{
				action(this);
			}
			PlayFabTitleDataCache.k_onnLoaded = null;
		}

		private void Start()
		{
			this.UpdateData();
			LocalisationManager.RegisterOnLanguageChanged(new Action(this.TryUpdateData));
		}

		private void OnDestroy()
		{
			LocalisationManager.UnregisterOnLanguageChanged(new Action(this.TryUpdateData));
		}

		private void TryUpdateData()
		{
			if (!this.isFirstLoad && this.updateDataCoroutine == null)
			{
				this.UpdateData();
			}
		}

		public CacheImport LoadDataFromFile()
		{
			CacheImport cacheImport;
			try
			{
				if (!File.Exists(PlayFabTitleDataCache.FilePath))
				{
					Debug.LogWarning("[PlayFabTitleDataCache::LoadDataFromFile] Title data file " + PlayFabTitleDataCache.FilePath + " does not exist!");
					cacheImport = null;
				}
				else
				{
					cacheImport = JsonMapper.ToObject<CacheImport>(File.ReadAllText(PlayFabTitleDataCache.FilePath)) ?? new CacheImport();
				}
			}
			catch (Exception ex)
			{
				Debug.LogError(string.Format("[PlayFabTitleDataCache::LoadDataFromFile] Error reading PlayFab title data from file: {0}", ex));
				cacheImport = null;
			}
			return cacheImport;
		}

		private static void SaveDataToFile(string filepath, Dictionary<string, Dictionary<string, string>> titleData)
		{
			try
			{
				string text = JsonMapper.ToJson(new CacheImport
				{
					DeploymentId = MothershipClientApiUnity.DeploymentId,
					TitleData = titleData
				});
				File.WriteAllText(filepath, text);
			}
			catch (Exception ex)
			{
				Debug.LogError(string.Format("[PlayFabTitleDataCache::SaveDataToFile] Error writing PlayFab title data to file: {0}", ex));
			}
		}

		public void UpdateData()
		{
			this.updateDataCoroutine = base.StartCoroutine(this.UpdateDataCo());
		}

		private IEnumerator UpdateDataCo()
		{
			try
			{
				PlayFabTitleDataCache.<>c__DisplayClass27_0 CS$<>8__locals1 = new PlayFabTitleDataCache.<>c__DisplayClass27_0();
				CacheImport oldCache = this.LoadDataFromFile();
				CS$<>8__locals1.currentLocale = LocalisationManager.CurrentLanguage.Identifier.Code;
				Dictionary<string, string> titleData;
				if (!this.localizedTitleData.TryGetValue(CS$<>8__locals1.currentLocale, out titleData))
				{
					this.localizedTitleData[CS$<>8__locals1.currentLocale] = new Dictionary<string, string>();
					titleData = this.localizedTitleData[CS$<>8__locals1.currentLocale];
				}
				Dictionary<string, string> oldLocalizedCache;
				if (oldCache == null || oldCache.TitleData == null || !oldCache.TitleData.TryGetValue(CS$<>8__locals1.currentLocale, out oldLocalizedCache))
				{
					oldLocalizedCache = new Dictionary<string, string>();
				}
				yield return new WaitUntil(() => MothershipClientApiUnity.IsClientLoggedIn());
				bool wipeOldData = oldCache == null || oldCache.DeploymentId != MothershipClientApiUnity.DeploymentId;
				CS$<>8__locals1.newTitleData = null;
				CS$<>8__locals1.mothershipError = null;
				Stopwatch.StartNew();
				StringVector stringVector = new StringVector();
				if (!this.isFirstLoad)
				{
					foreach (PlayFabTitleDataCache.DataRequest dataRequest in this.requests)
					{
						stringVector.Add(dataRequest.Name);
					}
				}
				CS$<>8__locals1.finished = false;
				if (!MothershipClientApiUnity.ListMothershipTitleData(MothershipClientApiUnity.TitleId, MothershipClientApiUnity.EnvironmentId, MothershipClientApiUnity.DeploymentId, stringVector, delegate(ListClientMothershipTitleDataResponse response)
				{
					if (response != null && response.Results != null)
					{
						CS$<>8__locals1.newTitleData = new Dictionary<string, string>();
						for (int j = 0; j < response.Results.Count; j++)
						{
							MothershipTitleDataShort mothershipTitleDataShort = response.Results[j];
							if (!string.IsNullOrEmpty(mothershipTitleDataShort.key))
							{
								if (mothershipTitleDataShort.data.Contains("#EN_FALLBACK="))
								{
									Debug.LogWarning(string.Concat(new string[] { "[PlayFabTitleDataCache::UpdateDataCo] Key '", mothershipTitleDataShort.key, "' exists, but it doesn't have a translation for locale '", CS$<>8__locals1.currentLocale, "'. Falling back to English." }));
									mothershipTitleDataShort.data = mothershipTitleDataShort.data.Split("#EN_FALLBACK=", StringSplitOptions.None)[1];
								}
								CS$<>8__locals1.newTitleData[mothershipTitleDataShort.key] = mothershipTitleDataShort.data;
							}
						}
						CS$<>8__locals1.mothershipError = null;
					}
					else
					{
						CS$<>8__locals1.mothershipError = "Failed to fetch title data - response or results were null";
						Debug.LogError("[PlayFabTitleDataCache::UpdateDataCo] " + CS$<>8__locals1.mothershipError);
					}
					CS$<>8__locals1.finished = true;
				}, delegate(MothershipError error, int statusCode)
				{
					CS$<>8__locals1.mothershipError = string.Format("Error fetching title data: {0} (Status: {1})", ((error != null) ? error.Message : null) ?? "Unknown error", statusCode);
					Debug.LogError("[PlayFabTitleDataCache::UpdateDataCo] Mothership API error callback - " + CS$<>8__locals1.mothershipError);
					CS$<>8__locals1.finished = true;
				}))
				{
					CS$<>8__locals1.mothershipError = "Mothership API call was not sent.";
					Debug.LogError("[PlayFabTitleDataCache::UpdateDataCo] " + CS$<>8__locals1.mothershipError);
					yield break;
				}
				yield return new WaitUntil(() => CS$<>8__locals1.finished);
				if (CS$<>8__locals1.newTitleData != null)
				{
					if (wipeOldData)
					{
						this.localizedTitleData.Clear();
						this.localizedTitleData[CS$<>8__locals1.currentLocale] = new Dictionary<string, string>();
						titleData = this.localizedTitleData[CS$<>8__locals1.currentLocale];
					}
					if (!this.localesUpdated.ContainsKey(CS$<>8__locals1.currentLocale))
					{
						titleData.Clear();
					}
					foreach (KeyValuePair<string, string> keyValuePair in CS$<>8__locals1.newTitleData)
					{
						string text;
						string text2;
						keyValuePair.Deconstruct(out text, out text2);
						string text3 = text;
						string text4 = text2;
						titleData[text3] = text4;
						for (int i = this.requests.Count - 1; i >= 0; i--)
						{
							PlayFabTitleDataCache.DataRequest dataRequest2 = this.requests[i];
							if (dataRequest2.Name == text3)
							{
								try
								{
									Action<string> callback = dataRequest2.Callback;
									if (callback != null)
									{
										callback(text4);
									}
									Action<string, string> onValueRetieved = PlayFabTitleDataCache.OnValueRetieved;
									if (onValueRetieved != null)
									{
										onValueRetieved(text3, text4);
									}
								}
								catch (Exception ex)
								{
									Debug.LogError(string.Concat(new string[] { "[PlayFabTitleDataCache::UpdateDataCo] Error running callback for key: '", text3, "' value: '", text4, "' exception: ", ex.Message, " \n", ex.StackTrace }));
								}
								this.requests.RemoveAt(i);
							}
						}
						string text5;
						if (oldLocalizedCache.TryGetValue(text3, out text5) && text5 != text4)
						{
							PlayFabTitleDataCache.DataUpdate onTitleDataUpdate = this.OnTitleDataUpdate;
							if (onTitleDataUpdate != null)
							{
								onTitleDataUpdate.Invoke(text3);
							}
						}
					}
					this.localesUpdated[CS$<>8__locals1.currentLocale] = true;
					PlayFabTitleDataCache.SaveDataToFile(PlayFabTitleDataCache.FilePath, this.localizedTitleData);
				}
				CS$<>8__locals1 = null;
				oldCache = null;
				titleData = null;
				oldLocalizedCache = null;
			}
			finally
			{
				this.ClearRequestWithError(null);
				this.isFirstLoad = false;
				this.updateDataCoroutine = null;
			}
			yield break;
			yield break;
		}

		private void ClearRequestWithError(PlayFabError e = null)
		{
			if (e == null)
			{
				e = new PlayFabError
				{
					ErrorMessage = "PlayFabError was null. Maybe an exception was encountered or the key was not found."
				};
			}
			foreach (PlayFabTitleDataCache.DataRequest dataRequest in this.requests)
			{
				dataRequest.ErrorCallback.SafeInvoke(e);
			}
			this.requests.Clear();
		}

		public static void RegisterOnLoad(Action<PlayFabTitleDataCache> callback)
		{
			if (PlayFabTitleDataCache.Instance.IsNotNull())
			{
				callback(PlayFabTitleDataCache.Instance);
				return;
			}
			PlayFabTitleDataCache.k_onnLoaded = (Action<PlayFabTitleDataCache>)Delegate.Combine(PlayFabTitleDataCache.k_onnLoaded, callback);
		}

		private static Action<PlayFabTitleDataCache> k_onnLoaded;

		public static Action<string, string> OnValueRetieved;

		public static Action<string, string> OnCachedValueRetieved;

		public PlayFabTitleDataCache.DataUpdate OnTitleDataUpdate;

		private const string FileName = "TitleDataCache.json";

		private readonly List<PlayFabTitleDataCache.DataRequest> requests = new List<PlayFabTitleDataCache.DataRequest>();

		private Dictionary<string, Dictionary<string, string>> localizedTitleData = new Dictionary<string, Dictionary<string, string>>();

		private Dictionary<string, bool> localesUpdated = new Dictionary<string, bool>();

		private bool isFirstLoad = true;

		private Coroutine updateDataCoroutine;

		[SerializeField]
		private StringTable betaTitleDataOveride;

		[Serializable]
		public sealed class DataUpdate : UnityEvent<string>
		{
		}

		private class DataRequest
		{
			public string Name { get; set; }

			public Action<string> Callback { get; set; }

			public Action<PlayFabError> ErrorCallback { get; set; }
		}
	}
}
