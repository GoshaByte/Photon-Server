using System;

[Flags]
public enum SystemProperties
{
	SwapInterval = 1,
	HalfRefreshRate = 2,
	GPULevel = 4,
	CPULevel = 8,
	Headlock = 16,
	HeadlockTranslationX = 32,
	HeadlockTranslationY = 64,
	HeadlockTranslationZ = 128,
	PhaseSyncAdditionalPadding = 256,
	PhaseSyncDelayOverride = 512,
	PhaseSyncPredictionTime = 1024,
	PhaseSync = 2048,
	RefreshRate = 4096,
	PredictionTime = 8192
}
