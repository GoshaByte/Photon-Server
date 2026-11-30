using System;
using TMPro;
using UnityEngine;

namespace Voxels
{
	public class VoxelSpawnableDeposit : SpawnableEntityDeposit
	{
		private void SetCounter(int count)
		{
			this.text.text = count.ToString();
		}

		public override void OnEntityStateChange(long prevState, long newState)
		{
			base.OnEntityStateChange(prevState, newState);
			this.SetCounter(Mathf.Max(0, (int)newState));
		}

		[SerializeField]
		private TMP_Text text;
	}
}
