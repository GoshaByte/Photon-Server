using System;

namespace Voxels
{
	[Serializable]
	public struct Voxel
	{
		public Voxel(byte material, byte density)
		{
			this.Material = material;
			this.Density = density;
		}

		public byte Material;

		public byte Density;
	}
}
