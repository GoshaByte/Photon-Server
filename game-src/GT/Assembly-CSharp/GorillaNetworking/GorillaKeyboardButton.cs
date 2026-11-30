using System;
using TMPro;
using UnityEngine;

namespace GorillaNetworking
{
	public class GorillaKeyboardButton : GorillaKeyButton<GorillaKeyboardBindings>
	{
		protected override void OnButtonPressedEvent()
		{
			GameEvents.OnGorrillaKeyboardButtonPressedEvent.Invoke(this.Binding);
		}

		protected override void OnEnableEvents()
		{
			base.OnEnableEvents();
			GorillaComputer.RegisterOnKeyLabelColorsChanged(new Action(this.UpdateOptionColor));
			this.UpdateOptionColor();
		}

		protected override void OnDisableEvents()
		{
			GorillaComputer.UnregisterOnKeyLabelColorsChanged(new Action(this.UpdateOptionColor));
			base.OnDisableEvents();
		}

		private void UpdateOptionColor()
		{
			GorillaComputer instance = GorillaComputer.instance;
			Color color;
			base.SetUnpressedColorOverride((instance != null && instance.TryGetKeyLabelColor(this.Binding, out color)) ? new Color?(color) : GorillaComputer.GetFunctionKeyColor(this.Binding));
			if (GorillaComputer.GetFunctionKeyColor(this.Binding) != null)
			{
				TextMeshPro textMeshPro = ((this.ButtonText != null) ? this.ButtonText : base.GetComponentInChildren<TextMeshPro>(true));
				if (textMeshPro != null)
				{
					textMeshPro.color = GorillaComputer.FunctionKeyTextColor;
				}
			}
		}
	}
}
