using System;
using System.Collections;
using System.Runtime.CompilerServices;
using System.Text;
using GorillaLocomotion;
using UnityEngine;

namespace GorillaTagScripts.StatusMessage
{
	public sealed class StatusMessageManager : MonoBehaviour
	{
		private IEnumerator Start()
		{
			string message = null;
			if (!string.IsNullOrWhiteSpace(this.debugText))
			{
				message = this.debugText;
			}
			else
			{
				yield return StatusMessageManager.FetchStatusMessage(delegate(string m)
				{
					message = m;
				});
			}
			if (!string.IsNullOrWhiteSpace(message))
			{
				yield return this.ShowStatusMessage(message);
			}
			Object.Destroy(base.gameObject);
			yield break;
		}

		private static IEnumerator FetchStatusMessage(Action<string> onComplete)
		{
			StatusMessageManager.<FetchStatusMessage>d__8 <FetchStatusMessage>d__ = new StatusMessageManager.<FetchStatusMessage>d__8(0);
			<FetchStatusMessage>d__.onComplete = onComplete;
			return <FetchStatusMessage>d__;
		}

		private IEnumerator ShowStatusMessage(string message)
		{
			while (!GTPlayer.hasInstance)
			{
				yield return null;
			}
			while (!GorillaTagger.hasInstance || !GorillaTagger.Instance.mainCamera)
			{
				yield return null;
			}
			while (PrivateUIRoom.GetInOverlay())
			{
				yield return null;
			}
			PersistLog.Log("[StatusMessageManager] Showing status message: " + message);
			PrivateUIRoom.ForceStartOverlay(PrivateUIRoom.OverlaySource.StatusMessage, FormattableString.Invariant(FormattableStringFactory.Create("<size={0}%>{1}</size>", new object[]
			{
				this.textSizePercent,
				StatusMessageManager.WordWrap(message.ToUpperInvariant(), this.lineWidth)
			})));
			yield return new WaitForSeconds(10f);
			PrivateUIRoom.StopForcedOverlay(PrivateUIRoom.OverlaySource.StatusMessage);
			yield break;
		}

		private static string WordWrap(string text, int maxLineLength)
		{
			if (maxLineLength <= 0)
			{
				return text;
			}
			StringBuilder stringBuilder = new StringBuilder(text.Length + text.Length / maxLineLength);
			string[] array = text.Replace("\r\n", "\n").Split('\n', StringSplitOptions.None);
			for (int i = 0; i < array.Length; i++)
			{
				if (i > 0)
				{
					stringBuilder.Append('\n');
				}
				int num = 0;
				foreach (string text2 in array[i].Split(' ', StringSplitOptions.RemoveEmptyEntries))
				{
					if (num > 0 && num + 1 + text2.Length > maxLineLength)
					{
						stringBuilder.Append('\n');
						num = 0;
					}
					else if (num > 0)
					{
						stringBuilder.Append(' ');
						num++;
					}
					while (text2.Length > maxLineLength - num)
					{
						int num2 = maxLineLength - num;
						stringBuilder.Append(text2, 0, num2).Append('\n');
						text2 = text2.Substring(num2);
						num = 0;
					}
					stringBuilder.Append(text2);
					num += text2.Length;
				}
			}
			return stringBuilder.ToString();
		}

		private const string StaticConfigUrl = "https://static.aa-mothership.com/index.json";

		private const string StatusMessageKey = "f3e9fb19_status_message";

		private const int RequestTimeoutSeconds = 10;

		private const float DisplayDuration = 10f;

		[SerializeField]
		private float textSizePercent = 25f;

		[SerializeField]
		private int lineWidth = 40;

		[TextArea(1, 10)]
		[SerializeField]
		private string debugText;
	}
}
