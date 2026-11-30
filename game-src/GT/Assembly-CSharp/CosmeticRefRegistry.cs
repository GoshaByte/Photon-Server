using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Cosmetics/Cosmetic Ref Registry")]
public class CosmeticRefRegistry : MonoBehaviour
{
	private void Awake()
	{
		foreach (CosmeticRefTarget cosmeticRefTarget in this.builtInRefTargets)
		{
			this.Register(cosmeticRefTarget.id, cosmeticRefTarget.gameObject);
		}
	}

	public void Register(CosmeticRefID partID, GameObject part)
	{
		this.partsTable[(int)partID] = part;
	}

	public void Unregister(CosmeticRefID partID, GameObject part)
	{
		if (this.partsTable[(int)partID] != part)
		{
			return;
		}
		this.partsTable[(int)partID] = null;
		foreach (CosmeticRefTarget cosmeticRefTarget in this.builtInRefTargets)
		{
			if (cosmeticRefTarget != null && cosmeticRefTarget.id == partID)
			{
				this.partsTable[(int)partID] = cosmeticRefTarget.gameObject;
				return;
			}
		}
	}

	public GameObject Get(CosmeticRefID partID)
	{
		return this.partsTable[(int)partID];
	}

	private GameObject[] partsTable = new GameObject[9];

	[SerializeField]
	private CosmeticRefTarget[] builtInRefTargets;
}
