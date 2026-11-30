using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class DearLemmingKiosk : MonoBehaviour
{
	public int NextSubmit
	{
		get
		{
			return this.nextSubmit;
		}
	}

	public bool CanSubmit
	{
		get
		{
			return this.canSubmit;
		}
	}

	public void Fetch()
	{
		if (Time.time - this.fetchTime < 300f)
		{
			return;
		}
		this.fetchTime = Time.time;
		DearLemmingController.instance.CheckCanSubmit();
	}

	public void Send()
	{
		if (!this.canSubmit && (float)this.nextSubmit - Time.time >= 0f)
		{
			this.popUp.text = "Your last message has been delivered. You can send another in " + this.secondsToTimeSpanString((float)this.nextSubmit - Time.time) + ".";
			this.popUp.gameObject.SetActive(true);
			return;
		}
		if (this.src.Text.Length > 6)
		{
			DearLemmingController.instance.SubmitMessage(this.src.Text);
			return;
		}
		this.popUp.text = "That's a little too short... type a little more!";
		this.popUp.gameObject.SetActive(true);
	}

	private string secondsToTimeSpanString(float s)
	{
		TimeSpan timeSpan = new TimeSpan(0, 0, 0, Mathf.FloorToInt(s));
		if (timeSpan.Days > 0)
		{
			return string.Format("{0} days, {1} hours, {2} minutes, and {3} seconds", new object[] { timeSpan.Days, timeSpan.Hours, timeSpan.Minutes, timeSpan.Seconds });
		}
		if (timeSpan.Hours > 0)
		{
			return string.Format("{0} hours, {1} minutes, and {2} seconds", timeSpan.Hours, timeSpan.Minutes, timeSpan.Seconds);
		}
		if (timeSpan.Minutes > 0)
		{
			return string.Format("{0} minutes, and {1} seconds", timeSpan.Minutes, timeSpan.Seconds);
		}
		return string.Format("{0} seconds", timeSpan.Seconds);
	}

	private void OnEnable()
	{
		DearLemmingController.instance.OnSubmitComplete += this.Instance_OnSubmitComplete;
		DearLemmingController.instance.OnCheckComplete += this.Instance_OnCheckComplete;
		this.Fetch();
	}

	private void Instance_OnCheckComplete(DearLemmingController.DearLemmingResponse obj)
	{
		Debug.Log("DearLemmingKiosk :: Instance_OnCheckComplete");
		if (obj.Error.IsNullOrEmpty())
		{
			this.SetData(obj);
		}
	}

	private void Instance_OnSubmitComplete(DearLemmingController.DearLemmingResponse obj)
	{
		Debug.Log("DearLemmingKiosk :: Instance_OnSubmitComplete");
		if (obj.Error.IsNullOrEmpty())
		{
			UnityEvent submitSuccess = this.SubmitSuccess;
			if (submitSuccess != null)
			{
				submitSuccess.Invoke();
			}
			this.SetData(obj);
			this.popUp.text = "message sent!";
			this.popUp.gameObject.SetActive(true);
			return;
		}
		UnityEvent submitFail = this.SubmitFail;
		if (submitFail != null)
		{
			submitFail.Invoke();
		}
		this.popUp.text = "message could not be sent at this time. try again later.";
		this.popUp.gameObject.SetActive(true);
	}

	private void SetData(DearLemmingController.DearLemmingResponse obj)
	{
		SimpleCountdown simpleCountdown = this.countDown;
		simpleCountdown.ManualCountdownComplete = (Action)Delegate.Remove(simpleCountdown.ManualCountdownComplete, new Action(this.countDownComplete));
		this.fetchTime = Time.time;
		this.nextSubmit = 0;
		this.canSubmit = obj.CanSubmit;
		if (!this.canSubmit)
		{
			this.nextSubmit = Mathf.CeilToInt(Time.time) + (int)obj.SecondsUntilNextSubmit.Value;
			this.countDown.gameObject.SetActive(true);
			this.countDown.StartCountdown((int)obj.SecondsUntilNextSubmit.Value);
			SimpleCountdown simpleCountdown2 = this.countDown;
			simpleCountdown2.ManualCountdownComplete = (Action)Delegate.Combine(simpleCountdown2.ManualCountdownComplete, new Action(this.countDownComplete));
		}
		this.ready.SetActive(!this.countDown.gameObject.activeInHierarchy);
		UnityEvent refreshed = this.Refreshed;
		if (refreshed == null)
		{
			return;
		}
		refreshed.Invoke();
	}

	private void countDownComplete()
	{
		SimpleCountdown simpleCountdown = this.countDown;
		simpleCountdown.ManualCountdownComplete = (Action)Delegate.Remove(simpleCountdown.ManualCountdownComplete, new Action(this.countDownComplete));
		this.countDown.gameObject.SetActive(false);
		this.ready.SetActive(true);
	}

	private void OnDisable()
	{
		DearLemmingController.instance.OnSubmitComplete -= this.Instance_OnSubmitComplete;
		DearLemmingController.instance.OnCheckComplete -= this.Instance_OnCheckComplete;
		SimpleCountdown simpleCountdown = this.countDown;
		simpleCountdown.ManualCountdownComplete = (Action)Delegate.Remove(simpleCountdown.ManualCountdownComplete, new Action(this.countDownComplete));
	}

	private void OnDestroy()
	{
		DearLemmingController.instance.OnSubmitComplete -= this.Instance_OnSubmitComplete;
		DearLemmingController.instance.OnCheckComplete -= this.Instance_OnCheckComplete;
		SimpleCountdown simpleCountdown = this.countDown;
		simpleCountdown.ManualCountdownComplete = (Action)Delegate.Remove(simpleCountdown.ManualCountdownComplete, new Action(this.countDownComplete));
	}

	[SerializeField]
	private TypingTarget src;

	[SerializeField]
	private TMP_Text popUp;

	[SerializeField]
	private SimpleCountdown countDown;

	[SerializeField]
	private GameObject ready;

	[SerializeField]
	private UnityEvent Refreshed;

	[SerializeField]
	private UnityEvent SubmitSuccess;

	[SerializeField]
	private UnityEvent SubmitFail;

	private bool canSubmit = true;

	private int nextSubmit;

	private float fetchTime = -300f;
}
