using System;
using GorillaNetworking;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

[AddComponentMenu("GorillaTag/Cosmetics/Grabbing Color Picker")]
public class GrabbingColorPicker : MonoBehaviour, IGorillaSliceableSimple
{
	public event Action ColorChanged;

	public int Segment1 { get; private set; }

	public int Segment2 { get; private set; }

	public int Segment3 { get; private set; }

	private void Start()
	{
		if (!this.setPlayerColor)
		{
			return;
		}
		float @float = PlayerPrefs.GetFloat("redValue", 0f);
		float float2 = PlayerPrefs.GetFloat("greenValue", 0f);
		float float3 = PlayerPrefs.GetFloat("blueValue", 0f);
		this.LoadColor(@float, float2, float3);
	}

	public void LoadColor(float r, float g, float b)
	{
		this.Segment1 = Mathf.RoundToInt(Mathf.Lerp(0f, 9f, r));
		this.Segment2 = Mathf.RoundToInt(Mathf.Lerp(0f, 9f, g));
		this.Segment3 = Mathf.RoundToInt(Mathf.Lerp(0f, 9f, b));
		this.R_PushSlider.SetProgress(r);
		this.G_PushSlider.SetProgress(g);
		this.B_PushSlider.SetProgress(b);
		this.UpdateDisplay();
	}

	public void OnEnable()
	{
		GorillaSlicerSimpleManager.RegisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
		if (!this.setPlayerColor)
		{
			return;
		}
		CosmeticsController.OnPlayerColorSet = (Action<float, float, float>)Delegate.Combine(CosmeticsController.OnPlayerColorSet, new Action<float, float, float>(this.LoadColor));
		if (GorillaTagger.Instance && GorillaTagger.Instance.offlineVRRig)
		{
			GorillaTagger.Instance.offlineVRRig.OnColorChanged += this.HandleLocalColorChanged;
		}
	}

	public void OnDisable()
	{
		GorillaSlicerSimpleManager.UnregisterSliceable(this, GorillaSlicerSimpleManager.UpdateStep.Update);
		if (!this.setPlayerColor)
		{
			return;
		}
		CosmeticsController.OnPlayerColorSet = (Action<float, float, float>)Delegate.Remove(CosmeticsController.OnPlayerColorSet, new Action<float, float, float>(this.LoadColor));
		if (GorillaTagger.Instance && GorillaTagger.Instance.offlineVRRig)
		{
			GorillaTagger.Instance.offlineVRRig.OnColorChanged -= this.HandleLocalColorChanged;
		}
	}

	public void SliceUpdate()
	{
		this.hasUpdated = false;
		float progress = this.R_PushSlider.GetProgress();
		float progress2 = this.G_PushSlider.GetProgress();
		float progress3 = this.B_PushSlider.GetProgress();
		if (Mathf.Approximately(progress, this._cachedR) && Mathf.Approximately(progress2, this._cachedG) && Mathf.Approximately(progress3, this._cachedB))
		{
			return;
		}
		this.hasUpdated = true;
		this._cachedR = progress;
		this._cachedG = progress2;
		this._cachedB = progress3;
		int segment = this.Segment1;
		int segment2 = this.Segment2;
		int segment3 = this.Segment3;
		this.Segment1 = Mathf.RoundToInt(Mathf.Lerp(0f, 9f, this._cachedR));
		this.Segment2 = Mathf.RoundToInt(Mathf.Lerp(0f, 9f, this._cachedG));
		this.Segment3 = Mathf.RoundToInt(Mathf.Lerp(0f, 9f, this._cachedB));
		if (segment != this.Segment1 || segment2 != this.Segment2 || segment3 != this.Segment3)
		{
			this.hasUpdated = true;
			if (this.setPlayerColor)
			{
				this.SetPlayerColor();
			}
			this.UpdateDisplay();
			this.UpdateColor.Invoke(new Vector3((float)this.Segment1 / 9f, (float)this.Segment2 / 9f, (float)this.Segment3 / 9f));
			if (segment != this.Segment1)
			{
				this.R_SliderAudio.GTPlay();
			}
			if (segment2 != this.Segment2)
			{
				this.G_SliderAudio.GTPlay();
			}
			if (segment3 != this.Segment3)
			{
				this.B_SliderAudio.GTPlay();
			}
			Action colorChanged = this.ColorChanged;
			if (colorChanged == null)
			{
				return;
			}
			colorChanged();
		}
	}

	private void SetPlayerColor()
	{
		PlayerPrefs.SetFloat("redValue", (float)this.Segment1 / 9f);
		PlayerPrefs.SetFloat("greenValue", (float)this.Segment2 / 9f);
		PlayerPrefs.SetFloat("blueValue", (float)this.Segment3 / 9f);
		GorillaTagger.Instance.UpdateColor((float)this.Segment1 / 9f, (float)this.Segment2 / 9f, (float)this.Segment3 / 9f);
		GorillaComputer.instance.UpdateColor((float)this.Segment1 / 9f, (float)this.Segment2 / 9f, (float)this.Segment3 / 9f);
		PlayerPrefs.Save();
		if (NetworkSystem.Instance.InRoom)
		{
			GorillaTagger.Instance.myVRRig.SendRPC("RPC_InitializeNoobMaterial", RpcTarget.All, new object[]
			{
				(float)this.Segment1 / 9f,
				(float)this.Segment2 / 9f,
				(float)this.Segment3 / 9f
			});
		}
	}

	private void SetSliderColors(float r, float g, float b)
	{
		if (!this.hasUpdated)
		{
			this.Segment1 = Mathf.RoundToInt(Mathf.Lerp(0f, 9f, r));
			this.Segment2 = Mathf.RoundToInt(Mathf.Lerp(0f, 9f, g));
			this.Segment3 = Mathf.RoundToInt(Mathf.Lerp(0f, 9f, b));
			this.R_PushSlider.SetProgress(r);
			this.G_PushSlider.SetProgress(g);
			this.B_PushSlider.SetProgress(b);
			this.UpdateDisplay();
		}
	}

	private void HandleLocalColorChanged(Color newColor)
	{
		this.SetSliderColors(newColor.r, newColor.g, newColor.b);
	}

	private void UpdateDisplay()
	{
		this.textR.text = this.Segment1.ToString();
		this.textG.text = this.Segment2.ToString();
		this.textB.text = this.Segment3.ToString();
		Color color = new Color((float)this.Segment1 / 9f, (float)this.Segment2 / 9f, (float)this.Segment3 / 9f);
		Renderer[] componentsInChildren = this.ColorSwatch.GetComponentsInChildren<Renderer>();
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Material[] materials = componentsInChildren[i].materials;
			for (int j = 0; j < materials.Length; j++)
			{
				materials[j].color = color;
			}
		}
	}

	public void ResetSliders(Vector3 v)
	{
		this.SetSliderColors(v.x, v.y, v.z);
	}

	[SerializeField]
	private bool setPlayerColor = true;

	[SerializeField]
	private PushableSlider R_PushSlider;

	[SerializeField]
	private PushableSlider G_PushSlider;

	[SerializeField]
	private PushableSlider B_PushSlider;

	[SerializeField]
	private AudioSource R_SliderAudio;

	[SerializeField]
	private AudioSource G_SliderAudio;

	[SerializeField]
	private AudioSource B_SliderAudio;

	[SerializeField]
	private TextMeshPro textR;

	[SerializeField]
	private TextMeshPro textG;

	[SerializeField]
	private TextMeshPro textB;

	[SerializeField]
	private GameObject ColorSwatch;

	[SerializeField]
	private UnityEvent<Vector3> UpdateColor;

	private float _cachedR = float.MinValue;

	private float _cachedG = float.MinValue;

	private float _cachedB = float.MinValue;

	private bool hasUpdated;
}
