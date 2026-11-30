using System;
using TMPro;
using UnityEngine;

[SelectionBase]
public class RuntimePlaceableSign : MonoBehaviour
{
	public TMP_Text TextField
	{
		get
		{
			return this.textField;
		}
	}

	public SignPlacementManager.SignData SignData
	{
		get
		{
			this.signData.position = base.transform.position;
			this.signData.rotation = base.transform.rotation;
			if (this.textField)
			{
				this.signData.text = this.textField.text;
			}
			return this.signData;
		}
		set
		{
			this.signData = value;
			this.Configure();
		}
	}

	public void Init(SignPlacementManager.SignData data)
	{
		this.signData = data;
		this.Configure();
	}

	private void Configure()
	{
		base.transform.SetPositionAndRotation(this.signData.position, this.signData.rotation);
		if (this.textField)
		{
			this.textField.text = this.signData.text;
		}
	}

	[SerializeField]
	private TMP_Text textField;

	private SignPlacementManager.SignData signData;
}
