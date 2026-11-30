using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.Events;

public class RigEventVolume : MonoBehaviour
{
	public VRRig[] Rigs
	{
		get
		{
			return this.rigs.ToArray();
		}
	}

	public int RigCount
	{
		get
		{
			return this.gameObjects.Keys.Count;
		}
	}

	public bool LocalRigPresent
	{
		get
		{
			return this.localRigPresent;
		}
	}

	public event Action OnCountChanged;

	private void OnEnable()
	{
		if (this.mode != RigEventVolume.Mode.RELATIVE)
		{
			NetworkSystem.Instance.OnPlayerLeft += this.OnNetLeft;
			return;
		}
		if (this.rigCollection != null)
		{
			VRRigCollection vrrigCollection = this.rigCollection;
			vrrigCollection.playerEnteredCollection = (Action<RigContainer>)Delegate.Combine(vrrigCollection.playerEnteredCollection, new Action<RigContainer>(this.OnJoined));
			VRRigCollection vrrigCollection2 = this.rigCollection;
			vrrigCollection2.playerLeftCollection = (Action<RigContainer>)Delegate.Combine(vrrigCollection2.playerLeftCollection, new Action<RigContainer>(this.OnLeft));
			return;
		}
		NetworkSystem.Instance.OnPlayerJoined += this.OnNetJoined;
		NetworkSystem.Instance.OnPlayerLeft += this.OnNetLeft;
	}

	private void OnDisable()
	{
		if (this.mode == RigEventVolume.Mode.RELATIVE)
		{
			if (this.rigCollection != null)
			{
				VRRigCollection vrrigCollection = this.rigCollection;
				vrrigCollection.playerEnteredCollection = (Action<RigContainer>)Delegate.Remove(vrrigCollection.playerEnteredCollection, new Action<RigContainer>(this.OnJoined));
				VRRigCollection vrrigCollection2 = this.rigCollection;
				vrrigCollection2.playerLeftCollection = (Action<RigContainer>)Delegate.Remove(vrrigCollection2.playerLeftCollection, new Action<RigContainer>(this.OnLeft));
			}
			else
			{
				NetworkSystem.Instance.OnPlayerJoined -= this.OnNetJoined;
				NetworkSystem.Instance.OnPlayerLeft -= this.OnNetLeft;
			}
		}
		else
		{
			NetworkSystem.Instance.OnPlayerLeft -= this.OnNetLeft;
		}
		RigEventVolumeTrigger[] array = new RigEventVolumeTrigger[this.gameObjects.Count];
		this.gameObjects.Keys.CopyTo(array, 0);
		for (int i = 0; i < array.Length; i++)
		{
			this.HandleRigExit(array[i], array[i].Rig);
		}
	}

	private void OnNetJoined(NetPlayer np)
	{
		int num = (int)((PhotonNetwork.CurrentRoom == null) ? 1 : PhotonNetwork.CurrentRoom.PlayerCount);
		this.countChanged(this.gameObjects.Count, this.gameObjects.Count, num - 1, num);
	}

	private void OnNetLeft(NetPlayer np)
	{
		foreach (VRRig vrrig in VRRigCache.AllRigs)
		{
			if (vrrig.creator == np && this.rigs.Contains(vrrig))
			{
				RigEventVolumeTrigger rigEventVolumeTrigger = null;
				foreach (RigEventVolumeTrigger rigEventVolumeTrigger2 in this.gameObjects.Keys)
				{
					if (rigEventVolumeTrigger2.Rig == vrrig)
					{
						rigEventVolumeTrigger = rigEventVolumeTrigger2;
						break;
					}
				}
				this.HandleRigExit(rigEventVolumeTrigger, vrrig);
			}
		}
		if (this.mode == RigEventVolume.Mode.RELATIVE)
		{
			int num = (int)((PhotonNetwork.CurrentRoom == null) ? 1 : PhotonNetwork.CurrentRoom.PlayerCount);
			this.countChanged(this.gameObjects.Count, this.gameObjects.Count, num + 1, num);
		}
	}

	private void OnJoined(RigContainer rc)
	{
		int num = ((this.rigCollection == null) ? 1 : this.rigCollection.Rigs.Count);
		this.countChanged(this.gameObjects.Count, this.gameObjects.Count, num - 1, num);
	}

	private void OnLeft(RigContainer rc)
	{
		int num = ((this.rigCollection == null) ? 1 : this.rigCollection.Rigs.Count);
		this.countChanged(this.gameObjects.Count, this.gameObjects.Count, num + 1, num);
	}

	private void OnTriggerEnter(Collider other)
	{
		RigEventVolumeTrigger rigEventVolumeTrigger;
		if (other.gameObject.TryGetComponent<RigEventVolumeTrigger>(out rigEventVolumeTrigger))
		{
			if (!this.gameObjects.ContainsKey(rigEventVolumeTrigger))
			{
				this.gameObjects.Add(rigEventVolumeTrigger, 0);
				this.rigs.Add(rigEventVolumeTrigger.Rig);
				UnityEvent<VRRig> rigEnters = this.RigEnters;
				if (rigEnters != null)
				{
					rigEnters.Invoke(rigEventVolumeTrigger.Rig);
				}
				if (rigEventVolumeTrigger.Rig == VRRig.LocalRig)
				{
					UnityEvent<VRRig> localRigEnters = this.LocalRigEnters;
					if (localRigEnters != null)
					{
						localRigEnters.Invoke(rigEventVolumeTrigger.Rig);
					}
					this.localRigPresent = true;
				}
				if (this.mode != RigEventVolume.Mode.NONE)
				{
					int num = ((this.rigCollection == null) ? ((int)((PhotonNetwork.CurrentRoom == null) ? 1 : PhotonNetwork.CurrentRoom.PlayerCount)) : this.rigCollection.Rigs.Count);
					this.countChanged(this.gameObjects.Count - 1, this.gameObjects.Count, num, num);
					return;
				}
			}
			else
			{
				Dictionary<RigEventVolumeTrigger, int> dictionary = this.gameObjects;
				RigEventVolumeTrigger rigEventVolumeTrigger2 = rigEventVolumeTrigger;
				int num2 = dictionary[rigEventVolumeTrigger2];
				dictionary[rigEventVolumeTrigger2] = num2 + 1;
			}
		}
	}

	private void OnTriggerExit(Collider other)
	{
		RigEventVolumeTrigger rigEventVolumeTrigger;
		if (other.gameObject.TryGetComponent<RigEventVolumeTrigger>(out rigEventVolumeTrigger))
		{
			if (!this.gameObjects.ContainsKey(rigEventVolumeTrigger))
			{
				return;
			}
			Dictionary<RigEventVolumeTrigger, int> dictionary = this.gameObjects;
			RigEventVolumeTrigger rigEventVolumeTrigger2 = rigEventVolumeTrigger;
			int num = dictionary[rigEventVolumeTrigger2];
			dictionary[rigEventVolumeTrigger2] = num - 1;
			if (this.gameObjects[rigEventVolumeTrigger] < 0)
			{
				this.HandleRigExit(rigEventVolumeTrigger, rigEventVolumeTrigger.Rig);
			}
		}
	}

	private void HandleRigExit(RigEventVolumeTrigger trigger, VRRig rig)
	{
		if (trigger)
		{
			this.gameObjects.Remove(trigger);
		}
		this.rigs.Remove(rig);
		UnityEvent<VRRig> rigExits = this.RigExits;
		if (rigExits != null)
		{
			rigExits.Invoke(rig);
		}
		if (rig == VRRig.LocalRig)
		{
			UnityEvent<VRRig> localRigExits = this.LocalRigExits;
			if (localRigExits != null)
			{
				localRigExits.Invoke(rig);
			}
			this.localRigPresent = false;
		}
		if (this.mode != RigEventVolume.Mode.NONE)
		{
			int num = ((this.rigCollection == null) ? ((int)((PhotonNetwork.CurrentRoom == null) ? 1 : PhotonNetwork.CurrentRoom.PlayerCount)) : this.rigCollection.Rigs.Count);
			this.countChanged(this.gameObjects.Count + 1, this.gameObjects.Count, num, num);
		}
	}

	private void countChanged(int oldValue, int newValue, int oldPlayerCount, int newPlayerCount)
	{
		float num = (float)newValue / (float)newPlayerCount;
		if (newValue > oldValue)
		{
			if ((this.mode == RigEventVolume.Mode.RELATIVE && num >= this.relThreshold && (float)oldValue / (float)oldPlayerCount < this.relThreshold) || (this.mode == RigEventVolume.Mode.ABSOLUTE && newValue >= this.absThreshold && oldValue < this.absThreshold))
			{
				UnityEvent goesOverThreshold = this.GoesOverThreshold;
				if (goesOverThreshold != null)
				{
					goesOverThreshold.Invoke();
				}
			}
		}
		else if (newValue < oldValue && ((this.mode == RigEventVolume.Mode.RELATIVE && num < this.relThreshold && (float)oldValue / (float)oldPlayerCount >= this.relThreshold) || (this.mode == RigEventVolume.Mode.ABSOLUTE && newValue < this.absThreshold && oldValue >= this.absThreshold)))
		{
			UnityEvent goesUnderThreshold = this.GoesUnderThreshold;
			if (goesUnderThreshold != null)
			{
				goesUnderThreshold.Invoke();
			}
		}
		Action onCountChanged = this.OnCountChanged;
		if (onCountChanged != null)
		{
			onCountChanged();
		}
		if (this.applyMultipliers)
		{
			UnityEvent<int> countChangedAbsolute = this.CountChangedAbsolute;
			if (countChangedAbsolute != null)
			{
				countChangedAbsolute.Invoke(Mathf.RoundToInt(this.MulitplierAbsolute.Evaluate((float)newValue)));
			}
			UnityEvent<float> countChangedRelative = this.CountChangedRelative;
			if (countChangedRelative == null)
			{
				return;
			}
			countChangedRelative.Invoke(this.MulitplierAbsolute.Evaluate(num));
			return;
		}
		else
		{
			UnityEvent<int> countChangedAbsolute2 = this.CountChangedAbsolute;
			if (countChangedAbsolute2 != null)
			{
				countChangedAbsolute2.Invoke(newValue);
			}
			UnityEvent<float> countChangedRelative2 = this.CountChangedRelative;
			if (countChangedRelative2 == null)
			{
				return;
			}
			countChangedRelative2.Invoke(num);
			return;
		}
	}

	private Dictionary<RigEventVolumeTrigger, int> gameObjects = new Dictionary<RigEventVolumeTrigger, int>();

	[SerializeField]
	private RigEventVolume.Mode mode = RigEventVolume.Mode.ABSOLUTE;

	[Range(0.05f, 1f)]
	[SerializeField]
	private float relThreshold = 0.05f;

	[SerializeField]
	private VRRigCollection rigCollection;

	[Range(1f, 20f)]
	[SerializeField]
	private int absThreshold = 1;

	[SerializeField]
	private UnityEvent<VRRig> RigEnters;

	[SerializeField]
	private UnityEvent<VRRig> RigExits;

	[SerializeField]
	private UnityEvent GoesOverThreshold;

	[SerializeField]
	private UnityEvent GoesUnderThreshold;

	[SerializeField]
	private UnityEvent<VRRig> LocalRigEnters;

	[SerializeField]
	private UnityEvent<VRRig> LocalRigExits;

	private List<VRRig> rigs = new List<VRRig>();

	private bool localRigPresent;

	[SerializeField]
	private UnityEvent<int> CountChangedAbsolute;

	[SerializeField]
	private UnityEvent<float> CountChangedRelative;

	[SerializeField]
	private bool applyMultipliers;

	[SerializeField]
	private AnimationCurve MulitplierAbsolute;

	[SerializeField]
	private AnimationCurve MulitplierRelative;

	private enum Mode
	{
		RELATIVE,
		ABSOLUTE,
		NONE
	}
}
