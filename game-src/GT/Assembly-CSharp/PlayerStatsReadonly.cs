using System;

[Serializable]
public readonly struct PlayerStatsReadonly
{
	public bool SwapInterval
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.SwapInterval);
		}
	}

	public bool HalfRefreshRate
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.HalfRefreshRate);
		}
	}

	public bool GPULevel
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.GPULevel);
		}
	}

	public bool CPULevel
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.CPULevel);
		}
	}

	public bool Headlock
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.Headlock);
		}
	}

	public bool HeadlockTranslationX
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.HeadlockTranslationX);
		}
	}

	public bool HeadlockTranslationY
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.HeadlockTranslationY);
		}
	}

	public bool HeadlockTranslationZ
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.HeadlockTranslationZ);
		}
	}

	public bool PhaseSyncAdditionalPadding
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.PhaseSyncAdditionalPadding);
		}
	}

	public bool PhaseSyncDelayOverride
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.PhaseSyncDelayOverride);
		}
	}

	public bool PhaseSyncPredictionTime
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.PhaseSyncPredictionTime);
		}
	}

	public bool PhaseSync
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.PhaseSync);
		}
	}

	public bool RefreshRate
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.RefreshRate);
		}
	}

	public bool PredictionTime
	{
		get
		{
			return this.SystemPropertiesFlags.HasFlag(SystemProperties.PredictionTime);
		}
	}

	public PlayerStatsReadonly(short ping, short fps, short targetFps, SystemProperties flags)
	{
		this.Ping = ping;
		this.FPS = fps;
		this.TargetFPS = targetFps;
		this.SystemPropertiesFlags = flags;
	}

	public readonly short Ping;

	public readonly short FPS;

	public readonly short TargetFPS;

	public readonly SystemProperties SystemPropertiesFlags;
}
