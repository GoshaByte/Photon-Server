using System;
using TMPro;
using UnityEngine;

namespace GorillaNetworking.Store
{
	public sealed class GtfcPriceLabel : MonoBehaviour
	{
		public void SetText(string text)
		{
			this._label.text = text;
		}

		[SerializeField]
		private TMP_Text _label;
	}
}
