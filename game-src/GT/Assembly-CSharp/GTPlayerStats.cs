using System;
using GorillaTag;
using Photon.Pun;
using UnityEngine;
using UnityEngine.XR;
using Utilities;

public class GTPlayerStats : MonoBehaviourPostTick
{
	public static short Ping { get; private set; }

	public static short FPS { get; private set; }

	public static short TargetFPS { get; private set; }

	public static SystemProperties SystemPropertiesFlags
	{
		get
		{
			return GTPlayerStats.s_systemPropertiesFlags;
		}
		private set
		{
			GTPlayerStats.s_systemPropertiesFlags = value;
		}
	}

	public static long GetPackedValues()
	{
		return (long)(0UL | (ulong)((ushort)GTPlayerStats.Ping) | ((ulong)((ushort)GTPlayerStats.FPS) << 16) | ((ulong)((ushort)GTPlayerStats.TargetFPS) << 32));
	}

	public static PlayerStatsReadonly UnPackValues(long values, int flags)
	{
		short num = (short)values;
		short num2 = (short)(values >> 16);
		short num3 = (short)(values >> 32);
		return new PlayerStatsReadonly(num, num2, num3, (SystemProperties)flags);
	}

	private void Awake()
	{
		this.m_periodicUpdate.callback = new Action(this.DelayedUpdate);
	}

	public override void OnEnable()
	{
		this.m_periodicUpdate.Start();
		this.DelayedUpdate();
	}

	public override void OnDisable()
	{
		this.m_periodicUpdate.Stop();
	}

	public override void PostTick()
	{
	}

	private void DelayedUpdate()
	{
		float smoothDeltaTime = Time.smoothDeltaTime;
		if (smoothDeltaTime > 0f)
		{
			float num = 1f / smoothDeltaTime;
			this.m_fps.AddSample(num);
		}
		GTPlayerStats.FPS = (short)Mathf.RoundToInt(this.m_fps.Average);
		short fps = GTPlayerStats.FPS;
		int fps_THRESHOLD = DebugHudStats.FPS_THRESHOLD;
		int num2 = 0;
		if (PhotonNetwork.IsConnectedAndReady)
		{
			num2 = PhotonNetwork.GetPing();
		}
		this.m_ping.AddSample(num2);
		GTPlayerStats.Ping = (short)this.m_ping.Average;
		GTPlayerStats.TargetFPS = (short)Screen.currentResolution.refreshRateRatio.value;
		if (!XRSettings.enabled)
		{
			int vSyncCount = QualitySettings.vSyncCount;
			if (vSyncCount > 0)
			{
				GTPlayerStats.TargetFPS /= (short)vSyncCount;
				return;
			}
			if (Application.targetFrameRate < 0)
			{
				GTPlayerStats.TargetFPS = -1;
			}
		}
	}

	private static SystemProperties s_systemPropertiesFlags;

	private FloatAverages m_fps = new FloatAverages(30);

	private IntAverages m_ping = new IntAverages(10);

	private TickSystemTimer m_periodicUpdate = new TickSystemTimer(0.1f);
}
