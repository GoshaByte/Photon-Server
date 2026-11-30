using System;
using System.Collections;
using Photon.Voice.Unity;
using UnityEngine;

namespace GorillaTag.Audio
{
	public class GTRecorder : Recorder, ITickSystemPost
	{
		public bool PostTickRunning { get; set; }

		private void OnEnable()
		{
			TickSystem<object>.AddPostTickCallback(this);
		}

		private void OnDisable()
		{
			TickSystem<object>.RemovePostTickCallback(this);
		}

		protected override MicWrapper CreateMicWrapper(string micDev, int samplingRateInt, VoiceLogger logger)
		{
			micDev = GTRecorder.GetPreferredUnityMicDevice(micDev);
			samplingRateInt = GTRecorder.ClampToDeviceCaps(micDev, samplingRateInt);
			this._micWrapper = new GTMicWrapper(micDev, samplingRateInt, this.AllowPitchAdjustment, this.PitchAdjustment, this.AllowVolumeAdjustment, this.VolumeAdjustment, logger);
			return this._micWrapper;
		}

		public static string GetPreferredUnityMicDevice(string fallback)
		{
			return fallback;
		}

		private static bool IsLinkHeadsetMic(string device)
		{
			return !string.IsNullOrEmpty(device) && device.IndexOf("Virtual Audio Device", StringComparison.OrdinalIgnoreCase) >= 0 && (device.IndexOf("Oculus", StringComparison.OrdinalIgnoreCase) >= 0 || device.IndexOf("Meta", StringComparison.OrdinalIgnoreCase) >= 0);
		}

		private static int ClampToDeviceCaps(string micDev, int suggestedFrequency)
		{
			if (!string.IsNullOrEmpty(micDev) && Array.IndexOf<string>(UnityMicrophone.devices, micDev) < 0)
			{
				micDev = null;
			}
			int num;
			int num2;
			UnityMicrophone.GetDeviceCaps(micDev, out num, out num2);
			if (suggestedFrequency < num || (num2 != 0 && suggestedFrequency > num2))
			{
				return num2;
			}
			return suggestedFrequency;
		}

		private IEnumerator DoTestEcho()
		{
			base.DebugEchoMode = true;
			yield return new WaitForSeconds(this.DebugEchoLength);
			base.DebugEchoMode = false;
			yield return null;
			this._testEchoCoroutine = null;
			yield break;
		}

		public void PostTick()
		{
			if (this._micWrapper != null)
			{
				this._micWrapper.UpdateWrapper(this.AllowPitchAdjustment, this.PitchAdjustment, this.AllowVolumeAdjustment, this.VolumeAdjustment);
			}
		}

		public bool AllowPitchAdjustment;

		public float PitchAdjustment = 1f;

		public bool AllowVolumeAdjustment;

		public float VolumeAdjustment = 1f;

		public float DebugEchoLength = 5f;

		private GTMicWrapper _micWrapper;

		private Coroutine _testEchoCoroutine;
	}
}
