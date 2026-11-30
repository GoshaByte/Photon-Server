using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using SynthesisvrArcade;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using WebSocketSharp;

public class SynthesisArcadeObject : MonoBehaviour
{
	public static SynthesisArcadeObject Instance
	{
		get
		{
			return SynthesisArcadeObject._instance;
		}
	}

	public string ReadCommandLineArgument(string name)
	{
		string[] commandLineArgs = Environment.GetCommandLineArgs();
		for (int i = 0; i < commandLineArgs.Length; i++)
		{
			if (commandLineArgs[i] == name && commandLineArgs.Length > i + 1)
			{
				return commandLineArgs[i + 1];
			}
		}
		return null;
	}

	internal void processLiveCommand(string message)
	{
		string[] array = message.Split(new string[] { " " }, 2, StringSplitOptions.None);
		this.processLiveCommand(array[0], array[1]);
	}

	internal void processLiveCommand(string interactionname, string args)
	{
		List<SynthesisUdpCommand> list = this.commandDefinitions.FindAll((SynthesisUdpCommand el) => el.commandName == interactionname);
		if (list.Count > 0)
		{
			list.ForEach(delegate(SynthesisUdpCommand cmd)
			{
				cmd.extraArgs = ((args != null) ? args : "");
				SynthesisArcadeObject.udpQueue.Enqueue(cmd);
			});
			return;
		}
		this.fallbackCommandProcessor.Invoke(interactionname, args);
	}

	internal void processUnknownLiveCommand(string command, string args)
	{
		Debug.LogWarning("[" + this.TAG + "] Unknown Live Interactions Command: " + command);
	}

	internal void SynthesisUdpReceived(IAsyncResult ar)
	{
		IPEndPoint ipendPoint = new IPEndPoint(IPAddress.Any, 0);
		byte[] array;
		try
		{
			array = this.synthesisUdpListener.EndReceive(ar, ref ipendPoint);
			if (array.Length == 0)
			{
				return;
			}
			this.synthesisUdpListener.BeginReceive(new AsyncCallback(this.SynthesisUdpReceived), null);
		}
		catch (ObjectDisposedException ex)
		{
			try
			{
				Debug.Log("[" + this.TAG + "] Port listening failed. Retry / " + ex.Message);
				this.synthesisUdpListener.BeginReceive(new AsyncCallback(this.SynthesisUdpReceived), null);
			}
			catch
			{
			}
			return;
		}
		string @string = Encoding.UTF8.GetString(array);
		SynthesisArcadeObject._instance.processLiveCommand(@string);
	}

	internal void StartSynthesisUdpListener()
	{
		this.synthesisUdpListener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
		this.synthesisUdpListener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, true);
		this.synthesisUdpListener.ExclusiveAddressUse = false;
		this.synthesisUdpListener.Client.EnableBroadcast = true;
		this.synthesisUdpListener.EnableBroadcast = true;
		this.synthesisUdpListener.Client.Bind(this.localUdpEndpoint);
		this.synthesisUdpListener.BeginReceive(new AsyncCallback(this.SynthesisUdpReceived), null);
		Debug.Log("[" + this.TAG + "] Step1/Listening on UDP port " + this.udpPort.ToString());
	}

	public void UdpHelloWorld(string args)
	{
		Debug.Log("[" + this.TAG + "] Hello World -> " + args);
	}

	private void OnApplicationPause(bool pauseStatus)
	{
	}

	private void Update()
	{
		if (this.quitGame)
		{
			Debug.Log("[" + this.TAG + "] SynthesisVR stopping the game");
			Application.Quit();
		}
		else if (this.webSocketClientAddress != null && this.webSocketClientAddress.Length > 5 && (SynthesisArcadeObject.wsclient == null || SynthesisArcadeObject.wsclient.ReadyState == WebSocketState.Closed || SynthesisArcadeObject.wsclient.ReadyState == WebSocketState.Closing))
		{
			this.ConnectToWebSocket();
		}
		while (SynthesisArcadeObject.udpQueue.Count > 0)
		{
			SynthesisUdpCommand synthesisUdpCommand = SynthesisArcadeObject.udpQueue.Dequeue();
			if (synthesisUdpCommand.EventReceiver.GetPersistentEventCount() == 0)
			{
				UnityEvent<string> eventReceiver = synthesisUdpCommand.EventReceiver;
				if (eventReceiver != null)
				{
					eventReceiver.Invoke(synthesisUdpCommand.extraArgs);
				}
			}
			else
			{
				for (int i = 0; i < synthesisUdpCommand.EventReceiver.GetPersistentEventCount(); i++)
				{
					try
					{
						if (synthesisUdpCommand.extraArgs.Trim().Length == 0)
						{
							synthesisUdpCommand.EventReceiver.Invoke("");
						}
						else if (synthesisUdpCommand.EventReceiver.GetPersistentEventCount() > 0)
						{
							string persistentMethodName = synthesisUdpCommand.EventReceiver.GetPersistentMethodName(i);
							if (persistentMethodName != null)
							{
								((MonoBehaviour)synthesisUdpCommand.EventReceiver.GetPersistentTarget(i)).SendMessage(persistentMethodName, synthesisUdpCommand.extraArgs);
							}
						}
					}
					catch (Exception ex)
					{
						Debug.Log("[" + this.TAG + "] ERROR => " + ex.Message);
					}
				}
			}
		}
	}

	private void OnDestroy()
	{
		try
		{
			SynthesisColumns synthesisColumns;
			if (SynthesisArcadeObject._instance == this && SynthesisArcadeObject._instance.TryGetComponent<SynthesisColumns>(out synthesisColumns))
			{
				SceneManager.sceneLoaded -= synthesisColumns.HandleSceneLoaded;
			}
			if (SynthesisArcadeObject.wsclient != null && SynthesisArcadeObject.wsclient.ReadyState == WebSocketState.Open)
			{
				SynthesisArcadeObject.wsclient.Close();
			}
		}
		catch
		{
		}
		if (this.enableLiveInteractions)
		{
			try
			{
				if (this.synthesisUdpListener.Client != null)
				{
					this.synthesisUdpListener.Close();
				}
			}
			catch
			{
			}
		}
	}

	private void Start()
	{
		if (SynthesisArcadeObject._instance != null && SynthesisArcadeObject._instance != this)
		{
			Object.Destroy(base.gameObject);
		}
		else
		{
			SynthesisArcadeObject._instance = this;
		}
		bool flag = false;
		string text = Application.dataPath + "\\" + (Application.isEditor ? "Plugins" : "Managed") + "\\arcade_success.dll";
		Type type = Type.GetType("SynthesisvrArcade.ArcadeFactory");
		if (Application.isEditor)
		{
			Debug.Log("[" + this.TAG + "] DLL FILE HASH - " + this.filehash(Application.dataPath + "/SynthesisVR/SDK/arcade_success.dll"));
		}
		else if (!File.Exists(text) && flag && type != null)
		{
			Debug.Log("[" + this.TAG + "] This is an IL2CPP build");
		}
		else if (!this.filehash(text).Equals("65958aba4e88155682dab8ea50244793"))
		{
			Debug.LogError("[" + this.TAG + "] BAD DLL FILE");
			this.quitGame = true;
		}
		if (!this.quitGame)
		{
			Object.DontDestroyOnLoad(SynthesisArcadeObject._instance);
			SynthesisColumns svrColumnsManager;
			if (SynthesisArcadeObject._instance.TryGetComponent<SynthesisColumns>(out svrColumnsManager))
			{
				svrColumnsManager.AutoAssignFromResources();
				string text2 = this.ReadCommandLineArgument("-svrcolumns") ?? "{}";
				if (text2.StartsWith("file_"))
				{
					text2 = svrColumnsManager.readColumnsFromJsonFile(SynthesisArcadeObject.Instance);
				}
				try
				{
					svrColumnsManager.LoadLayoutFromJson(text2);
					if (!this.enableLiveInteractions)
					{
						this.enableLiveInteractions = true;
					}
					bool flag2 = false;
					using (List<SynthesisUdpCommand>.Enumerator enumerator = this.commandDefinitions.GetEnumerator())
					{
						while (enumerator.MoveNext())
						{
							if (enumerator.Current.commandName == "svrreloadcolumns")
							{
								flag2 = true;
								break;
							}
						}
					}
					if (!flag2)
					{
						SynthesisUdpCommand synthesisUdpCommand = new SynthesisUdpCommand
						{
							commandName = "svrreloadcolumns",
							EventReceiver = new UnityEvent<string>(),
							extraArgs = ""
						};
						synthesisUdpCommand.EventReceiver.AddListener(delegate(string json)
						{
							if (string.IsNullOrWhiteSpace(json))
							{
								json = "1";
							}
							try
							{
								if (json == "1")
								{
									json = svrColumnsManager.readColumnsFromJsonFile(SynthesisArcadeObject.Instance);
								}
								svrColumnsManager.LoadLayoutFromJson(json);
								Debug.Log("[Columns] Layout reloaded via svrreloadcolumns");
							}
							catch (Exception ex2)
							{
								Debug.LogError("[Columns] Failed to load layout: " + ex2.Message);
							}
						});
						if (this.commandDefinitions == null)
						{
							this.commandDefinitions = new List<SynthesisUdpCommand>();
						}
						this.commandDefinitions.Add(synthesisUdpCommand);
					}
				}
				catch (Exception ex)
				{
					Debug.LogError("[" + this.TAG + "] [COLUMNS_JSON_ERROR/3] => " + ex.Message);
				}
				svrColumnsManager._mpb = new MaterialPropertyBlock();
				SceneManager.sceneLoaded += svrColumnsManager.HandleSceneLoaded;
			}
			this.co = base.StartCoroutine(this.EnableLicensingCheckTask());
			this.webSocketClientAddress = this.ReadCommandLineArgument("wsaddr");
			this.synthesisFlags = new List<string>((this.ReadCommandLineArgument("-svrflags") ?? "").ToLowerInvariant().Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
			Debug.Log("[" + this.TAG + "] webSocketClientAddress = " + this.webSocketClientAddress);
		}
	}

	private void ConnectToWebSocket()
	{
		TimeSpan timeSpan = DateTime.UtcNow - new DateTime(1970, 1, 1);
		if (this.webSocketClientAddress != null && this.webSocketClientAddress.Length > 5 && (SynthesisArcadeObject.wsclient == null || SynthesisArcadeObject.wsclient.ReadyState == WebSocketState.Closed || SynthesisArcadeObject.wsclient.ReadyState == WebSocketState.Closing) && timeSpan.TotalMilliseconds - this.webSocketLastConnectionAttemptEpoch >= 1000.0)
		{
			string text = this.webSocketClientAddress.Replace("#^epoch^#", timeSpan.TotalMilliseconds.ToString());
			Debug.Log("[" + this.TAG + "] webSocketClientAddress_Connect = " + text);
			SynthesisArcadeObject.wsclient = new WebSocket(text, Array.Empty<string>());
			SynthesisArcadeObject.wsclient.OnMessage += this.Wsclient_OnMessage;
			SynthesisArcadeObject.wsclient.OnError += this.Wsclient_OnError;
			SynthesisArcadeObject.wsclient.OnClose += new EventHandler<CloseEventArgs>(this.Wsclient_OnClose);
			SynthesisArcadeObject.wsclient.OnOpen += this.Wsclient_OnOpen;
			this.webSocketLastConnectionAttemptEpoch = timeSpan.TotalMilliseconds;
			SynthesisArcadeObject.wsclient.ConnectAsync();
		}
	}

	internal void WebsocketBroadcast(string sendmsg)
	{
		SynthesisArcadeObject.wsclient.SendAsync(sendmsg, new Action<bool>(SynthesisArcadeObject.onWsSend));
	}

	internal bool StartMultiplayerSynchronization(Action<string> callbackAction, string syncType)
	{
		try
		{
			if (SynthesisArcadeObject.wsclient != null && SynthesisArcadeObject.wsclient.ReadyState == WebSocketState.Open)
			{
				WsProxyMessage wsProxyMessage = new WsProxyMessage
				{
					action = WS_PROXY_ACTIONS.AWAIT_SYNCHRONIZATION,
					arguments = syncType
				};
				if (callbackAction != null)
				{
					this.synchronizationAction = callbackAction;
				}
				SynthesisArcadeObject.wsclient.SendAsync(JsonUtility.ToJson(wsProxyMessage), new Action<bool>(SynthesisArcadeObject.onWsSend));
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("[" + this.TAG + "] [StartMultiplayerSynchronizationException] => " + ex.Message);
		}
		return false;
	}

	internal bool CancelMultiplayerSynchronization(string syncType)
	{
		try
		{
			if (SynthesisArcadeObject.wsclient != null && SynthesisArcadeObject.wsclient.ReadyState == WebSocketState.Open)
			{
				WsProxyMessage wsProxyMessage = new WsProxyMessage
				{
					action = WS_PROXY_ACTIONS.CANCEL_AWAIT_SYNCHRONIZATION,
					arguments = syncType
				};
				this.synchronizationAction = null;
				SynthesisArcadeObject.wsclient.SendAsync(JsonUtility.ToJson(wsProxyMessage), new Action<bool>(SynthesisArcadeObject.onWsSend));
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("[" + this.TAG + "] [StartMultiplayerSynchronizationException] => " + ex.Message);
		}
		return false;
	}

	private void Wsclient_OnMessage(object sender, MessageEventArgs e)
	{
		string text = Encoding.UTF8.GetString(e.RawData).Trim();
		if (text.StartsWith("{") && text.Trim().EndsWith("}"))
		{
			try
			{
				WsProxyMessage wsProxyMessage = JsonUtility.FromJson<WsProxyMessage>(text);
				if (wsProxyMessage.action == WS_PROXY_ACTIONS.SYNCHRONIZED)
				{
					if (this.synchronizationAction != null)
					{
						this.synchronizationAction(wsProxyMessage.arguments);
					}
				}
				else
				{
					this.processLiveCommand(wsProxyMessage.interactionName, wsProxyMessage.arguments);
				}
			}
			catch (Exception ex)
			{
				Debug.LogError(string.Concat(new string[] { "[", this.TAG, "] [WEBSOCKET_EXCEPTION->] ERROR Parsing JSON [", text, "] => ", ex.Message }));
			}
		}
	}

	private void Wsclient_OnOpen(object sender, EventArgs e)
	{
	}

	private static void onWsSend(bool status)
	{
	}

	private void Wsclient_OnError(object sender, ErrorEventArgs e)
	{
		Debug.LogError("[" + this.TAG + "] [WEBSOCKET_ONERROR] " + e.Message);
	}

	private void Wsclient_OnClose(object sender, EventArgs e)
	{
		Debug.LogError("[" + this.TAG + "] [WEBSOCKET_ONCLOSE]");
	}

	private IEnumerator EnableLicensingCheckTask()
	{
		this.svrInterfaceWin = ArcadeFactory.Synthesis();
		if (this.enableLiveInteractions)
		{
			this.synthesisUdpListener = new UdpClient();
			this.localUdpEndpoint = new IPEndPoint(IPAddress.Loopback, this.udpPort);
			this.fallbackCommandProcessor.AddListener(new UnityAction<string, string>(this.processUnknownLiveCommand));
			this.StartSynthesisUdpListener();
		}
		bool flag = !Application.isEditor || !this.disableSynthesisDRMInUnityEditor;
		if (flag && !this.synthesisCdnBuild && this.svrInterfaceWin != null && !this.svrInterfaceWin.IsSynthesisVRStation())
		{
			flag = false;
		}
		if (flag)
		{
			if (this.svrInterfaceWin != null)
			{
				this.allowEnteringTheLoop = true;
				this.svrInterfaceWin.Init(this.synthesisGameId, 1);
			}
			while (this.allowEnteringTheLoop)
			{
				SynthesisArcadeObject.<>c__DisplayClass46_0 CS$<>8__locals1 = new SynthesisArcadeObject.<>c__DisplayClass46_0();
				yield return new WaitForSecondsRealtime(1f);
				CS$<>8__locals1.checkTask = null;
				if (this.svrInterfaceWin != null && (!this.synthesisFlags.Contains("relaxed") || this.successfulDrmChecks <= 30) && (!this.synthesisFlags.Contains("chill") || this.successfulDrmChecks <= 5))
				{
					CS$<>8__locals1.checkTask = Task.Run<int>(() => this.svrInterfaceWin.CheckInMode());
					yield return new WaitUntil(() => CS$<>8__locals1.checkTask.IsCompleted);
					if (CS$<>8__locals1.checkTask.IsFaulted)
					{
						Debug.LogError(string.Format("[{0}] Task threw: {1}", this.TAG, CS$<>8__locals1.checkTask.Exception.Flatten().InnerException));
						continue;
					}
					int result = CS$<>8__locals1.checkTask.Result;
					if (result == 0)
					{
						this.successfulDrmChecks++;
					}
					else
					{
						this.successfulDrmChecks = 0;
					}
					if (result > 1)
					{
						Debug.Log(string.Concat(new string[]
						{
							"[",
							this.TAG,
							"] Check=",
							result.ToString(),
							this.synthesisFlags.Contains("debug") ? (" || Debug=" + this.svrInterfaceWin.DebugString()) : ""
						}));
					}
					if (!Application.isEditor && result >= 30)
					{
						this.allowEnteringTheLoop = false;
					}
				}
				CS$<>8__locals1 = null;
			}
			this.quitGame = true;
		}
		yield break;
	}

	protected string filehash(string fileName)
	{
		if (!File.Exists(fileName))
		{
			return "";
		}
		try
		{
			using (MD5 md = MD5.Create())
			{
				using (FileStream fileStream = File.OpenRead(fileName))
				{
					return BitConverter.ToString(md.ComputeHash(fileStream)).Replace("-", string.Empty).ToLowerInvariant();
				}
			}
		}
		catch
		{
			Application.Quit();
		}
		return "";
	}

	public bool AddToLeaderboard(string data)
	{
		Debug.Log("[" + this.TAG + "] Leaderboard Data -> " + data);
		bool flag = false;
		if (this.svrInterfaceWin != null)
		{
			flag = this.svrInterfaceWin.AddToLeaderboard(data);
		}
		return flag;
	}

	public int sessionSecondsLeft()
	{
		int num = 1;
		if (this.svrInterfaceWin != null)
		{
			num = this.svrInterfaceWin.getSessionSecondsLeft();
		}
		return num;
	}

	public bool resetBillingSession()
	{
		Debug.Log("[" + this.TAG + "] Reset PPM Session");
		bool flag = false;
		if (this.svrInterfaceWin != null)
		{
			flag = this.svrInterfaceWin.ResetBillingSession(this.synthesisGameId);
		}
		return flag;
	}

	public void setEngineData(string _key, string _value)
	{
		Debug.Log(string.Concat(new string[] { "[", this.TAG, "] Set[", _key, "][", _value, "]" }));
		this.svrInterfaceWin.setKeyValue(_key, _value);
	}

	public void excludeFromDefaultBilling()
	{
		Debug.Log("[" + this.TAG + "] Stop Default Billing Logic");
		if (this.svrInterfaceWin != null)
		{
			this.manualPpmTracking = true;
			this.svrInterfaceWin.excludeFromBilling(true);
		}
	}

	public bool startManualPpmTracking()
	{
		Debug.Log("[" + this.TAG + "] Start PPM Tracking");
		this.excludeFromDefaultBilling();
		if (this.manualPpmTracking)
		{
			this.manualPpmTracking = this.svrInterfaceWin.timeTracking("start");
			if (!this.manualPpmTracking)
			{
				this.svrInterfaceWin.excludeFromBilling(false);
			}
		}
		return this.manualPpmTracking;
	}

	public bool stopManualPpmTracking()
	{
		Debug.Log("[" + this.TAG + "] Stop PPM Tracking");
		if (this.manualPpmTracking)
		{
			if (this.svrInterfaceWin != null)
			{
				this.manualPpmTracking = this.svrInterfaceWin.timeTracking("end");
			}
			if (this.manualPpmTracking)
			{
				this.manualPpmTracking = false;
			}
		}
		return this.manualPpmTracking;
	}

	public string AndroidConfigFileRead(string filename)
	{
		return "";
	}

	public bool AndroidConfigFileWrite(string filename, string content)
	{
		return false;
	}

	internal string TAG = "SynthesisVRArcadeObject";

	internal static SynthesisArcadeObject _instance;

	private Coroutine co;

	public string synthesisGameId;

	public bool synthesisCdnBuild = true;

	public bool disableSynthesisDRMInUnityEditor = true;

	private bool quitGame;

	private bool manualPpmTracking;

	private string webSocketClientAddress = "";

	private double webSocketLastConnectionAttemptEpoch;

	private Action<string> synchronizationAction;

	private List<string> synthesisFlags = new List<string>();

	private int successfulDrmChecks;

	public bool enableLiveInteractions;

	[Range(1000f, 65535f)]
	public int udpPort = 23232;

	internal static volatile Queue<SynthesisUdpCommand> udpQueue = new Queue<SynthesisUdpCommand>();

	public List<SynthesisUdpCommand> commandDefinitions;

	public UnityEvent<string, string> fallbackCommandProcessor = new UnityEvent<string, string>();

	internal static WebSocket wsclient;

	private ArcadeInterface svrInterfaceWin;

	private UdpClient synthesisUdpListener;

	private IPEndPoint localUdpEndpoint;

	internal bool allowEnteringTheLoop;

	private enum DRM_VERIFICATION_MODE
	{
		DEFAULT,
		WEB
	}
}
