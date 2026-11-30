using System;
using System.Collections.Generic;
using UnityEngine;

public class SimpleKeyboard : ObservableBehavior
{
	private void Start()
	{
		for (int i = 0; i < this.buttons.Length; i++)
		{
			this.btnPos.Add(this.buttons[i], this.buttons[i].transform.localPosition);
		}
	}

	protected override void UnityOnEnable()
	{
		for (int i = 0; i < this.buttons.Length; i++)
		{
			SimpleKeyboardButton simpleKeyboardButton = this.buttons[i];
			simpleKeyboardButton.OnKeyPress = (Action<SimpleKeyboardButton, bool>)Delegate.Combine(simpleKeyboardButton.OnKeyPress, new Action<SimpleKeyboardButton, bool>(this.buttonPress));
		}
	}

	private void buttonPress(SimpleKeyboardButton b, bool isLeft)
	{
		if (Time.time - this.pressTime < this.coolDown)
		{
			return;
		}
		this.pressTime = Time.time;
		this.lastButton = b;
		switch (b.Function)
		{
		case SimpleKeyboardButton.ButtonFunction.CURSOR_BACK:
			this.typingTarget.MoveCursor(-1);
			break;
		case SimpleKeyboardButton.ButtonFunction.CURSOR_FWD:
			this.typingTarget.MoveCursor(1);
			break;
		case SimpleKeyboardButton.ButtonFunction.DELETE:
			this.typingTarget.Delete();
			break;
		default:
			this.typingTarget.Append(b.KeyValue);
			break;
		}
		if (this.audioClipIndex > 0)
		{
			GorillaTagger.Instance.offlineVRRig.PlayHandTapLocal(this.audioClipIndex, isLeft, 0.05f);
			GorillaTagger.Instance.StartVibration(isLeft, GorillaTagger.Instance.tapHapticStrength / 2f, GorillaTagger.Instance.tapHapticDuration);
		}
	}

	protected override void UnityOnDisable()
	{
		for (int i = 0; i < this.buttons.Length; i++)
		{
			SimpleKeyboardButton simpleKeyboardButton = this.buttons[i];
			simpleKeyboardButton.OnKeyPress = (Action<SimpleKeyboardButton, bool>)Delegate.Remove(simpleKeyboardButton.OnKeyPress, new Action<SimpleKeyboardButton, bool>(this.buttonPress));
		}
	}

	protected override void OnLostObservable()
	{
		for (int i = 0; i < this.buttons.Length; i++)
		{
			this.buttons[i].transform.localPosition = this.btnPos[this.buttons[i]];
		}
	}

	protected override void OnBecameObservable()
	{
		for (int i = 0; i < this.buttons.Length; i++)
		{
			this.buttons[i].transform.localPosition = this.btnPos[this.buttons[i]];
		}
	}

	protected override void ObservableSliceUpdate()
	{
	}

	private void LateUpdate()
	{
		if (!this.observable)
		{
			return;
		}
		if (this.lastButton == null)
		{
			return;
		}
		if (Time.time - this.pressTime >= this.coolDown)
		{
			this.lastButton.transform.localPosition = this.btnPos[this.lastButton];
			this.lastButton = null;
			return;
		}
		this.lastButton.transform.localPosition = this.btnPos[this.lastButton] + new Vector3(0f, (Time.time - this.pressTime) / this.coolDown * -this.keyTravel, 0f);
	}

	private SimpleKeyboardButton lastButton;

	private float pressTime;

	[SerializeField]
	private float coolDown = 0.1f;

	[SerializeField]
	private TypingTarget typingTarget;

	[SerializeField]
	private SimpleKeyboardButton[] buttons;

	[SerializeField]
	private int audioClipIndex = 67;

	private Dictionary<SimpleKeyboardButton, Vector3> btnPos = new Dictionary<SimpleKeyboardButton, Vector3>();

	[SerializeField]
	private float keyTravel = 0.01f;
}
