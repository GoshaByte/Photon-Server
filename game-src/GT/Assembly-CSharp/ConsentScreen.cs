using System;
using System.Collections.Generic;
using System.Text;
using GorillaLocomotion;
using TMPro;
using UnityEngine;

public class ConsentScreen : MonoBehaviour
{
	private void Awake()
	{
		if (ConsentScreen._activeReference == null)
		{
			ConsentScreen._activeReference = this;
		}
		else if (ConsentScreen._activeReference != this)
		{
			return;
		}
		if (this.popupRoot == null || this.promptText == null || this.resultText == null || this.yesButton == null || this.noButton == null)
		{
			Debug.LogError("[ConsentScreen] Popup references are not wired on the prefab; consent will be denied by default");
			this.popupRoot = null;
			return;
		}
		this.yesButton.HoldComplete += delegate
		{
			this.OnChoice(true);
		};
		this.noButton.HoldComplete += delegate
		{
			this.OnChoice(false);
		};
		this.popupRoot.SetActive(false);
	}

	private void OnDestroy()
	{
		if (ConsentScreen._activeReference == this)
		{
			ConsentScreen._activeReference = null;
		}
	}

	public static void StartConsentFlow(string itemDisplayName, List<ConsentScreen.ConsentCost> costs, Action<bool, Action<string>> OnConsentChosen)
	{
		if (ConsentScreen._activeReference == null || ConsentScreen._activeReference.popupRoot == null)
		{
			Debug.LogError("[ConsentScreen] No active consent screen instance; denying consent by default");
			if (OnConsentChosen != null)
			{
				OnConsentChosen(false, delegate(string _)
				{
				});
			}
			return;
		}
		ConsentScreen._activeReference.ShowPrompt(itemDisplayName, costs, OnConsentChosen);
	}

	public static bool IsBusy
	{
		get
		{
			return ConsentScreen._activeReference != null && (ConsentScreen._activeReference.state == ConsentScreen.PopupState.Prompt || ConsentScreen._activeReference.state == ConsentScreen.PopupState.Processing);
		}
	}

	private void ShowPrompt(string itemDisplayName, List<ConsentScreen.ConsentCost> costs, Action<bool, Action<string>> onConsentChosen)
	{
		this.pendingCallback = onConsentChosen;
		bool flag = ConsentScreen.CanAfford(costs);
		this.promptText.text = ConsentScreen.ComposePrompt(itemDisplayName, costs, flag);
		this.promptText.gameObject.SetActive(true);
		this.resultText.gameObject.SetActive(false);
		this.SetButtonsVisible(true);
		this.yesButton.SetInteractable(flag);
		this.state = ConsentScreen.PopupState.Prompt;
		this.popupRoot.SetActive(true);
		this.UpdatePopupTransform();
		Transform transform = ConsentScreen.ResolveHead();
		this.hasPromptOrigin = transform != null;
		this.promptOrigin = (this.hasPromptOrigin ? transform.position : Vector3.zero);
		this.PlayAppearCue();
	}

	private void PlayAppearCue()
	{
		if (this.appearSound != null)
		{
			this.appearSound.Play();
		}
		if (GorillaTagger.Instance != null)
		{
			GorillaTagger.Instance.StartVibration(true, GorillaTagger.Instance.tapHapticStrength * this.appearHapticScale, this.appearHapticDuration);
		}
	}

	private static bool CanAfford(List<ConsentScreen.ConsentCost> costs)
	{
		if (costs == null)
		{
			return true;
		}
		foreach (ConsentScreen.ConsentCost consentCost in costs)
		{
			if (consentCost.HasBalance && consentCost.CurrentBalance < consentCost.Amount)
			{
				return false;
			}
		}
		return true;
	}

	private static string ComposePrompt(string itemDisplayName, List<ConsentScreen.ConsentCost> costs, bool canAfford)
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (!string.IsNullOrEmpty(itemDisplayName))
		{
			stringBuilder.Append("<b>Purchase " + itemDisplayName + "?</b>\n\n");
		}
		if (costs != null)
		{
			foreach (ConsentScreen.ConsentCost consentCost in costs)
			{
				string text = (string.IsNullOrEmpty(consentCost.DisplayName) ? "credits" : consentCost.DisplayName);
				if (consentCost.HasBalance && consentCost.CurrentBalance < consentCost.Amount)
				{
					stringBuilder.Append("<b>You don't have enough " + text + " to complete this purchase.</b>\n\n");
				}
				else if (canAfford)
				{
					stringBuilder.Append(string.Format("<b>You are about to spend {0} {1}.</b>\n\n", consentCost.Amount, text));
					if (consentCost.HasBalance)
					{
						stringBuilder.Append(string.Format("This will leave you with {0} {1}.\n\n", consentCost.CurrentBalance - consentCost.Amount, text));
					}
				}
			}
		}
		if (canAfford)
		{
			stringBuilder.Append("<b>Are you sure?</b>");
		}
		return stringBuilder.ToString().TrimEnd('\n');
	}

	private void OnChoice(bool consented)
	{
		if (this.state != ConsentScreen.PopupState.Prompt)
		{
			return;
		}
		Action<bool, Action<string>> action = this.pendingCallback;
		this.pendingCallback = null;
		if (consented)
		{
			this.SetButtonsVisible(false);
			this.ShowResultText(this.processingText);
			this.state = ConsentScreen.PopupState.Processing;
		}
		else
		{
			this.Hide();
		}
		if (action == null)
		{
			return;
		}
		action(consented, new Action<string>(this.OnAsyncWorkComplete));
	}

	private async void OnAsyncWorkComplete(string result)
	{
		await Awaitable.MainThreadAsync();
		if (!(this == null) && !(this.popupRoot == null))
		{
			if (string.IsNullOrEmpty(result))
			{
				if (this.state == ConsentScreen.PopupState.Processing)
				{
					this.Hide();
				}
			}
			else if (this.state == ConsentScreen.PopupState.Processing)
			{
				this.SetButtonsVisible(false);
				this.ShowResultText(result);
				this.resultHideAt = Time.time + this.resultDisplaySeconds;
				this.state = ConsentScreen.PopupState.Result;
				this.popupRoot.SetActive(true);
			}
		}
	}

	private void Hide()
	{
		this.state = ConsentScreen.PopupState.Hidden;
		this.pendingCallback = null;
		this.popupRoot.SetActive(false);
	}

	private void SetButtonsVisible(bool visible)
	{
		this.yesButton.gameObject.SetActive(visible);
		this.noButton.gameObject.SetActive(visible);
		if (visible)
		{
			this.yesButton.ResetHold();
			this.noButton.ResetHold();
		}
	}

	private void ShowResultText(string message)
	{
		this.promptText.gameObject.SetActive(false);
		this.resultText.gameObject.SetActive(true);
		this.resultText.text = message;
	}

	private void Update()
	{
		ConsentScreen.PopupState popupState = this.state;
		if (popupState != ConsentScreen.PopupState.Prompt)
		{
			if (popupState != ConsentScreen.PopupState.Result)
			{
				return;
			}
			if (Time.time >= this.resultHideAt)
			{
				this.Hide();
			}
		}
		else
		{
			Transform transform = ConsentScreen.ResolveHead();
			if (transform != null)
			{
				if (!this.hasPromptOrigin)
				{
					this.promptOrigin = transform.position;
					this.hasPromptOrigin = true;
					return;
				}
				if (Vector3.Distance(transform.position, this.promptOrigin) >= this.dismissDistanceMeters)
				{
					this.OnChoice(false);
					return;
				}
			}
		}
	}

	private void LateUpdate()
	{
		if (this.state == ConsentScreen.PopupState.Hidden)
		{
			return;
		}
		this.UpdatePopupTransform();
	}

	private void UpdatePopupTransform()
	{
		Transform transform = ConsentScreen.ResolveHead();
		Transform transform2 = this.ResolveWatchAnchor();
		float num = ConsentScreen.ResolvePlayerScale();
		Vector3 vector;
		if (transform2 != null)
		{
			vector = transform2.position + Vector3.up * (this.hoverHeightMeters * num);
			if (transform != null)
			{
				Vector3 vector2 = transform.position - vector;
				if (vector2.sqrMagnitude > 0.0001f)
				{
					vector += vector2.normalized * (this.faceOffsetMeters * num);
				}
			}
		}
		else
		{
			if (!(transform != null))
			{
				return;
			}
			vector = transform.position + transform.forward * (this.fallbackForwardMeters * num) - Vector3.up * (this.fallbackDownMeters * num);
		}
		this.popupRoot.transform.position = vector;
		this.popupRoot.transform.localScale = Vector3.one * num;
		if (transform != null)
		{
			Vector3 vector3 = vector - transform.position;
			if (vector3.sqrMagnitude > 0.0001f)
			{
				this.popupRoot.transform.rotation = Quaternion.LookRotation(vector3, Vector3.up);
			}
		}
	}

	private static Transform ResolveHead()
	{
		if (GorillaTagger.Instance != null && GorillaTagger.Instance.mainCamera != null)
		{
			return GorillaTagger.Instance.mainCamera.transform;
		}
		return null;
	}

	private Transform ResolveWatchAnchor()
	{
		if (this.watchAnchor != null)
		{
			return this.watchAnchor;
		}
		if (VRRig.LocalRig != null && VRRig.LocalRig.vStumpReturnWatch != null)
		{
			this.watchAnchor = VRRig.LocalRig.vStumpReturnWatch.transform;
		}
		return this.watchAnchor;
	}

	private static float ResolvePlayerScale()
	{
		if (VRRig.LocalRig != null)
		{
			return VRRig.LocalRig.scaleFactor;
		}
		if (GTPlayer.Instance != null)
		{
			return GTPlayer.Instance.scale;
		}
		return 1f;
	}

	[Header("Wiring")]
	[SerializeField]
	private GameObject popupRoot;

	[SerializeField]
	private TextMeshProUGUI promptText;

	[SerializeField]
	private TextMeshProUGUI resultText;

	[SerializeField]
	private ConsentHoldButton yesButton;

	[SerializeField]
	private ConsentHoldButton noButton;

	[Header("Timing")]
	[SerializeField]
	private float resultDisplaySeconds = 3f;

	[Header("Dismissal")]
	[Tooltip("Prompt auto-dismisses (counts as NO) when the player moves this many meters from where it appeared.")]
	[SerializeField]
	private float dismissDistanceMeters = 5f;

	[Header("Popup Cue")]
	[SerializeField]
	private AudioSource appearSound;

	[Tooltip("Haptic buzz on the watch hand when the prompt appears")]
	[SerializeField]
	private float appearHapticScale = 1f;

	[SerializeField]
	private float appearHapticDuration = 0.15f;

	[Header("Placement")]
	[Tooltip("How far above the VStump watch the popup floats, in meters at 1x player scale.")]
	[SerializeField]
	private float hoverHeightMeters = 0.15f;

	[SerializeField]
	private float faceOffsetMeters = 0.08f;

	[Tooltip("Used only when the watch can't be found: popup floats this far in front of the face.")]
	[SerializeField]
	private float fallbackForwardMeters = 0.45f;

	[Tooltip("Used only when the watch can't be found: popup sits this far below eye level.")]
	[SerializeField]
	private float fallbackDownMeters = 0.05f;

	[Header("Text")]
	[SerializeField]
	private string processingText = "Processing...";

	private static ConsentScreen _activeReference;

	private ConsentScreen.PopupState state;

	private Action<bool, Action<string>> pendingCallback;

	private Vector3 promptOrigin;

	private bool hasPromptOrigin;

	private float resultHideAt;

	private Transform watchAnchor;

	public struct ConsentCost
	{
		public string DisplayName;

		public int Amount;

		public int CurrentBalance;

		public bool HasBalance;
	}

	private enum PopupState
	{
		Hidden,
		Prompt,
		Processing,
		Result
	}
}
