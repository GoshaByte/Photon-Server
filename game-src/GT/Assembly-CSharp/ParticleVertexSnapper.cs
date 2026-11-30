using System;
using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
[AddComponentMenu("GorillaTag/Seasonal/Particle Vertex Snapper")]
public class ParticleVertexSnapper : MonoBehaviour
{
	private void Start()
	{
		this.particleSystemComponent = base.GetComponent<ParticleSystem>();
		this.bakedMesh = new Mesh();
		if (this.targetSkinnedMesh == null)
		{
			Debug.LogError("Please assign a Target Skinned Mesh Renderer!", this);
		}
	}

	private void LateUpdate()
	{
		if (this.targetSkinnedMesh == null || this.particleSystemComponent == null)
		{
			return;
		}
		this.targetSkinnedMesh.BakeMesh(this.bakedMesh);
		this.vertexPositions = this.bakedMesh.vertices;
		if (this.vertexPositions.Length == 0)
		{
			return;
		}
		int maxParticles = this.particleSystemComponent.main.maxParticles;
		if (this.particles == null || this.particles.Length < maxParticles)
		{
			this.particles = new ParticleSystem.Particle[maxParticles];
		}
		int num = this.particleSystemComponent.GetParticles(this.particles);
		for (int i = 0; i < num; i++)
		{
			int num2 = (int)((ulong)this.particles[i].randomSeed % (ulong)((long)this.vertexPositions.Length));
			Vector3 vector = this.targetSkinnedMesh.transform.TransformPoint(this.vertexPositions[num2]);
			if (this.particleSystemComponent.main.simulationSpace == ParticleSystemSimulationSpace.Local)
			{
				this.particles[i].position = base.transform.InverseTransformPoint(vector);
			}
			else
			{
				this.particles[i].position = vector;
			}
		}
		this.particleSystemComponent.SetParticles(this.particles, num);
	}

	private void OnDestroy()
	{
		if (this.bakedMesh != null)
		{
			Object.Destroy(this.bakedMesh);
		}
	}

	[SerializeField]
	private SkinnedMeshRenderer targetSkinnedMesh;

	private ParticleSystem particleSystemComponent;

	private ParticleSystem.Particle[] particles;

	private Mesh bakedMesh;

	private Vector3[] vertexPositions;
}
