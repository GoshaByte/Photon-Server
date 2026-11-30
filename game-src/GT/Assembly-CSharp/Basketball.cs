using System;
using UnityEngine;

[RequireComponent(typeof(GameEntity))]
[AddComponentMenu("Gorilla Tag/Game Entity/Basketball")]
public class Basketball : MonoBehaviour
{
	private void Reset()
	{
		this.entity = base.GetComponent<GameEntity>();
		this.audioSource = base.GetComponent<AudioSource>();
	}

	private void OnCollisionEnter(Collision collision)
	{
		if (this.bounceSounds == null || this.bounceSounds.Length == 0 || !this.audioSource || !this.audioSource.isActiveAndEnabled)
		{
			return;
		}
		if (this.entity.IsHeld() || Time.time < this._lastSoundTime + this.minTimeBetweenSounds)
		{
			return;
		}
		float magnitude = collision.relativeVelocity.magnitude;
		if (magnitude < this.minImpactSpeed)
		{
			return;
		}
		this._lastSoundTime = Time.time;
		float num = this.maxVolume * Mathf.InverseLerp(this.minImpactSpeed, this.fullVolumeImpactSpeed, magnitude);
		this.audioSource.GTPlayOneShot(this.bounceSounds, Mathf.Max(num, 0.1f));
	}

	[SerializeField]
	private GameEntity entity;

	[SerializeField]
	private AudioSource audioSource;

	[SerializeField]
	private AudioClip[] bounceSounds;

	[Tooltip("Impacts slower than this (m/s) are silent")]
	[SerializeField]
	private float minImpactSpeed = 0.6f;

	[Tooltip("Impacts at or above this speed (m/s) play at maxVolume")]
	[SerializeField]
	private float fullVolumeImpactSpeed = 6f;

	[SerializeField]
	private float maxVolume = 0.8f;

	[SerializeField]
	private float minTimeBetweenSounds = 0.08f;

	private float _lastSoundTime;
}
