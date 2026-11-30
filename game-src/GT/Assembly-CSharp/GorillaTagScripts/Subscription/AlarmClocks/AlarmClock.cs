using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.Subscription.AlarmClocks
{
	public sealed class AlarmClock : MonoBehaviour
	{
		public string Key
		{
			get
			{
				return this._key;
			}
		}

		public bool Initialized { get; private set; }

		public bool IsVIMOnly
		{
			get
			{
				if (!this._vim_only_fetched)
				{
					this._isVIMOnly = AlarmClockManager.IsVIMOnly(this._key);
					this._vim_only_fetched = true;
				}
				return this._isVIMOnly;
			}
		}

		public bool ShouldBePressable
		{
			get
			{
				return !this.IsVIMOnly || SubscriptionManager.IsLocalSubscribed();
			}
		}

		private void OnEnable()
		{
			this._button.onPressButton.AddListener(new UnityAction(this.OnButtonPressed));
			this.OnActivate.AddListener(new UnityAction(this.OnActivateCallback));
			this.OnDeactivate.AddListener(new UnityAction(this.OnDeactivateCallback));
			base.StartCoroutine(this.ActivateCoroutine());
		}

		private IEnumerator ActivateCoroutine()
		{
			while (!AlarmClockManager.Instance || !AlarmClockManager.Instance.Initialized)
			{
				yield return null;
			}
			this._VIMLabel.SetActive(this.IsVIMOnly);
			this._button.SetIsSubscriberButton(this.IsVIMOnly);
			if (AlarmClockManager.Instance.ActiveKey == this._key)
			{
				this.OnActivateCallback();
			}
			else
			{
				this.OnDeactivateCallback();
			}
			this.Initialized = true;
			yield break;
		}

		private void OnDisable()
		{
			this._button.onPressButton.RemoveListener(new UnityAction(this.OnButtonPressed));
			this.OnActivate.RemoveListener(new UnityAction(this.OnActivateCallback));
			this.OnDeactivate.RemoveListener(new UnityAction(this.OnDeactivateCallback));
			base.StopAllCoroutines();
		}

		private void OnButtonPressed()
		{
			if (!this.Initialized)
			{
				return;
			}
			if (Time.time < this._lastTouchTime + 0.25f)
			{
				return;
			}
			if (!this.ShouldBePressable)
			{
				return;
			}
			this._lastTouchTime = Time.time;
			this.ToggleAlarmClock();
		}

		[ContextMenu("Set Alarm Clock")]
		private void ToggleAlarmClock()
		{
			AlarmClockManager.ToggleAlarmClock(this);
		}

		private void OnActivateCallback()
		{
			this._alarmClockOff.SetActive(false);
			this._button.buttonRenderer.material.color = Color.red;
		}

		private void OnDeactivateCallback()
		{
			this._alarmClockOff.SetActive(true);
			this._button.buttonRenderer.material.color = (this.ShouldBePressable ? Color.white : new Color(0.33f, 0.33f, 0.33f));
		}

		private const float TouchDebouncePeriod = 0.25f;

		[SerializeField]
		private string _key;

		[SerializeField]
		private GorillaPressableButton _button;

		[SerializeField]
		private GameObject _VIMLabel;

		[SerializeField]
		private GameObject _alarmClockOff;

		public UnityEvent OnActivate;

		public UnityEvent OnDeactivate;

		private float _lastTouchTime = float.MinValue;

		private bool _isVIMOnly;

		private bool _vim_only_fetched;
	}
}
