using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PlayerNameText : MonoBehaviour, IBuildValidation
{
	private void OnEnable()
	{
		this.FetchName();
	}

	public void FetchName()
	{
		VRRig vrrig = null;
		List<VRRig> list = new List<VRRig>();
		switch (this.mode)
		{
		case PlayerNameText.Mode.CosmeticOwner:
			vrrig = base.GetComponentInParent<VRRig>();
			break;
		case PlayerNameText.Mode.LocalPlayer:
			vrrig = VRRig.LocalRig;
			break;
		case PlayerNameText.Mode.NearestPlayer:
			VRRigCache.Instance.GetActiveRigs(list);
			vrrig = this.getNearest(list);
			break;
		case PlayerNameText.Mode.NearestOtherPlayer:
			VRRigCache.Instance.GetAllUsedRigs(list);
			vrrig = this.getNearest(list);
			break;
		case PlayerNameText.Mode.FurthestPlayer:
			VRRigCache.Instance.GetActiveRigs(list);
			vrrig = this.getFurthest(list);
			break;
		case PlayerNameText.Mode.FurthestOtherPlayer:
			VRRigCache.Instance.GetAllUsedRigs(list);
			vrrig = this.getFurthest(list);
			break;
		case PlayerNameText.Mode.RandomPlayer:
			VRRigCache.Instance.GetActiveRigs(list);
			if (list.Count > 0)
			{
				vrrig = list[Random.Range(0, list.Count)];
			}
			break;
		case PlayerNameText.Mode.RandomOtherPlayer:
			VRRigCache.Instance.GetAllUsedRigs(list);
			if (list.Count > 0)
			{
				vrrig = list[Random.Range(0, list.Count)];
			}
			break;
		}
		this.tmp_text.text = ((vrrig != null) ? vrrig.playerNameVisible : "MONKE");
	}

	private VRRig getNearest(List<VRRig> rigs)
	{
		VRRig vrrig = null;
		float num = float.PositiveInfinity;
		for (int i = 0; i < rigs.Count; i++)
		{
			float num2 = Vector3.Distance(rigs[i].transform.position, base.transform.position);
			if (num2 < num)
			{
				vrrig = rigs[i];
				num = num2;
			}
		}
		return vrrig;
	}

	private VRRig getFurthest(List<VRRig> rigs)
	{
		VRRig vrrig = null;
		float num = 0f;
		for (int i = 0; i < rigs.Count; i++)
		{
			float num2 = Vector3.Distance(rigs[i].transform.position, base.transform.position);
			if (num2 > num)
			{
				vrrig = rigs[i];
				num = num2;
			}
		}
		return vrrig;
	}

	bool IBuildValidation.BuildValidationCheck()
	{
		if (this.tmp_text == null)
		{
			Debug.Log("Hey Monke!! You gotta gimme a TMP_Text object!");
			return false;
		}
		return true;
	}

	[SerializeField]
	private PlayerNameText.Mode mode;

	[SerializeField]
	private TMP_Text tmp_text;

	private enum Mode
	{
		CosmeticOwner,
		LocalPlayer,
		NearestPlayer,
		NearestOtherPlayer,
		FurthestPlayer,
		FurthestOtherPlayer,
		RandomPlayer,
		RandomOtherPlayer
	}
}
