using System;
using System.Collections.Generic;
using GorillaExtensions;
using GorillaTag;
using GorillaTag.CosmeticSystem;
using UnityEngine;

[AddComponentMenu("GorillaTag/Cosmetics/Cosmetic Status Material Mirror")]
public class CosmeticStatusMaterialMirror : MonoBehaviour, ISpawnable
{
	public bool IsSpawned { get; set; }

	public ECosmeticSelectSide CosmeticSelectedSide { get; set; }

	public void OnSpawn(VRRig newRig)
	{
		this.SetRig(newRig);
	}

	public void OnDespawn()
	{
		this.SetRig(null);
	}

	protected void OnEnable()
	{
		if (ApplicationQuittingState.IsQuitting)
		{
			return;
		}
		if (this.rig == null)
		{
			this.rig = base.GetComponentInParent<VRRig>(true);
		}
		if (this.hasStarted)
		{
			this.Subscribe();
		}
	}

	protected void Start()
	{
		this.hasStarted = true;
		this.ValidateSlots();
		this.Subscribe();
	}

	protected void OnDisable()
	{
		if (ApplicationQuittingState.IsQuitting)
		{
			return;
		}
		this.Unsubscribe();
		this.Restore();
	}

	public void SetRig(VRRig newRig)
	{
		if (newRig == this.rig)
		{
			return;
		}
		this.Unsubscribe();
		this.Restore();
		this.rig = newRig;
		if (base.isActiveAndEnabled && this.hasStarted)
		{
			this.Subscribe();
		}
	}

	private void Subscribe()
	{
		if (this.isSubscribed || this.rig == null)
		{
			return;
		}
		VRRig vrrig = this.rig;
		vrrig.OnMaterialIndexChanged = (Action<int, int>)Delegate.Combine(vrrig.OnMaterialIndexChanged, new Action<int, int>(this.OnMatChanged));
		this.isSubscribed = true;
		this.OnMatChanged(-1, this.rig.setMatIndex);
	}

	private void Unsubscribe()
	{
		if (!this.isSubscribed)
		{
			return;
		}
		if (this.rig != null)
		{
			VRRig vrrig = this.rig;
			vrrig.OnMaterialIndexChanged = (Action<int, int>)Delegate.Remove(vrrig.OnMaterialIndexChanged, new Action<int, int>(this.OnMatChanged));
		}
		this.isSubscribed = false;
	}

	private void OnMatChanged(int oldIndex, int newIndex)
	{
		Material statusMaterial = this.GetStatusMaterial(newIndex);
		if (statusMaterial == null)
		{
			this.Restore();
			return;
		}
		this.Apply(statusMaterial);
	}

	private Material GetStatusMaterial(int matIndex)
	{
		if (matIndex <= 0 || this.rig == null)
		{
			return null;
		}
		if (Array.IndexOf<int>(this.ignoredMatIndexes, matIndex) >= 0)
		{
			return null;
		}
		foreach (CosmeticStatusMaterialMirror.StatusOverride statusOverride in this.overrides)
		{
			if (statusOverride.material != null && statusOverride.matIndexes != null && Array.IndexOf<int>(statusOverride.matIndexes, matIndex) >= 0)
			{
				return statusOverride.material;
			}
		}
		Material[] materialsToChangeTo = this.rig.materialsToChangeTo;
		if (matIndex >= materialsToChangeTo.Length)
		{
			return null;
		}
		return materialsToChangeTo[matIndex];
	}

	private void Apply(Material statusMat)
	{
		if (!this.isStatusApplied)
		{
			if (this.cachedMaterials == null)
			{
				this.cachedMaterials = new Material[this.targets.Length][];
			}
			for (int i = 0; i < this.targets.Length; i++)
			{
				Renderer renderer = this.targets[i].renderer;
				this.cachedMaterials[i] = ((renderer != null) ? renderer.sharedMaterials : null);
			}
			this.isStatusApplied = true;
		}
		for (int j = 0; j < this.targets.Length; j++)
		{
			CosmeticStatusMaterialMirror.Target target = this.targets[j];
			if (!(target.renderer == null))
			{
				target.renderer.GetSharedMaterials(CosmeticStatusMaterialMirror.matsCache);
				if (target.slots == null || target.slots.Length == 0)
				{
					for (int k = 0; k < CosmeticStatusMaterialMirror.matsCache.Count; k++)
					{
						CosmeticStatusMaterialMirror.matsCache[k] = statusMat;
					}
				}
				else
				{
					foreach (int num in target.slots)
					{
						if (num >= 0 && num < CosmeticStatusMaterialMirror.matsCache.Count)
						{
							CosmeticStatusMaterialMirror.matsCache[num] = statusMat;
						}
					}
				}
				target.renderer.SetSharedMaterials(CosmeticStatusMaterialMirror.matsCache);
			}
		}
		CosmeticStatusMaterialMirror.matsCache.Clear();
	}

	private void ValidateSlots()
	{
		foreach (CosmeticStatusMaterialMirror.Target target in this.targets)
		{
			if (!(target.renderer == null) && target.slots != null)
			{
				int num = target.renderer.sharedMaterials.Length;
				foreach (int num2 in target.slots)
				{
					if (num2 < 0 || num2 >= num)
					{
						GTDev.LogError<string>(string.Format("[CosmeticStatusMaterialMirror] ERROR!!!  Slot {0} out of range on \"{1}\". ", num2, target.renderer.name) + "Path=" + base.transform.GetPathQ(), this, null);
					}
				}
			}
		}
	}

	private void Restore()
	{
		if (!this.isStatusApplied)
		{
			return;
		}
		this.isStatusApplied = false;
		for (int i = 0; i < this.targets.Length; i++)
		{
			Renderer renderer = this.targets[i].renderer;
			if (renderer != null && this.cachedMaterials[i] != null)
			{
				renderer.sharedMaterials = this.cachedMaterials[i];
			}
			this.cachedMaterials[i] = null;
		}
	}

	[Tooltip("Renderers that take on the status material")]
	[SerializeField]
	private CosmeticStatusMaterialMirror.Target[] targets = Array.Empty<CosmeticStatusMaterialMirror.Target>();

	[Tooltip("[Optional] Per-status material replacements, e.g. a lava material authored for this mesh's UVs. Statuses not listed here (or with no material assigned) use the VRRig's status material")]
	[SerializeField]
	private CosmeticStatusMaterialMirror.StatusOverride[] overrides = Array.Empty<CosmeticStatusMaterialMirror.StatusOverride>();

	[Tooltip("[Optional] Statuses this cosmetic should not react to")]
	[SerializeField]
	private int[] ignoredMatIndexes = Array.Empty<int>();

	private VRRig rig;

	private Material[][] cachedMaterials;

	private bool isStatusApplied;

	private bool isSubscribed;

	private bool hasStarted;

	private static readonly List<Material> matsCache = new List<Material>(8);

	[Serializable]
	private struct Target
	{
		[Tooltip("Renderer inside this cosmetic that should take on the status material")]
		public Renderer renderer;

		[Tooltip("[Optional] Indices into the renderer's Materials list (one per sub-mesh, e.g. 0 = Body, 1 = Chest, 2 = Tail). Leave empty to replace every slot. List specific indices to replace only those and keep the rest")]
		public int[] slots;
	}

	[Serializable]
	private struct StatusOverride
	{
		public int[] matIndexes;

		public Material material;
	}
}
