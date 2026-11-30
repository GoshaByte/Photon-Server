using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Super Infection/SI Resource Region")]
public class SIResourceRegion : SpawnRegion<GameEntity, SIResourceRegion>
{
	public float LastSpawnTime { get; set; }

	public SIResource resourcePrefab;
}
