using System;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;

public abstract class NetworkComponent : NetworkView, IPunObservable, IOnPhotonViewOwnerChange, IPhotonViewCallback, IInRoomCallbacks, IPunInstantiateMagicCallback
{
	internal virtual void OnEnable()
	{
		this.AddToNetwork();
	}

	internal virtual void OnDisable()
	{
		PhotonNetwork.RemoveCallbackTarget(this);
	}

	protected override void Start()
	{
		base.Start();
		this.AddToNetwork();
	}

	private void AddToNetwork()
	{
		PhotonNetwork.AddCallbackTarget(this);
	}

	public virtual void OnPhotonInstantiate(PhotonMessageInfo info)
	{
		this.OnSpawned();
	}

	public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
	{
		if (stream.IsWriting)
		{
			this.WriteDataPUN(stream, info);
			return;
		}
		if (stream.IsReading)
		{
			this.ReadDataPUN(stream, info);
		}
	}

	protected abstract void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info);

	protected abstract void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info);

	public virtual void OnSpawned()
	{
	}

	protected virtual void OnOwnerSwitched(NetPlayer newOwningPlayer)
	{
	}

	void IInRoomCallbacks.OnMasterClientSwitched(Player newMasterClient)
	{
		this.OnOwnerSwitched(NetworkSystem.Instance.GetPlayer(newMasterClient));
	}

	void IInRoomCallbacks.OnPlayerEnteredRoom(Player newPlayer)
	{
	}

	void IInRoomCallbacks.OnPlayerLeftRoom(Player otherPlayer)
	{
	}

	void IInRoomCallbacks.OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
	{
	}

	void IInRoomCallbacks.OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
	{
	}

	public virtual void OnOwnerChange(Player newOwner, Player previousOwner)
	{
	}

	public bool IsLocallyOwned
	{
		get
		{
			return base.IsMine;
		}
	}

	public bool ShouldWriteObjectData
	{
		get
		{
			return NetworkSystem.Instance.ShouldWriteObjectData(base.gameObject);
		}
	}

	public bool ShouldUpdateobject
	{
		get
		{
			return NetworkSystem.Instance.ShouldUpdateObject(base.gameObject);
		}
	}

	public int OwnerID
	{
		get
		{
			return NetworkSystem.Instance.GetOwningPlayerID(base.gameObject);
		}
	}
}
