using System;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DevWatchSelectableItem : MonoBehaviour
{
	public void Init(PhotonView obj)
	{
		this.SelectedObject = obj;
		this.ItemName.text = obj.name;
		this.Button.onClick.AddListener(delegate
		{
			this.OnSelected(this.ItemName.text, this.SelectedObject);
		});
	}

	public Button Button;

	public TextMeshProUGUI ItemName;

	public PhotonView SelectedObject;

	public Action<string, PhotonView> OnSelected;
}
