using System;
using UnityEngine;

namespace Voxels
{
	public static class VoxelEvents
	{
		public static event VoxelEvents.ResourcesMinedAuthorityDelegate OnResourcesMinedAuthority;

		public static event VoxelEvents.ResourcesMinedDelegate OnResourcesMined;

		public static void HandleResourceMinedAuthority(NetPlayer player, VoxelWorld world, int[] amounts)
		{
			VoxelEvents.ResourcesMinedAuthorityDelegate onResourcesMinedAuthority = VoxelEvents.OnResourcesMinedAuthority;
			if (onResourcesMinedAuthority == null)
			{
				return;
			}
			onResourcesMinedAuthority(player, world, amounts);
		}

		public static void HandleResourceMined(VoxelWorld world, Vector3 hitPoint, Vector3 hitNormal, int[] amounts)
		{
			world.MaterialSet.PlayDigFX(hitPoint, hitNormal, amounts);
			VoxelEvents.ResourcesMinedDelegate onResourcesMined = VoxelEvents.OnResourcesMined;
			if (onResourcesMined == null)
			{
				return;
			}
			onResourcesMined(world, hitPoint, hitNormal, amounts);
		}

		public delegate void ResourcesMinedAuthorityDelegate(NetPlayer player, VoxelWorld world, int[] amounts);

		public delegate void ResourcesMinedDelegate(VoxelWorld world, Vector3 hitPoint, Vector3 hitNormal, int[] amounts);
	}
}
