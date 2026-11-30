using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Virtual Stump/Custom Map Sliding Door")]
public class CustomMapSlidingDoor : MonoBehaviour
{
	private Vector3 TargetPosition
	{
		get
		{
			if (!this.isOpen)
			{
				return this.closedWorldPosition;
			}
			return this.openPosition.position;
		}
	}

	private void Awake()
	{
		this.Initialize();
	}

	private void Initialize()
	{
		if (this.initialized)
		{
			return;
		}
		this.initialized = true;
		if (this.doorTransform == null)
		{
			this.doorTransform = base.transform;
		}
		if (this.openPosition == null)
		{
			Debug.LogError("[CustomMapSlidingDoor] " + base.name + " has no openPosition assigned; the door will not move.", this);
		}
		this.closedWorldPosition = this.doorTransform.position;
		if (this.startOpen && this.openPosition != null)
		{
			this.isOpen = true;
			this.doorTransform.position = this.openPosition.position;
		}
	}

	public void OpenDoor()
	{
		this.MoveTo(true, this.openSound);
	}

	public void CloseDoor()
	{
		this.MoveTo(false, this.closeSound);
	}

	public void SetOpenImmediate(bool open)
	{
		this.Initialize();
		if (this.openPosition == null)
		{
			return;
		}
		this.isOpen = open;
		this.isMoving = false;
		this.doorTransform.position = this.TargetPosition;
	}

	private void MoveTo(bool open, AudioClip sound)
	{
		this.Initialize();
		if (this.openPosition == null || this.isOpen == open)
		{
			return;
		}
		this.isOpen = open;
		this.isMoving = true;
		this.PlaySound(sound);
	}

	private void Update()
	{
		if (!this.isMoving)
		{
			return;
		}
		Vector3 targetPosition = this.TargetPosition;
		this.doorTransform.position = Vector3.MoveTowards(this.doorTransform.position, targetPosition, this.speed * Time.deltaTime);
		if (this.doorTransform.position == targetPosition)
		{
			this.isMoving = false;
		}
	}

	private void PlaySound(AudioClip clip)
	{
		if (clip != null && this.audioSource != null)
		{
			this.audioSource.PlayOneShot(clip);
		}
	}

	[Tooltip("The door to move. Defaults to this transform if left empty. Its position at startup is the closed position. Must not be static.")]
	public Transform doorTransform;

	[Tooltip("Empty transform placed where the door should be when fully open. Must not be a child of the door.")]
	public Transform openPosition;

	[Tooltip("Movement speed in meters per second.")]
	public float speed = 1.5f;

	[Tooltip("Whether the door starts open.")]
	public bool startOpen;

	[Tooltip("Optional sound played when the door starts opening.")]
	public AudioClip openSound;

	[Tooltip("Optional sound played when the door starts closing.")]
	public AudioClip closeSound;

	public AudioSource audioSource;

	private Vector3 closedWorldPosition;

	private bool isOpen;

	private bool isMoving;

	private bool initialized;
}
