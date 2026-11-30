using System;
using ExitGames.Client.Photon;
using Photon.Pun;

namespace GorillaNetworking.ScheduledEvents
{
	public class TestScheduledEventStateCycleButton : GorillaPressableButton
	{
		public override void ButtonActivation()
		{
			if (PhotonNetwork.CurrentRoom == null)
			{
				base.SetText("(no room)");
				return;
			}
			string text = TestScheduledEventStateCycleButton.NextState(TestScheduledEventStateCycleButton.ReadState());
			Hashtable hashtable = new Hashtable { { "scheduledEventState", text } };
			PhotonNetwork.CurrentRoom.SetCustomProperties(hashtable, null, null);
			this.RenderState(text);
		}

		private void Update()
		{
			string text = TestScheduledEventStateCycleButton.ReadState();
			if (text != this.lastRenderedState)
			{
				this.RenderState(text);
			}
		}

		private static string ReadState()
		{
			if (PhotonNetwork.CurrentRoom == null)
			{
				return null;
			}
			object obj;
			PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue("scheduledEventState", out obj);
			return obj as string;
		}

		private static string NextState(string current)
		{
			if (current == "regular")
			{
				return "event-in-progress";
			}
			if (current == "event-in-progress")
			{
				return "post-event";
			}
			return "regular";
		}

		private void RenderState(string state)
		{
			this.lastRenderedState = state;
			base.SetText(state ?? "(unset)");
		}

		private string lastRenderedState;
	}
}
