using System;
using System.Collections.Generic;
using GorillaExtensions;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.Events;

public class WanderingGhost : NetworkComponent
{
	protected override void Start()
	{
		base.Start();
		this.waypointRegions = this.waypointsContainer.GetComponentsInChildren<ZoneBasedObject>();
		foreach (ZoneBasedObject zoneBasedObject in this.waypointRegions)
		{
			Transform transform = zoneBasedObject.transform;
			WanderingGhost.Waypoint[] array2 = new WanderingGhost.Waypoint[transform.childCount];
			for (int j = 0; j < array2.Length; j++)
			{
				Transform child = transform.GetChild(j);
				array2[j] = new WanderingGhost.Waypoint(child.name.Contains("_v_"), child);
			}
			this.regionWaypoints[zoneBasedObject] = array2;
		}
		this.idlePassedTime = 0f;
		ThrowableSetDressing[] array3 = this.allFlowers;
		for (int i = 0; i < array3.Length; i++)
		{
			array3[i].anchor.position = this.flowerDisabledPosition;
		}
		base.Invoke("DelayedStart", 0.5f);
	}

	private void DelayedStart()
	{
		if (NetworkSystem.Instance.IsMasterClient || !NetworkSystem.Instance.InRoom)
		{
			this.needsStartSnap = true;
			this.TrySnapToStartWaypoint();
		}
		else
		{
			this.needsStartSnap = false;
			this.currentWaypoint = default(WanderingGhost.Waypoint);
		}
		this.ChangeState(WanderingGhost.GhostState.Patrol);
	}

	private void TrySnapToStartWaypoint()
	{
		this.PickNextWaypoint();
		if (this.currentWaypoint._transform == null)
		{
			return;
		}
		base.transform.position = this.currentWaypoint._transform.position;
		this.PickNextWaypoint();
		this.needsStartSnap = false;
	}

	protected override void Awake()
	{
		base.Awake();
		this.hoverTransform = this.mrenderer.transform;
	}

	private void LateUpdate()
	{
		this.UpdateState();
		if (!this.mrenderer.isVisible)
		{
			return;
		}
		float deltaTime = Time.deltaTime;
		Vector3 localPosition = this.hoverTransform.localPosition;
		this.hoverVelocity -= localPosition * (this.hoverRectifyForce * deltaTime);
		this.hoverVelocity += Random.insideUnitSphere * (this.hoverRandomForce * deltaTime);
		this.hoverVelocity = Vector3.MoveTowards(this.hoverVelocity, Vector3.zero, this.hoverDrag * deltaTime);
		this.hoverTransform.localPosition = localPosition + this.hoverVelocity * deltaTime;
	}

	private void PickNextWaypoint()
	{
		if (this.waypoints.Count == 0 || this.lastWaypointRegion == null || !this.lastWaypointRegion.IsLocalPlayerInZone())
		{
			ZoneBasedObject zoneBasedObject = ZoneBasedObject.SelectRandomEligible(this.waypointRegions, this.debugForceWaypointRegion);
			if (zoneBasedObject == null)
			{
				zoneBasedObject = this.lastWaypointRegion;
			}
			if (zoneBasedObject == null)
			{
				this.currentWaypoint = default(WanderingGhost.Waypoint);
				return;
			}
			if (zoneBasedObject != this.lastWaypointRegion || this.waypoints.Count == 0)
			{
				this.lastWaypointRegion = zoneBasedObject;
				this.waypoints.Clear();
				WanderingGhost.Waypoint[] array;
				if (this.regionWaypoints.TryGetValue(zoneBasedObject, out array))
				{
					this.waypoints.AddRange(array);
				}
			}
		}
		if (this.waypoints.Count == 0)
		{
			this.currentWaypoint = default(WanderingGhost.Waypoint);
			return;
		}
		int num = Random.Range(0, this.waypoints.Count);
		this.currentWaypoint = this.waypoints[num];
		this.waypoints.RemoveAt(num);
	}

	private bool Patrol()
	{
		float deltaTime = Time.deltaTime;
		Vector3 position = this.currentWaypoint._transform.position;
		Vector3 vector;
		Quaternion quaternion;
		base.transform.GetPositionAndRotation(out vector, out quaternion);
		vector = Vector3.MoveTowards(vector, position, this.patrolSpeed * deltaTime);
		Vector3 vector2 = position - vector;
		float sqrMagnitude = vector2.sqrMagnitude;
		if (sqrMagnitude > 0.0001f)
		{
			quaternion = Quaternion.RotateTowards(quaternion, Quaternion.LookRotation(vector2), 360f * deltaTime);
		}
		base.transform.SetPositionAndRotation(vector, quaternion);
		return sqrMagnitude < 0.040000003f;
	}

	private bool MaybeHideGhost()
	{
		return Physics.OverlapSphereNonAlloc(base.transform.position, this.sphereColliderRadius, this.hitColliders, WanderingGhost.PlayerLayerMask) > 0;
	}

	private void ChangeState(WanderingGhost.GhostState newState)
	{
		this.currentState = newState;
		this.mrenderer.sharedMaterial = ((newState == WanderingGhost.GhostState.Idle) ? this.visibleMaterial : this.scryableMaterial);
		if (newState == WanderingGhost.GhostState.Patrol)
		{
			this.audioSource.GTStop();
			this.audioSource.volume = this.patrolVolume;
			this.audioSource.clip = this.patrolAudio;
			this.audioSource.GTPlay();
			return;
		}
		if (newState != WanderingGhost.GhostState.Idle)
		{
			return;
		}
		this.idlePassedTime = 0f;
		this.audioSource.GTStop();
		this.audioSource.volume = this.idleVolume;
		this.audioSource.GTPlayOneShot(this.appearAudio.GetRandomItem<AudioClip>(), 1f);
		if (NetworkSystem.Instance.IsMasterClient)
		{
			this.SpawnFlowerNearby();
		}
	}

	private void UpdateState()
	{
		if (!NetworkSystem.Instance.IsMasterClient)
		{
			return;
		}
		WanderingGhost.GhostState ghostState = this.currentState;
		if (ghostState != WanderingGhost.GhostState.Patrol)
		{
			if (ghostState != WanderingGhost.GhostState.Idle)
			{
				return;
			}
			this.idlePassedTime += Time.deltaTime;
			if (this.idlePassedTime >= this.idleStayDuration || this.MaybeHideGhost())
			{
				this.PickNextWaypoint();
				this.ChangeState(WanderingGhost.GhostState.Patrol);
			}
		}
		else if (this.currentWaypoint._transform == null)
		{
			if (Time.time >= this.nextWaypointRetryTime)
			{
				this.nextWaypointRetryTime = Time.time + 0.5f;
				if (this.needsStartSnap)
				{
					this.TrySnapToStartWaypoint();
					return;
				}
				this.PickNextWaypoint();
				return;
			}
		}
		else if (this.Patrol())
		{
			if (this.currentWaypoint._visible)
			{
				this.ChangeState(WanderingGhost.GhostState.Idle);
				return;
			}
			this.PickNextWaypoint();
			return;
		}
	}

	private void HauntObjects()
	{
		Collider[] array = new Collider[20];
		int num = Physics.OverlapSphereNonAlloc(base.transform.position, this.sphereColliderRadius, array);
		for (int i = 0; i < num; i++)
		{
			if (array[i].CompareTag("HauntedObject"))
			{
				UnityAction<GameObject> triggerHauntedObjects = this.TriggerHauntedObjects;
				if (triggerHauntedObjects != null)
				{
					triggerHauntedObjects(array[i].gameObject);
				}
			}
		}
	}

	protected override void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		if (info.Sender != PhotonNetwork.MasterClient)
		{
			return;
		}
		stream.SendNext((byte)this.currentState);
	}

	protected override void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		if (info.Sender != PhotonNetwork.MasterClient)
		{
			return;
		}
		WanderingGhost.GhostState ghostState = (WanderingGhost.GhostState)Convert.ToByte(stream.ReceiveNext());
		this.ReadDataShared(ghostState);
	}

	private void ReadDataShared(WanderingGhost.GhostState state)
	{
		WanderingGhost.GhostState ghostState = this.currentState;
		this.currentState = state;
		if (ghostState != this.currentState)
		{
			this.ChangeState(this.currentState);
		}
	}

	public override void OnOwnerChange(Player newOwner, Player previousOwner)
	{
		base.OnOwnerChange(newOwner, previousOwner);
		if (newOwner == PhotonNetwork.LocalPlayer)
		{
			this.ChangeState(this.currentState);
		}
	}

	private void SpawnFlowerNearby()
	{
		Vector3 vector = base.transform.position + Vector3.down * 0.25f;
		RaycastHit raycastHit;
		if (Physics.Raycast(new Ray(base.transform.position + Random.insideUnitCircle.x0y() * this.flowerSpawnRadius, Vector3.down), out raycastHit, 3f, this.flowerGroundMask))
		{
			vector = raycastHit.point;
		}
		ThrowableSetDressing throwableSetDressing = null;
		int num = 0;
		foreach (ThrowableSetDressing throwableSetDressing2 in this.allFlowers)
		{
			if (!throwableSetDressing2.InHand())
			{
				num++;
				if (Random.Range(0, num) == 0)
				{
					throwableSetDressing = throwableSetDressing2;
				}
			}
		}
		if (throwableSetDressing != null)
		{
			if (!throwableSetDressing.IsLocalOwnedWorldShareable)
			{
				throwableSetDressing.WorldShareableRequestOwnership();
			}
			throwableSetDressing.SetWillTeleport();
			throwableSetDressing.transform.position = vector;
			throwableSetDressing.StartRespawnTimer(this.flowerSpawnDuration);
		}
	}

	public float patrolSpeed = 3f;

	public float idleStayDuration = 5f;

	public float sphereColliderRadius = 2f;

	public ThrowableSetDressing[] allFlowers;

	public Vector3 flowerDisabledPosition;

	public float flowerSpawnRadius;

	public float flowerSpawnDuration;

	public LayerMask flowerGroundMask;

	public MeshRenderer mrenderer;

	public Material visibleMaterial;

	public Material scryableMaterial;

	public GameObject waypointsContainer;

	private ZoneBasedObject[] waypointRegions;

	private readonly Dictionary<ZoneBasedObject, WanderingGhost.Waypoint[]> regionWaypoints = new Dictionary<ZoneBasedObject, WanderingGhost.Waypoint[]>();

	private ZoneBasedObject lastWaypointRegion;

	private List<WanderingGhost.Waypoint> waypoints = new List<WanderingGhost.Waypoint>();

	private WanderingGhost.Waypoint currentWaypoint;

	public string debugForceWaypointRegion;

	private bool needsStartSnap;

	[SerializeField]
	private AudioSource audioSource;

	public AudioClip[] appearAudio;

	public float idleVolume;

	public AudioClip patrolAudio;

	public float patrolVolume;

	private WanderingGhost.GhostState currentState;

	private float idlePassedTime;

	public UnityAction<GameObject> TriggerHauntedObjects;

	private Vector3 hoverVelocity;

	public float hoverRectifyForce;

	public float hoverRandomForce;

	public float hoverDrag;

	private Transform hoverTransform;

	private const float WaypointRetryInterval = 0.5f;

	private float nextWaypointRetryTime;

	private const float WaypointArriveDistanceSqr = 0.040000003f;

	private static readonly int PlayerLayerMask = UnityLayer.GorillaHand.ToLayerMask() | UnityLayer.GorillaBodyCollider.ToLayerMask();

	private readonly Collider[] hitColliders = new Collider[1];

	[Serializable]
	public struct Waypoint
	{
		public Waypoint(bool visible, Transform tr)
		{
			this._visible = visible;
			this._transform = tr;
		}

		[Tooltip("The ghost will be visible when its reached to this waypoint")]
		public bool _visible;

		public Transform _transform;
	}

	private enum GhostState
	{
		Patrol,
		Idle
	}
}
