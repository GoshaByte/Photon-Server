using System;
using GorillaExtensions;
using UnityEngine;

[AddComponentMenu("GorillaTag/Environment/Second Look Skeleton Enabler")]
public class SecondLookSkeletonEnabler : Tappable
{
	private void Awake()
	{
		this.isTapped = false;
		this.skele = Object.FindFirstObjectByType<SecondLookSkeleton>();
		this.skele.spookyText = this.spookyText;
	}

	protected override void OnDisable()
	{
		base.OnDisable();
		this.isTapped = false;
		if (this.skele.IsNotNull())
		{
			this.skele.tapped = false;
		}
	}

	public override void OnTapLocal(float tapStrength, float tapTime, PhotonMessageInfoWrapped info)
	{
		if (!this.isTapped)
		{
			base.OnTapLocal(tapStrength, tapTime, info);
			if (this.skele != null)
			{
				this.skele.tapped = true;
			}
			base.gameObject.SetActive(false);
			this.isTapped = true;
			this.playOnDisappear.GTPlay();
			this.particles.Play();
		}
	}

	public bool isTapped;

	public AudioSource playOnDisappear;

	public ParticleSystem particles;

	public GameObject spookyText;

	private SecondLookSkeleton skele;
}
