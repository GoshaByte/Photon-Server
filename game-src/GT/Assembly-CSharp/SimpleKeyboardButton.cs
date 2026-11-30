using System;
using UnityEngine;
using UnityEngine.Events;

public class SimpleKeyboardButton : SimpleButton
{
	public string KeyValue
	{
		get
		{
			return this.keyValue;
		}
	}

	public SimpleKeyboardButton.ButtonFunction Function
	{
		get
		{
			return this.buttonFunction;
		}
	}

	protected override void handlePress(bool isLeft)
	{
		UnityEvent<string> keyPress = this.KeyPress;
		if (keyPress != null)
		{
			keyPress.Invoke(this.keyValue);
		}
		Action<SimpleKeyboardButton, bool> onKeyPress = this.OnKeyPress;
		if (onKeyPress == null)
		{
			return;
		}
		onKeyPress(this, isLeft);
	}

	[SerializeField]
	private string keyValue;

	[SerializeField]
	private SimpleKeyboardButton.ButtonFunction buttonFunction;

	[SerializeField]
	private UnityEvent<string> KeyPress;

	public Action<SimpleKeyboardButton, bool> OnKeyPress;

	public enum ButtonFunction
	{
		NONE,
		CURSOR_BACK,
		CURSOR_FWD,
		DELETE
	}
}
