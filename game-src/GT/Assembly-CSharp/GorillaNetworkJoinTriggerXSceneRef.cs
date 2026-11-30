using System;
using GorillaNetworking;
using UnityEngine;
using UnityEngine.Serialization;

public class GorillaNetworkJoinTriggerXSceneRef : MonoBehaviour
{
	protected void Awake()
	{
		if (this.m_joinTriggerRef.TryResolve<GorillaNetworkJoinTrigger>(out this._joinTrigger) && this._joinTrigger != null)
		{
			return;
		}
		this.m_joinTriggerRef.AddCallbackOnLoad(new Action(this._OnTargetSceneLoaded));
	}

	protected void OnDestroy()
	{
		this.m_joinTriggerRef.RemoveCallbackOnLoad(new Action(this._OnTargetSceneLoaded));
	}

	private void _OnTargetSceneLoaded()
	{
		this.m_joinTriggerRef.TryResolve<GorillaNetworkJoinTrigger>(out this._joinTrigger);
	}

	public void SubsPublicJoin()
	{
		if (this._joinTrigger != null)
		{
			this._joinTrigger.SubsPublicJoin();
		}
	}

	[FormerlySerializedAs("joinTriggerRef")]
	[SerializeField]
	private XSceneRef m_joinTriggerRef;

	private GorillaNetworkJoinTrigger _joinTrigger;
}
