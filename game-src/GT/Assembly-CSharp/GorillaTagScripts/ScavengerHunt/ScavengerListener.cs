using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.ScavengerHunt
{
	public class ScavengerListener : MonoBehaviour
	{
		private async void OnEnable()
		{
			ScavengerManager.OnHuntCompleted = (Action<string, bool>)Delegate.Combine(ScavengerManager.OnHuntCompleted, new Action<string, bool>(this.OnHuntCompleted));
			ScavengerManager.OnTargetCollected = (Action<string, string, bool>)Delegate.Combine(ScavengerManager.OnTargetCollected, new Action<string, string, bool>(this.OnTargetCollected));
			while (ScavengerManager.Instance == null)
			{
				await Task.Delay(100);
			}
			this.hunt = ScavengerManager.Instance.GetHunt(this.huntName);
			if (this.hunt == null)
			{
				Debug.LogError(string.Concat(new string[] { "ScavengerManager on ", base.name, " couldn't find a hunt named ", this.huntName, ". Check your spelling!" }));
				ScavengerManager.OnHuntCompleted = (Action<string, bool>)Delegate.Remove(ScavengerManager.OnHuntCompleted, new Action<string, bool>(this.OnHuntCompleted));
				ScavengerManager.OnTargetCollected = (Action<string, string, bool>)Delegate.Remove(ScavengerManager.OnTargetCollected, new Action<string, string, bool>(this.OnTargetCollected));
			}
			else if (this.hunt.IsCompleted)
			{
				this.OnHuntCompleted(this.huntName, false);
			}
			else
			{
				this.setStatusText();
			}
		}

		private void setStatusText()
		{
			if (this.displayHuntStatus.Length != 0)
			{
				string text = this.displayHuntStatusHeading;
				for (int i = 0; i < this.hunt.Targets.Count; i++)
				{
					string text2 = this.hunt.Targets[i].DisplayName;
					if (text2.IsNullOrEmpty())
					{
						text2 = this.hunt.Targets[i].TargetName;
					}
					text = string.Concat(new string[]
					{
						text,
						"\n[",
						this.hunt.IsCollected(this.hunt.Targets[i]) ? "X" : " ",
						"] ",
						text2
					});
				}
				for (int j = 0; j < this.displayHuntStatus.Length; j++)
				{
					this.displayHuntStatus[j].text = text;
				}
			}
		}

		private void OnTargetCollected(string huntName, string itemName, bool firstCompletetion)
		{
			if (huntName != this.huntName)
			{
				return;
			}
			UnityEvent<string> onCollected = this.OnCollected;
			if (onCollected != null)
			{
				onCollected.Invoke(itemName);
			}
			if (firstCompletetion)
			{
				this.OnCollectedRealtime.Invoke(itemName);
			}
			this.setStatusText();
		}

		private void OnHuntCompleted(string huntName, bool firstCompletetion)
		{
			if (huntName != this.huntName)
			{
				return;
			}
			UnityEvent onCompleted = this.OnCompleted;
			if (onCompleted != null)
			{
				onCompleted.Invoke();
			}
			if (firstCompletetion)
			{
				this.OnCompletedRealtime.Invoke();
			}
			ScavengerManager.OnHuntCompleted = (Action<string, bool>)Delegate.Remove(ScavengerManager.OnHuntCompleted, new Action<string, bool>(this.OnHuntCompleted));
			ScavengerManager.OnTargetCollected = (Action<string, string, bool>)Delegate.Remove(ScavengerManager.OnTargetCollected, new Action<string, string, bool>(this.OnTargetCollected));
			this.setStatusText();
		}

		private void OnDisable()
		{
			ScavengerManager.OnHuntCompleted = (Action<string, bool>)Delegate.Remove(ScavengerManager.OnHuntCompleted, new Action<string, bool>(this.OnHuntCompleted));
			ScavengerManager.OnTargetCollected = (Action<string, string, bool>)Delegate.Remove(ScavengerManager.OnTargetCollected, new Action<string, string, bool>(this.OnTargetCollected));
		}

		private void OnDestroy()
		{
			ScavengerManager.OnHuntCompleted = (Action<string, bool>)Delegate.Remove(ScavengerManager.OnHuntCompleted, new Action<string, bool>(this.OnHuntCompleted));
			ScavengerManager.OnTargetCollected = (Action<string, string, bool>)Delegate.Remove(ScavengerManager.OnTargetCollected, new Action<string, string, bool>(this.OnTargetCollected));
		}

		[SerializeField]
		private string huntName;

		[SerializeField]
		private UnityEvent OnCompleted;

		[SerializeField]
		private UnityEvent OnCompletedRealtime;

		[SerializeField]
		private UnityEvent<string> OnCollected;

		[SerializeField]
		private UnityEvent<string> OnCollectedRealtime;

		[SerializeField]
		private TMP_Text[] displayHuntStatus;

		[SerializeField]
		private string displayHuntStatusHeading;

		private ScavengerManager.Hunt hunt;
	}
}
