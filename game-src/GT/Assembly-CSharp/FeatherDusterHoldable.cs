using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Seasonal/Feather Duster Holdable")]
public class FeatherDusterHoldable : MonoBehaviour, IGorillaSliceableSimple
{
	public void Awake()
	{
		this.timeSinceLastSound = this.soundCooldown;
		this.emissionModule = this.particleFx.emission;
		this.initialRateOverTime = this.emissionModule.rateOverTimeMultiplier;
	}

	public void OnEnable()
	{
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
		this.lastWorldPos = base.transform.position;
		this.lastSliceTime = Time.unscaledTime;
		this.emissionModule.rateOverTimeMultiplier = 0f;
	}

	public void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
	}

	public void SliceUpdate()
	{
		float unscaledTime = Time.unscaledTime;
		float num = Mathf.Max(unscaledTime - this.lastSliceTime, Mathf.Epsilon);
		this.lastSliceTime = unscaledTime;
		this.timeSinceLastSound += num;
		Transform transform = base.transform;
		Vector3 position = transform.position;
		float num2 = (position - this.lastWorldPos).sqrMagnitude / num;
		this.emissionModule.rateOverTimeMultiplier = 0f;
		if (num2 >= this.collideMinSpeed * this.collideMinSpeed && Physics.OverlapSphereNonAlloc(position, this.overlapSphereRadius * transform.localScale.x, this.colliderResult, this.collisionLayer) > 0)
		{
			this.emissionModule.rateOverTimeMultiplier = this.initialRateOverTime;
			if (this.timeSinceLastSound >= this.soundCooldown)
			{
				this.soundBankPlayer.Play();
				this.timeSinceLastSound = 0f;
			}
		}
		this.lastWorldPos = position;
	}

	public LayerMask collisionLayer;

	public float overlapSphereRadius = 0.08f;

	[Tooltip("Collision is not tested until this speed requirement is met.")]
	private float collideMinSpeed = 1f;

	public ParticleSystem particleFx;

	public SoundBankPlayer soundBankPlayer;

	[SerializeField]
	private float soundCooldown = 0.8f;

	private ParticleSystem.EmissionModule emissionModule;

	private float initialRateOverTime;

	private float timeSinceLastSound;

	private Vector3 lastWorldPos;

	private float lastSliceTime;

	private Collider[] colliderResult = new Collider[1];
}
