using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Photon.Pun;
using Unity.Mathematics;
using UnityEngine;
using Voxels;

public class RandomCarveableObject : NetworkComponent
{
	private bool HasAuthority
	{
		get
		{
			return VoxelManager.HasAuthority;
		}
	}

	protected override void Start()
	{
		base.Start();
		if (this.world == null)
		{
			this.world = base.GetComponentInParent<VoxelWorld>();
		}
		this.spawnFX.SetActive(false);
		for (int i = this.spawnPoint.childCount - 1; i >= 0; i--)
		{
			JamUtil.Destroy(this.spawnPoint.GetChild(i).gameObject);
		}
		this.proximityTrigger.OnCountChanged += this.OnPlayerCountChanged;
		this.OnPlayerCountChanged();
		this.Init();
	}

	private void OnDestroy()
	{
		this.proximityTrigger.OnCountChanged -= this.OnPlayerCountChanged;
	}

	private void Init()
	{
		if (this.HasAuthority)
		{
			this.SpawnRandomCarveable();
			return;
		}
		if (this._version != 0 && this.IsValidPrefab(this._carveableIndex))
		{
			this.SpawnCarveable(this._carveableIndex);
		}
	}

	private void ClearWorld()
	{
		this.world.SetVoxels(this.world.WorldBounds, 0, this.materialId, false);
	}

	private void FillBounds()
	{
		this.SetBoundsDensity(byte.MaxValue);
	}

	private void SetBoundsDensity(byte density)
	{
		this.world.SetVoxels(this._voxels, density, this.materialId, false);
	}

	private void SetCarveable(int index)
	{
		this._carveableIndex = index;
		for (int i = this.spawnPoint.childCount - 1; i >= 0; i--)
		{
			JamUtil.Destroy(this.spawnPoint.GetChild(i).gameObject);
		}
		this._carveable = Object.Instantiate<GameObject>(this.prefabs[this._carveableIndex], this.spawnPoint.position, this.spawnPoint.rotation, this.spawnPoint);
		this._carveable.transform.localScale = Vector3.one;
	}

	private void OnPlayerCountChanged()
	{
		this.SetCanRequestNewCarveable(this.proximityTrigger.RigCount == 0);
	}

	private void SetCanRequestNewCarveable(bool active)
	{
		if (this._buttonConfigured && this._canRequestNewCarveable == active)
		{
			return;
		}
		this.button.isOn = active;
		this.button.UpdateColor();
		this._buttonConfigured = true;
		this._canRequestNewCarveable = active;
	}

	public void RequestSpawnRandomCarveable()
	{
		if (!this._canRequestNewCarveable)
		{
			return;
		}
		Debug.Log("RequestSpawnRandomCarveable()");
		if (this.HasAuthority)
		{
			this.SpawnRandomCarveable();
			return;
		}
		base.GetView.RPC("RPC_SpawnRandomCarveable", RpcTarget.MasterClient, Array.Empty<object>());
	}

	private bool IsValidAuthorityRPC(PhotonMessageInfo info)
	{
		return VoxelManager.HasAuthority && this.spamCheck.CheckCallTime(Time.unscaledTime);
	}

	[PunRPC]
	public void RPC_SpawnRandomCarveable(PhotonMessageInfo info)
	{
		MonkeAgent.IncrementRPCCall(info, "RPC_SpawnRandomCarveable");
		if (!this.IsValidAuthorityRPC(info))
		{
			return;
		}
		this.SpawnRandomCarveable();
	}

	private void SpawnRandomCarveable()
	{
		this.SpawnCarveable(global::UnityEngine.Random.Range(0, this.prefabs.Length));
	}

	private async void SpawnCarveable(int index)
	{
		try
		{
			if (!this.IsValidPrefab(index))
			{
				Debug.LogError(string.Format("Invalid index: {0}", index));
			}
			else
			{
				this.spawnFX.SetActive(false);
				await UniTask.WaitUntil(() => this.world.WorldGenerationComplete, PlayerLoopTiming.Update, default(CancellationToken));
				this.SetCarveable(index);
				this._carveable.gameObject.SetActive(false);
				this.world.ResetChunk(int3.zero);
				await UniTask.WaitUntil(() => this.world.BoundsChunksLoaded(this.world.WorldBounds, false), PlayerLoopTiming.PostLateUpdate, default(CancellationToken));
				this._carveable.gameObject.SetActive(true);
				this.spawnFX.SetActive(true);
				if (this.HasAuthority)
				{
					this.IncrementVersion();
				}
				else
				{
					VoxelManager.RequestWorldState(this.world);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogException(ex);
		}
	}

	private void IncrementVersion()
	{
		this._version++;
	}

	private bool IsValidPrefab(int index)
	{
		return index >= 0 && index < this.prefabs.Length;
	}

	protected override void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		stream.SendNext(this._carveableIndex);
		stream.SendNext(this._version);
	}

	protected override void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		if (info.Sender != info.photonView.Owner)
		{
			return;
		}
		int num = (int)stream.ReceiveNext();
		int num2 = (int)stream.ReceiveNext();
		if (this._carveableIndex == num && this._version == num2)
		{
			return;
		}
		this.OnStateChange(num, num2);
	}

	public void OnStateChange(int newIndex, int newVersion)
	{
		this._carveableIndex = newIndex;
		this._version = newVersion;
		this.IsValidPrefab(this._carveableIndex);
		if (this.IsValidPrefab(this._carveableIndex))
		{
			this.SpawnCarveable(this._carveableIndex);
		}
	}

	[SerializeField]
	private Transform spawnPoint;

	[SerializeField]
	private GameObject[] prefabs;

	[SerializeField]
	private byte materialId;

	[SerializeField]
	private VoxelWorld world;

	[SerializeField]
	private GameObject spawnFX;

	[SerializeField]
	private CallLimiter spamCheck = new CallLimiter(1, 1f, 0.5f);

	[SerializeField]
	private RigEventVolume proximityTrigger;

	[SerializeField]
	private GorillaPressableButton button;

	private int _carveableIndex = -1;

	private int _version;

	private GameObject _carveable;

	private int3[] _voxels;

	private global::UnityEngine.BoundsInt _voxelBounds;

	private bool _buttonConfigured;

	private bool _canRequestNewCarveable;
}
