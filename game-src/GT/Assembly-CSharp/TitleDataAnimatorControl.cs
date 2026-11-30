using System;
using System.Collections;
using System.Threading.Tasks;
using GorillaNetworking;
using PlayFab;
using UnityEngine;

public class TitleDataAnimatorControl : MonoBehaviour, IBuildValidation
{
	private void OnEnable()
	{
		if (this.animator != null)
		{
			this.stateHash = this.animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
			this.animator.speed = 0f;
			this.animator.Play(this.stateHash, 0, 0f);
			this.SetAnimatorFrame();
			return;
		}
		if (this.animation != null)
		{
			this.SetAnimationFrame();
		}
	}

	private async void SetAnimatorFrame()
	{
		while (PlayFabTitleDataCache.Instance == null)
		{
			await Task.Delay(100);
		}
		PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, delegate(string value)
		{
			float num;
			if (float.TryParse(value, out num))
			{
				this.animator.Play(this.stateHash, 0, Mathf.Clamp(num, 0f, 1f));
				base.gameObject.SetActive(true);
				return;
			}
			this.Crash("Bad value in TitleData :: Key: " + this.titleDataKey + " :: Value: " + value);
		}, delegate(PlayFabError err)
		{
			this.Crash(string.Format("Playfab Error :: err: {0}", err));
		}, false);
	}

	private async void SetAnimationFrame()
	{
		while (PlayFabTitleDataCache.Instance == null)
		{
			await Task.Delay(100);
		}
		PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, delegate(string value)
		{
			float num;
			if (float.TryParse(value, out num))
			{
				this.animation.Play();
				using (IEnumerator enumerator = this.animation.GetEnumerator())
				{
					while (enumerator.MoveNext())
					{
						object obj = enumerator.Current;
						AnimationState animationState = (AnimationState)obj;
						if (animationState.weight == 1f)
						{
							animationState.speed = 0f;
							animationState.normalizedTime = Mathf.Clamp(num, 0f, 1f);
							break;
						}
					}
					return;
				}
			}
			this.Crash("Bad value in TitleData :: Key: " + this.titleDataKey + " :: Value: " + value);
		}, delegate(PlayFabError err)
		{
			this.Crash(string.Format("Playfab Error :: err: {0}", err));
		}, false);
	}

	private void Crash(string s)
	{
		Debug.LogError(s);
		base.gameObject.SetActive(false);
	}

	bool IBuildValidation.BuildValidationCheck()
	{
		if (this.animator == null && this.animation == null)
		{
			Debug.Log("You have to hook up an Animator OR an Animation!");
			return false;
		}
		if (this.animator != null && this.animation != null)
		{
			Debug.Log("You have hooked up an Animator AND an Animation! Pick one!");
			return false;
		}
		return true;
	}

	[SerializeField]
	private string titleDataKey;

	[SerializeField]
	private Animator animator;

	[SerializeField]
	private Animation animation;

	private int stateHash;
}
