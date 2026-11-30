using System;
using GorillaExtensions;
using Steamworks;
using UnityEngine;

public class MothershipAuthenticator : MonoBehaviour, IGorillaSliceableSimple
{
	[RuntimeInitializeOnLoadMethod]
	private static void Init()
	{
		if (MothershipAuthenticator.Instance == null)
		{
			MothershipAuthenticator.Instance = null;
		}
	}

	public void Awake()
	{
		if (MothershipAuthenticator.Instance == null)
		{
			MothershipAuthenticator.Instance = this;
		}
		else if (MothershipAuthenticator.Instance != this)
		{
			Object.Destroy(base.gameObject);
		}
		if (!MothershipClientApiUnity.IsEnabled())
		{
			Debug.Log("Mothership is not enabled.");
			return;
		}
		if (MothershipAuthenticator.Instance.SteamAuthenticator == null)
		{
			MothershipAuthenticator.Instance.SteamAuthenticator = MothershipAuthenticator.Instance.gameObject.GetOrAddComponent<SteamAuthenticator>();
		}
		MothershipClientApiUnity.SetLogCallback(delegate(MothershipLogLevel level, string message)
		{
			LogType logType;
			switch (level)
			{
			case MothershipLogLevel.INFO:
				logType = LogType.Log;
				break;
			case MothershipLogLevel.WARN:
				logType = LogType.Warning;
				break;
			case MothershipLogLevel.ERROR:
				logType = LogType.Error;
				break;
			default:
				logType = LogType.Log;
				break;
			}
			PersistLog.Log(logType, message);
		});
		MothershipClientApiUnity.SetAuthRefreshedCallback(delegate(string id)
		{
			this.BeginLoginFlow();
		});
	}

	public void BeginLoginFlow()
	{
		Debug.Log("making login call");
		this.LogInWithSteam();
	}

	private void LogInWithInsecure()
	{
		MothershipClientApiUnity.LogInWithInsecure1(this.TestNickname, this.TestAccountId, delegate(LoginResponse LoginResponse)
		{
			Debug.Log("Logged in with Mothership Id " + LoginResponse.MothershipPlayerId);
			MothershipClientApiUnity.OpenNotificationsSocket();
			Action onLoginSuccess = this.OnLoginSuccess;
			if (onLoginSuccess == null)
			{
				return;
			}
			onLoginSuccess();
		}, delegate(MothershipError MothershipError, int errorCode)
		{
			Debug.LogError(string.Format("Failed to log in, error {0} trace ID: {1} status: {2} Mothership error code: {3}", new object[] { MothershipError.Message, MothershipError.TraceId, errorCode, MothershipError.MothershipErrorCode }));
			Action<int> onLoginAttemptFailure = this.OnLoginAttemptFailure;
			if (onLoginAttemptFailure != null)
			{
				onLoginAttemptFailure(1);
			}
			Action<string, string, string> onLoginFailure = this.OnLoginFailure;
			if (onLoginFailure == null)
			{
				return;
			}
			onLoginFailure(MothershipError.Message, MothershipError.MothershipErrorCode, MothershipError.TraceId);
		});
	}

	private void LogInWithSteam()
	{
		MothershipClientApiUnity.StartLoginWithSteam(delegate(PlayerSteamBeginLoginResponse resp)
		{
			Debug.Log(string.Format("Mothership: Steam Login started at {0}", DateTime.Now));
			string nonce = resp.Nonce;
			SteamAuthTicket ticketHandle = HAuthTicket.Invalid;
			Action<LoginResponse> <>9__4;
			Action<MothershipError, int> <>9__5;
			ticketHandle = this.SteamAuthenticator.GetAuthTicketForWebApi(nonce, delegate(string ticket)
			{
				Debug.Log(string.Format("Mothership: Attempting to complete login at {0}", DateTime.Now));
				string nonce2 = nonce;
				Action<LoginResponse> action;
				if ((action = <>9__4) == null)
				{
					action = (<>9__4 = delegate(LoginResponse successResp)
					{
						ticketHandle.Dispose();
						Debug.Log("Logged in to Mothership with Steam");
						MothershipClientApiUnity.OpenNotificationsSocket();
						Action onLoginSuccess = this.OnLoginSuccess;
						if (onLoginSuccess == null)
						{
							return;
						}
						onLoginSuccess();
					});
				}
				Action<MothershipError, int> action2;
				if ((action2 = <>9__5) == null)
				{
					action2 = (<>9__5 = delegate(MothershipError MothershipError, int errorCode)
					{
						ticketHandle.Dispose();
						Debug.LogError(string.Format("Couldn't log into Mothership with Steam error {0} trace ID: {1} status: {2} Mothership error code: {3}", new object[] { MothershipError.Message, MothershipError.TraceId, errorCode, MothershipError.MothershipErrorCode }));
						this.loginAttempts++;
						Action<int> onLoginAttemptFailure = this.OnLoginAttemptFailure;
						if (onLoginAttemptFailure != null)
						{
							onLoginAttemptFailure(this.loginAttempts);
						}
						if (MothershipError.StatusCode != 400 && this.loginAttempts < this.MaxLoginAttempts)
						{
							this.LogInWithSteam();
							return;
						}
						Action<string, string, string> onLoginFailure = this.OnLoginFailure;
						if (onLoginFailure == null)
						{
							return;
						}
						onLoginFailure(MothershipError.Message, MothershipError.MothershipErrorCode, MothershipError.TraceId);
					});
				}
				MothershipClientApiUnity.CompleteLoginWithSteam(nonce2, ticket, action, action2);
			}, delegate(EResult error)
			{
				string text = string.Format("Couldn't get an auth ticket for logging into Mothership with Steam: {0}", error);
				Debug.LogError(text);
				Action<int> onLoginAttemptFailure2 = this.OnLoginAttemptFailure;
				if (onLoginAttemptFailure2 != null)
				{
					onLoginAttemptFailure2(1);
				}
				Action<string, string, string> onLoginFailure2 = this.OnLoginFailure;
				if (onLoginFailure2 == null)
				{
					return;
				}
				onLoginFailure2(text, "", "");
			});
		}, delegate(MothershipError MothershipError, int errorCode)
		{
			Debug.LogError(string.Format("Couldn't start Mothership auth for Steam error {0} trace ID: {1} status: {2} Mothership error code: {3}", new object[] { MothershipError.Message, MothershipError.TraceId, errorCode, MothershipError.MothershipErrorCode }));
			Action<int> onLoginAttemptFailure3 = this.OnLoginAttemptFailure;
			if (onLoginAttemptFailure3 != null)
			{
				onLoginAttemptFailure3(1);
			}
			Action<string, string, string> onLoginFailure3 = this.OnLoginFailure;
			if (onLoginFailure3 == null)
			{
				return;
			}
			onLoginFailure3(MothershipError.Message, MothershipError.MothershipErrorCode, MothershipError.TraceId);
		});
	}

	public void OnEnable()
	{
		if (MothershipClientApiUnity.IsEnabled())
		{
			GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
			this.lastSliceUpdateTime = Time.unscaledTimeAsDouble;
		}
	}

	public void OnDisable()
	{
		if (MothershipClientApiUnity.IsEnabled())
		{
			GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
		}
	}

	public void SliceUpdate()
	{
		double unscaledTimeAsDouble = Time.unscaledTimeAsDouble;
		float num = (float)(unscaledTimeAsDouble - this.lastSliceUpdateTime);
		this.lastSliceUpdateTime = unscaledTimeAsDouble;
		MothershipClientApiUnity.Tick(num);
	}

	public static volatile MothershipAuthenticator Instance;

	public MetaAuthenticator MetaAuthenticator;

	public SteamAuthenticator SteamAuthenticator;

	public string TestNickname;

	public string TestAccountId;

	public bool UseConstantTestAccountId;

	private int loginAttempts;

	public int MaxLoginAttempts = 5;

	public Action OnLoginSuccess;

	public Action<string, string, string> OnLoginFailure;

	public Action<int> OnLoginAttemptFailure;

	private double lastSliceUpdateTime;
}
