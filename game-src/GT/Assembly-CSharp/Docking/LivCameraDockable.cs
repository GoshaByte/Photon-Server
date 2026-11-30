using System;
using Liv.Lck.GorillaTag;

namespace Docking
{
	public class LivCameraDockable : Dockable
	{
		public override void Dock()
		{
			base.Dock();
			if (this.currentDock is LivCameraDock)
			{
				GTLckController gtlckController = base.GetComponent<GTLckController>() ?? base.GetComponentInParent<GTLckController>();
				if (gtlckController != null)
				{
					gtlckController.ApplyCameraSettings(((LivCameraDock)this.currentDock).cameraSettings);
					this.rotate = !gtlckController.IsTabletFollowingPlayer;
				}
			}
		}
	}
}
