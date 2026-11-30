using System;
using UnityEngine;
using UnityEngine.Events;

public class TeleportStationTappable : Tappable
{
	private void Start()
	{
		this._teleportStationRef.TryResolve<TeleportStation>(out this._teleportStation);
		this._firstPersonEffect.SetActive(false);
		this._thirdPersonEffectStart.SetActive(false);
		this._thirdPersonEffectEnd.SetActive(false);
		TeleportStationManager.Initialize(this._firstPersonEffect, this._thirdPersonEffectStart, this._thirdPersonEffectEnd);
	}

	public override void OnTapLocal(float tapStrength, float tapTime, PhotonMessageInfoWrapped sender)
	{
		if (this._teleportStation == null)
		{
			GTDev.LogWarning<string>("TeleportStation is null!", null);
			return;
		}
		if (sender.Sender != null && VRRig.LocalRig.Creator != sender.Sender)
		{
			RigContainer rigContainer;
			if (VRRigCache.Instance.TryGetVrrig(sender.Sender, out rigContainer) && FXSystem.CheckCallSpam(rigContainer.Rig.fxSettings, 13, sender.SentServerTime))
			{
				this._teleportStation.Attempt3PTeleport(sender);
				UnityEvent on3PTeleport = this._on3PTeleport;
				if (on3PTeleport == null)
				{
					return;
				}
				on3PTeleport.Invoke();
			}
			return;
		}
		this._teleportStation.Attempt1PTeleport(sender);
		UnityEvent on1PTeleport = this._on1PTeleport;
		if (on1PTeleport == null)
		{
			return;
		}
		on1PTeleport.Invoke();
	}

	[SerializeField]
	private XSceneRef _teleportStationRef;

	private TeleportStation _teleportStation;

	[Space]
	[SerializeField]
	private GameObject _firstPersonEffect;

	[SerializeField]
	private GameObject _thirdPersonEffectStart;

	[SerializeField]
	private GameObject _thirdPersonEffectEnd;

	[SerializeField]
	private UnityEvent _on3PTeleport;

	[SerializeField]
	private UnityEvent _on1PTeleport;
}
