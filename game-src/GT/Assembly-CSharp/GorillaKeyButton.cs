using System;
using System.Collections;
using System.Globalization;
using GorillaExtensions;
using GorillaTag;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public abstract class GorillaKeyButton<TBinding> : MonoBehaviour where TBinding : Enum
{
	private float PressedTime
	{
		get
		{
			if (!(this.ButtonColorSettings != null))
			{
				return 0f;
			}
			return this.ButtonColorSettings.PressedTime;
		}
	}

	private void Awake()
	{
		if (this.ButtonRenderer == null)
		{
			this.ButtonRenderer = base.GetComponent<Renderer>();
		}
		this.propBlock = new MaterialPropertyBlock();
		this.restLocalPosition = base.transform.localPosition;
	}

	private void OnEnable()
	{
		this.SetLinkedObjectsActive(true);
		this.OnEnableEvents();
	}

	private void OnDisable()
	{
		this.SetLinkedObjectsActive(false);
		this.pressingCollider = null;
		if (this.pressColorRoutine != null)
		{
			this.pressColorRoutine = null;
			this.SetButtonColor(false);
		}
		if (this.pressTravelRoutine != null)
		{
			this.pressTravelRoutine = null;
			base.transform.localPosition = this.restLocalPosition;
		}
		this.OnDisableEvents();
	}

	private void SetLinkedObjectsActive(bool active)
	{
		for (int i = 0; i < this.linkedObjects.Length; i++)
		{
			if (this.linkedObjects[i].IsNotNull())
			{
				this.linkedObjects[i].SetActive(active);
			}
		}
	}

	private void OnTriggerEnter(Collider collider)
	{
		GorillaTriggerColliderHandIndicator componentInParent = collider.GetComponentInParent<GorillaTriggerColliderHandIndicator>();
		if (!componentInParent)
		{
			return;
		}
		if (this.requireReleaseBeforeRepress && this.IsHeldDown())
		{
			return;
		}
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		if (Time.frameCount == this.lastHandPressFrame || realtimeSinceStartupAsDouble - this.lastHandPressTime < (double)this.pressCooldown)
		{
			return;
		}
		if (this.requireReleaseBeforeRepress && realtimeSinceStartupAsDouble - this.lastReleaseTime < (double)this.releaseDebounce)
		{
			this.pressingCollider = collider;
			return;
		}
		this.lastHandPressTime = realtimeSinceStartupAsDouble;
		this.lastHandPressFrame = Time.frameCount;
		this.pressingCollider = collider;
		this.PressButton(componentInParent.isLeftHand);
	}

	private void OnTriggerExit(Collider collider)
	{
		if (collider == this.pressingCollider)
		{
			this.pressingCollider = null;
			this.lastReleaseTime = Time.realtimeSinceStartupAsDouble;
		}
	}

	private bool IsHeldDown()
	{
		return this.pressingCollider != null && this.pressingCollider.enabled && this.pressingCollider.gameObject.activeInHierarchy;
	}

	public void Click(bool leftHand = false)
	{
		this.PressButton(leftHand);
	}

	private void PressButton(bool isLeftHand)
	{
		this.OnButtonPressedEvent();
		UnityEvent<TBinding> onKeyButtonPressed = this.OnKeyButtonPressed;
		if (onKeyButtonPressed != null)
		{
			onKeyButtonPressed.Invoke(this.Binding);
		}
		this.PressButtonColorUpdate();
		this.PressButtonTravel();
		GorillaTagger instance = GorillaTagger.Instance;
		instance.StartVibration(isLeftHand, instance.tapHapticStrength / 2f, instance.tapHapticDuration);
		instance.offlineVRRig.PlayHandTapLocal(66, isLeftHand, 0.1f);
		if (NetworkSystem.Instance.InRoom && instance.myVRRig != null)
		{
			instance.myVRRig.SendRPC("RPC_PlayHandTap", RpcTarget.Others, new object[] { 66, isLeftHand, 0.1f });
		}
	}

	protected abstract void OnButtonPressedEvent();

	protected virtual void OnEnableEvents()
	{
	}

	protected virtual void OnDisableEvents()
	{
	}

	public virtual void PressButtonColorUpdate()
	{
		if (!base.gameObject.activeInHierarchy || this.ButtonRenderer == null || this.ButtonColorSettings == null)
		{
			return;
		}
		if (this.pressColorRoutine != null)
		{
			base.StopCoroutine(this.pressColorRoutine);
		}
		this.SetButtonColor(true);
		this.pressColorRoutine = base.StartCoroutine(this.PressColorRoutine());
	}

	private IEnumerator PressColorRoutine()
	{
		yield return new WaitForSeconds(this.PressedTime);
		this.SetButtonColor(false);
		this.pressColorRoutine = null;
		yield break;
	}

	protected void SetUnpressedColorOverride(Color? color)
	{
		if (this.unpressedColorOverride == color)
		{
			return;
		}
		this.unpressedColorOverride = color;
		if (this.pressColorRoutine == null)
		{
			this.SetButtonColor(false);
		}
	}

	public void SetColorHex(string color)
	{
		this.SetUnpressedColorOverride(new Color?(new Color((float)int.Parse(color.Substring(0, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(color.Substring(2, 2), NumberStyles.HexNumber) / 255f, (float)int.Parse(color.Substring(4, 2), NumberStyles.HexNumber) / 255f)));
	}

	public void UnsetColor()
	{
		this.unpressedColorOverride = null;
		if (this.pressColorRoutine == null)
		{
			this.SetButtonColor(false);
		}
	}

	private void SetButtonColor(bool pressed)
	{
		if (this.ButtonRenderer == null)
		{
			return;
		}
		Color color;
		if (pressed)
		{
			if (this.ButtonColorSettings == null)
			{
				return;
			}
			color = this.ButtonColorSettings.PressedColor;
		}
		else if (this.unpressedColorOverride != null)
		{
			color = this.unpressedColorOverride.Value;
		}
		else
		{
			if (!(this.ButtonColorSettings != null))
			{
				this.propBlock.Clear();
				this.ButtonRenderer.SetPropertyBlock(this.propBlock);
				return;
			}
			color = this.ButtonColorSettings.UnpressedColor;
		}
		this.propBlock.SetColor(ShaderProps._BaseColor, color);
		this.propBlock.SetColor(ShaderProps._Color, color);
		this.ButtonRenderer.SetPropertyBlock(this.propBlock);
	}

	private void PressButtonTravel()
	{
		if (this.pressTravel == Vector3.zero || !base.gameObject.activeInHierarchy)
		{
			return;
		}
		if (this.pressTravelRoutine != null)
		{
			base.StopCoroutine(this.pressTravelRoutine);
		}
		this.pressTravelRoutine = base.StartCoroutine(this.PressTravelRoutine());
	}

	private IEnumerator PressTravelRoutine()
	{
		Vector3 pressedLocalPosition = this.restLocalPosition + this.pressTravel;
		yield return this.MoveKey(base.transform.localPosition, pressedLocalPosition);
		float releaseTime = Time.time + this.PressedTime;
		while (Time.time < releaseTime || this.IsHeldDown())
		{
			yield return null;
		}
		yield return this.MoveKey(pressedLocalPosition, this.restLocalPosition);
		this.pressTravelRoutine = null;
		yield break;
	}

	private IEnumerator MoveKey(Vector3 from, Vector3 to)
	{
		float duration = Mathf.Max(0.001f, this.pressTravelTime);
		for (float t = 0f; t < duration; t += Time.deltaTime)
		{
			base.transform.localPosition = Vector3.Lerp(from, to, t / duration);
			yield return null;
		}
		base.transform.localPosition = to;
		yield break;
	}

	private const int TapSoundIndex = 66;

	private const float TapSoundVolume = 0.1f;

	public string characterString;

	public TBinding Binding;

	public bool functionKey;

	public Renderer ButtonRenderer;

	public ButtonColorSettings ButtonColorSettings;

	public TextMeshPro ButtonText;

	[Tooltip("These GameObjects will be Activated/Deactivated when this button is Activated/Deactivated")]
	public GameObject[] linkedObjects;

	[Tooltip("Intended for use with GorillaKeyWrapper")]
	public UnityEvent<TBinding> OnKeyButtonPressed = new UnityEvent<TBinding>();

	[Header("Key Press")]
	[Tooltip("Ignore new presses until the hand that pressed the key leaves it, so resting a hand on a key or brushing past doesn't type twice")]
	public bool requireReleaseBeforeRepress;

	[Tooltip("Seconds after a hand press before the key can be pressed again (real time, so hitches can't skip it)")]
	public float pressCooldown;

	[Tooltip("Seconds a hand has to stay out of the key before the next press counts, so a hand on the edge of the key flickering out and back in doesn't type twice")]
	public float releaseDebounce = 0.05f;

	[Tooltip("Local offset the key moves by while pressed, e.g. (0, -0.01, 0). Zero leaves the key where it is")]
	public Vector3 pressTravel = Vector3.zero;

	[Tooltip("Seconds the key takes to move down or back up")]
	public float pressTravelTime = 0.05f;

	public bool testClick;

	public bool repeatTestClick;

	public float repeatCooldown = 2f;

	protected MaterialPropertyBlock propBlock;

	private Coroutine pressColorRoutine;

	private Color? unpressedColorOverride;

	private Collider pressingCollider;

	private double lastHandPressTime = double.MinValue;

	private double lastReleaseTime = double.MinValue;

	private int lastHandPressFrame = -1;

	private Vector3 restLocalPosition;

	private Coroutine pressTravelRoutine;

	private float lastTestClick;
}
