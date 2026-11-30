using System;

namespace GorillaTagScripts
{
	public class BuilderOptionButton : GorillaPressableButton
	{
		public void Setup(Action<BuilderOptionButton, bool> onPressed)
		{
			this.onOptionPressed = onPressed;
		}

		public override void ButtonActivationWithHand(bool isLeftHand)
		{
			Action<BuilderOptionButton, bool> action = this.onOptionPressed;
			if (action == null)
			{
				return;
			}
			action(this, isLeftHand);
		}

		public void SetPressed(bool pressed)
		{
			this.buttonRenderer.material = (pressed ? this.pressedMaterial : this.unpressedMaterial);
		}

		private Action<BuilderOptionButton, bool> onOptionPressed;
	}
}
