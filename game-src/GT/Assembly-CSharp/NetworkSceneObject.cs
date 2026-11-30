using System;
using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class NetworkSceneObject : MonoBehaviour
{
	public bool IsMine
	{
		get
		{
			return this.photonView.IsMine;
		}
	}

	protected virtual void Start()
	{
		if (this.photonView == null)
		{
			this.photonView = base.GetComponent<PhotonView>();
		}
	}

	protected virtual void OnEnable()
	{
	}

	protected virtual void OnDisable()
	{
	}

	public PhotonView photonView;
}
