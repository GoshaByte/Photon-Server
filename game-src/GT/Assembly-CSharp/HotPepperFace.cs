using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Cosmetics/Hot Pepper Face")]
public class HotPepperFace : MonoBehaviour
{
	public void PlayFX(float delay)
	{
		if (delay < 0f)
		{
			this.PlayFX();
			return;
		}
		base.CancelInvoke("PlayFXDelayed");
		base.Invoke("PlayFXDelayed", delay);
	}

	private void PlayFXDelayed()
	{
		this.PlayFX();
	}

	public void PlayFX()
	{
		this._faceMesh.SetActive(true);
		this._thermalSourceVolume.SetActive(true);
		this._fireFX.Play();
		this._flameSpeaker.GTPlay();
		this._breathSpeaker.GTPlay();
		this._isPlaying = true;
		base.CancelInvoke("StopFX");
		base.Invoke("StopFX", this._effectLength);
	}

	public void StopFX()
	{
		base.CancelInvoke("StopFX");
		this._isPlaying = false;
		if (this._faceMesh != null)
		{
			this._faceMesh.SetActive(false);
		}
		if (this._thermalSourceVolume != null)
		{
			this._thermalSourceVolume.SetActive(false);
		}
		if (this._fireFX != null)
		{
			this._fireFX.Stop();
		}
		if (this._flameSpeaker != null)
		{
			this._flameSpeaker.GTStop();
		}
		if (this._breathSpeaker != null)
		{
			this._breathSpeaker.GTStop();
		}
	}

	protected void OnDisable()
	{
		base.CancelInvoke();
		if (this._isPlaying)
		{
			this.StopFX();
		}
	}

	[SerializeField]
	private GameObject _faceMesh;

	[SerializeField]
	private ParticleSystem _fireFX;

	[SerializeField]
	private AudioSource _flameSpeaker;

	[SerializeField]
	private AudioSource _breathSpeaker;

	[SerializeField]
	private float _effectLength = 1.5f;

	[SerializeField]
	private GameObject _thermalSourceVolume;

	private bool _isPlaying;
}
