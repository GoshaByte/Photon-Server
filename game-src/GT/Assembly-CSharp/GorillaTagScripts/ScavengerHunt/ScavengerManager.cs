using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using GorillaExtensions;
using GorillaNetworking;
using GorillaTag.Scripts.Utilities;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.ScavengerHunt
{
	[NullableContext(1)]
	[Nullable(0)]
	public class ScavengerManager : MonoBehaviour
	{
		[Nullable(2)]
		public static ScavengerManager Instance
		{
			[NullableContext(2)]
			get;
			[NullableContext(2)]
			private set;
		}

		private void Awake()
		{
			if (ScavengerManager.Instance == null)
			{
				ScavengerManager.Instance = this;
				return;
			}
			throw new Exception("Two ScavengerManagers exist at once, this should never happen.");
		}

		private void Start()
		{
			base.StartCoroutine(this.ImportMothershipUserData());
		}

		private IEnumerator ImportMothershipUserData()
		{
			while (!MothershipClientContext.IsClientLoggedIn())
			{
				PlayFabAuthenticator instance = PlayFabAuthenticator.instance;
				if (instance != null && instance.loginFailed)
				{
					Debug.LogError("ScavengerManager critical error, could not log into Mothership.");
					yield break;
				}
				yield return new WaitForSecondsRealtime(0.5f);
			}
			MothershipClientApiUnity.GetUserDataValue("ScavengerHunt", new Action<MothershipUserData>(this.OnGetUserDataSuccess), new Action<MothershipError, int>(this.OnGetUserDataFailure), "");
			yield break;
		}

		private void OnGetUserDataSuccess(MothershipUserData data)
		{
			Debug.Log("Successfully read scavenger hunt data from Mothership.");
			byte[] array = Convert.FromBase64String(data.value);
			string @string = Encoding.UTF8.GetString(array);
			this.FromJson(@string);
		}

		private void OnGetUserDataFailure(MothershipError error, int responseCode)
		{
			Debug.LogError(string.Format("Failed to read scavenger hunt user data (error {0} / {1}): {2}", error.Name, responseCode, error.Message));
		}

		private void OnDestroy()
		{
			ScavengerManager.Instance = null;
		}

		[return: Nullable(2)]
		public ScavengerManager.Hunt GetHunt(string huntName)
		{
			foreach (ScavengerManager.Hunt hunt in this.Hunts)
			{
				if (hunt.Name == huntName)
				{
					return hunt;
				}
			}
			return null;
		}

		public void RegisterTarget(ScavengerTarget target)
		{
			ScavengerManager.Hunt hunt = this.GetHunt(target.HuntName);
			if (hunt == null)
			{
				throw new Exception("No hunt found with name " + target.HuntName + ".");
			}
			if (!hunt.Targets.Contains(target))
			{
				hunt.RegisterTarget(target);
			}
		}

		public bool IsCollected(ScavengerTarget target)
		{
			ScavengerManager.Hunt hunt = this.GetHunt(target.HuntName);
			return hunt != null && hunt.IsCollected(target);
		}

		public void Collect(ScavengerTarget target)
		{
			ScavengerManager.Hunt hunt = this.GetHunt(target.HuntName);
			if (hunt == null)
			{
				throw new Exception(string.Concat(new string[] { "Cannot collect scavenger hunt ", target.TargetName, ", hunt ", target.HuntName, " does not exist." }));
			}
			if (!hunt.Collect(target, false))
			{
				Debug.Log("Did not collect scavenger hunt " + target.TargetName + ". This is normally because the user already collected it.");
				return;
			}
			Debug.Log("Collected " + target.HuntName + "." + target.TargetName);
			string text = this.ToJson().Write();
			MothershipClientApiUnity.SetUserDataValue("ScavengerHunt", text, new Action<SetUserDataResponse>(this.OnSetUserDataSuccess), new Action<MothershipError, int>(this.OnSetUserDataFailure), "");
		}

		private void OnSetUserDataSuccess(SetUserDataResponse response)
		{
			Debug.Log("Successfully wrote scavenger hunt data for user " + response.user_id + " on Mothership key " + response.key_name);
		}

		private void OnSetUserDataFailure(MothershipError error, int statusCode)
		{
			Debug.LogError(string.Format("Failed to write scavenger hunt data to Mothership (error {0} / {1}): {2}", error.Name, statusCode, error.Message));
		}

		public ScavengerManager.ScavengerJson ToJson()
		{
			return ScavengerManager.ScavengerJson.FromManager(this);
		}

		public void FromJson(string json)
		{
			this.FromJson(ScavengerManager.ScavengerJson.FromJson(json));
		}

		public void FromJson(ScavengerManager.ScavengerJson json)
		{
			this._collectOnLoad.Clear();
			ScavengerManager.Hunt[] hunts = this.Hunts;
			for (int i = 0; i < hunts.Length; i++)
			{
				hunts[i].ClearCollectedTargets();
			}
			foreach (KeyValuePair<string, string[]> keyValuePair in json.CollectedTargets)
			{
				ScavengerManager.Hunt hunt = this.GetHunt(keyValuePair.Key);
				if (hunt == null)
				{
					throw new Exception("Cannot import scavenger data, no hunt by name " + keyValuePair.Key + ".");
				}
				if (!hunt.Deprecated)
				{
					foreach (string text in keyValuePair.Value)
					{
						ScavengerTarget target = hunt.GetTarget(text);
						if (target != null)
						{
							hunt.Collect(target, true);
						}
						else
						{
							this._collectOnLoad.Add(new Tuple<string, string>(keyValuePair.Key, text));
						}
					}
				}
			}
		}

		[Nullable(new byte[] { 2, 1 })]
		public static Action<string, bool> OnHuntCompleted;

		[Nullable(new byte[] { 2, 1, 1 })]
		public static Action<string, string, bool> OnTargetCollected;

		public const string MothershipKey = "ScavengerHunt";

		private List<Tuple<string, string>> _collectOnLoad = new List<Tuple<string, string>>();

		public ScavengerManager.Hunt[] Hunts = new ScavengerManager.Hunt[0];

		[Nullable(0)]
		[Serializable]
		public class Hunt
		{
			public bool IsCompleted
			{
				get
				{
					return this.Targets.Count > 0 && this.Targets.Count == this.CollectedTargetNames.Count;
				}
			}

			public IReadOnlyList<ScavengerTarget> Targets
			{
				get
				{
					List<ScavengerTarget> list;
					if ((list = this._targets) == null)
					{
						list = (this._targets = new List<ScavengerTarget>());
					}
					return list;
				}
			}

			public IReadOnlyCollection<string> CollectedTargetNames
			{
				get
				{
					HashSet<string> hashSet;
					if ((hashSet = this._collectedTargetNamesNullable) == null)
					{
						hashSet = (this._collectedTargetNamesNullable = new HashSet<string>());
					}
					return hashSet;
				}
			}

			private HashSet<string> _collectedTargetNames
			{
				get
				{
					HashSet<string> hashSet;
					if ((hashSet = this._collectedTargetNamesNullable) == null)
					{
						hashSet = (this._collectedTargetNamesNullable = new HashSet<string>());
					}
					return hashSet;
				}
			}

			public Hunt(string name)
			{
				this.Name = name;
			}

			public bool Collect(ScavengerTarget target, bool initialLoad = false)
			{
				if (!this.Targets.Contains(target))
				{
					return false;
				}
				if (this._collectedTargetNames.Add(target.TargetName))
				{
					if (!initialLoad || this.SendTargetCollectedEventsOnLoad)
					{
						this.SendTargetCollectedEvents(target, initialLoad);
					}
					if (this.IsCompleted && (!initialLoad || this.SendHuntCompletedEventsOnLoad))
					{
						this.SendHuntCompletedEvents(initialLoad);
					}
					return true;
				}
				return false;
			}

			public void RegisterTarget(ScavengerTarget target)
			{
				if (this.Targets.Contains(target))
				{
					return;
				}
				if (!this.TargetNames.Contains(target.TargetName))
				{
					Debug.LogError(string.Concat(new string[] { "Scavenger hunt ", this.Name, " tried to register target ", target.TargetName, " even though it is not defined in the hunt in ScavengerManager." }));
					return;
				}
				this._targets.Add(target);
				if (ScavengerManager.Instance == null)
				{
					return;
				}
				Tuple<string, string> tuple = new Tuple<string, string>(this.Name, target.TargetName);
				if (ScavengerManager.Instance._collectOnLoad.Contains(tuple))
				{
					this.Collect(target, true);
				}
			}

			private void SendTargetCollectedEvents(ScavengerTarget target, bool initialLoad)
			{
				if (this.Deprecated)
				{
					return;
				}
				this.TargetCollected.InvokeAll();
				this.TargetCollectedArg.InvokeAll(target);
				target.TargetCollected.InvokeAll();
				target.TargetCollectedArg.InvokeAll(target);
				Action<string, string, bool> onTargetCollected = ScavengerManager.OnTargetCollected;
				if (onTargetCollected == null)
				{
					return;
				}
				onTargetCollected(this.Name, target.name, !initialLoad);
			}

			private void SendHuntCompletedEvents(bool initialLoad)
			{
				if (this.Deprecated)
				{
					return;
				}
				this.HuntCompleted.InvokeAll();
				this.HuntCompletedArg.InvokeAll(this);
				Action<string, bool> onHuntCompleted = ScavengerManager.OnHuntCompleted;
				if (onHuntCompleted == null)
				{
					return;
				}
				onHuntCompleted(this.Name, !initialLoad);
			}

			public bool IsCollected(ScavengerTarget target)
			{
				return this._collectedTargetNames.Contains(target.TargetName);
			}

			public void ClearCollectedTargets()
			{
				this._collectedTargetNames.Clear();
			}

			[return: Nullable(2)]
			public ScavengerTarget GetTarget(string name)
			{
				foreach (ScavengerTarget scavengerTarget in this.Targets)
				{
					if (scavengerTarget.TargetName == name)
					{
						return scavengerTarget;
					}
				}
				return null;
			}

			public string Name;

			public bool SendTargetCollectedEventsOnLoad;

			public bool SendHuntCompletedEventsOnLoad;

			public bool Deprecated;

			public string[] TargetNames = new string[0];

			public UnityEvent[] TargetCollected = new UnityEvent[0];

			public UnityEvent<ScavengerTarget>[] TargetCollectedArg = new UnityEvent<ScavengerTarget>[0];

			public UnityEvent[] HuntCompleted = new UnityEvent[0];

			public UnityEvent<ScavengerManager.Hunt>[] HuntCompletedArg = new UnityEvent<ScavengerManager.Hunt>[0];

			[Nullable(new byte[] { 2, 1 })]
			private List<ScavengerTarget> _targets;

			[Nullable(new byte[] { 2, 1 })]
			private HashSet<string> _collectedTargetNamesNullable;
		}

		[Nullable(0)]
		public class ScavengerJson
		{
			public static ScavengerManager.ScavengerJson FromManager(ScavengerManager manager)
			{
				ScavengerManager.ScavengerJson scavengerJson = new ScavengerManager.ScavengerJson();
				foreach (ScavengerManager.Hunt hunt in manager.Hunts)
				{
					string[] array = hunt.CollectedTargetNames.ToArray<string>();
					scavengerJson.CollectedTargets[hunt.Name] = array;
				}
				return scavengerJson;
			}

			public static ScavengerManager.ScavengerJson FromJson(string json)
			{
				ScavengerManager.ScavengerJson scavengerJson = new ScavengerManager.ScavengerJson();
				ScavengerManager.ScavengerJson scavengerJson2;
				using (TextReader textReader = new StringReader(json))
				{
					using (JsonReader jsonReader = new JsonTextReader(textReader))
					{
						Debug.Log("Scavenger hunt parsing raw json " + json);
						while (jsonReader.Read())
						{
							if (jsonReader.TokenType == JsonToken.PropertyName && (string)jsonReader.Value == "CollectedTargets")
							{
								ScavengerManager.ScavengerJson.ReadCollectedTargets(scavengerJson, jsonReader);
							}
						}
						scavengerJson2 = scavengerJson;
					}
				}
				return scavengerJson2;
			}

			private static void ReadCollectedTargets(ScavengerManager.ScavengerJson json, JsonReader reader)
			{
				int num = 0;
				bool flag = false;
				string text = null;
				List<string> list = new List<string>();
				while (reader.Read())
				{
					JsonToken tokenType = reader.TokenType;
					if (tokenType <= JsonToken.String)
					{
						switch (tokenType)
						{
						case JsonToken.StartObject:
							num++;
							break;
						case JsonToken.StartArray:
							if (flag)
							{
								throw new Exception("Json read error");
							}
							flag = true;
							break;
						case JsonToken.StartConstructor:
							break;
						case JsonToken.PropertyName:
						{
							if (text != null)
							{
								throw new Exception("Json read error");
							}
							string text2 = reader.Value as string;
							if (text2 == null)
							{
								throw new Exception("Json read error");
							}
							text = text2;
							break;
						}
						default:
							if (tokenType == JsonToken.String)
							{
								if (!flag)
								{
									throw new Exception("Json read error");
								}
								string text3 = reader.Value as string;
								if (text3 == null)
								{
									throw new Exception("Json read error");
								}
								list.Add(text3);
							}
							break;
						}
					}
					else if (tokenType != JsonToken.EndObject)
					{
						if (tokenType == JsonToken.EndArray)
						{
							if (!flag)
							{
								throw new Exception("Json read error");
							}
							if (string.IsNullOrEmpty(text))
							{
								throw new Exception("Json read error");
							}
							json.CollectedTargets[text] = list.ToArray();
							text = null;
							list.Clear();
							flag = false;
						}
					}
					else
					{
						num--;
					}
					if (num <= 0)
					{
						return;
					}
				}
				throw new Exception("Json read error");
			}

			public string Write()
			{
				JsonSerializer jsonSerializer = new JsonSerializer();
				string text;
				using (TextWriter textWriter = new StringWriterWithEncoding(Encoding.UTF8))
				{
					using (JsonWriter jsonWriter = new JsonTextWriter(textWriter))
					{
						jsonSerializer.Serialize(jsonWriter, this);
						text = textWriter.ToString();
					}
				}
				return text;
			}

			public readonly Dictionary<string, string[]> CollectedTargets = new Dictionary<string, string[]>();
		}
	}
}
