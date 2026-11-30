using System;
using System.Collections;
using GorillaNetworking;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class GorillaComputerTerminal : MonoBehaviour, IBuildValidation
{
	public bool BuildValidationCheck()
	{
		if (this.myScreenText == null || this.myFunctionText == null || this.monitorMesh == null)
		{
			Debug.LogErrorFormat(base.gameObject, "gorilla computer terminal {0} is missing screen text, function text, or monitor mesh. this will break lots of computer stuff", new object[] { base.gameObject.name });
			return false;
		}
		return true;
	}

	private void OnEnable()
	{
		if (GorillaComputer.instance == null)
		{
			base.StartCoroutine(this.OnEnable_Local());
			return;
		}
		this.Init();
	}

	private IEnumerator OnEnable_Local()
	{
		yield return new WaitUntil(() => GorillaComputer.instance != null);
		yield return null;
		this.Init();
		yield break;
	}

	private void Init()
	{
		GameEvents.ScreenTextChangedEvent.AddListener(new UnityAction<string>(this.OnScreenTextChanged));
		GameEvents.FunctionSelectTextChangedEvent.AddListener(new UnityAction<string>(this.OnFunctionTextChanged));
		GameEvents.ScreenTextMaterialsEvent.AddListener(new UnityAction<Material[]>(this.OnMaterialsChanged));
		GameEvents.LanguageEvent.AddListener(new UnityAction(this.OnLanguageChanged));
		this.OnFunctionTextChanged(GorillaComputer.instance.functionSelectText.currentText);
		if (GorillaComputer.instance.screenText.currentMaterials != null)
		{
			this.monitorMesh.sharedMaterials = GorillaComputer.instance.screenText.currentMaterials;
		}
		this.OnLanguageChanged();
		this.OnScreenTextChanged(GorillaComputer.instance.screenText.currentText ?? string.Empty);
	}

	private void LateUpdate()
	{
		if (this.usingMonospaceFont && GorillaComputer.instance != null && this.myScreenText.font != GorillaComputer.instance.monospaceScreenFont)
		{
			this.savedFont = this.myScreenText.font;
			this.savedCharacterSpacing = this.myScreenText.characterSpacing;
			this.myScreenText.font = GorillaComputer.instance.monospaceScreenFont;
			this.myScreenText.characterSpacing = 0f;
		}
	}

	private void OnDisable()
	{
		GameEvents.ScreenTextChangedEvent.RemoveListener(new UnityAction<string>(this.OnScreenTextChanged));
		GameEvents.FunctionSelectTextChangedEvent.RemoveListener(new UnityAction<string>(this.OnFunctionTextChanged));
		GameEvents.ScreenTextMaterialsEvent.RemoveListener(new UnityAction<Material[]>(this.OnMaterialsChanged));
		GameEvents.LanguageEvent.RemoveListener(new UnityAction(this.OnLanguageChanged));
	}

	private void OnScreenTextChanged(string text)
	{
		this.SetFullScreen(GorillaComputer.instance != null && GorillaComputer.instance.IsScreenTextFullScreen);
		this.SetMonospaceFont(this.isFullScreen && GorillaComputerTerminal.CanShowInMonospaceFont(text));
		this.myScreenText.text = text;
	}

	private static bool CanShowInMonospaceFont(string text)
	{
		TMP_FontAsset monospaceScreenFont = GorillaComputer.instance.monospaceScreenFont;
		if (monospaceScreenFont == null)
		{
			return false;
		}
		foreach (char c in text)
		{
			if (!char.IsControl(c) && !monospaceScreenFont.HasCharacter(c, false, false))
			{
				return false;
			}
		}
		return true;
	}

	private void SetMonospaceFont(bool useMonospaceFont)
	{
		if (useMonospaceFont == this.usingMonospaceFont)
		{
			return;
		}
		this.usingMonospaceFont = useMonospaceFont;
		if (useMonospaceFont)
		{
			this.savedFont = this.myScreenText.font;
			this.savedCharacterSpacing = this.myScreenText.characterSpacing;
			this.myScreenText.font = GorillaComputer.instance.monospaceScreenFont;
			this.myScreenText.characterSpacing = 0f;
			return;
		}
		this.myScreenText.font = this.savedFont;
		this.myScreenText.characterSpacing = this.savedCharacterSpacing;
	}

	private void SetFullScreen(bool fullScreen)
	{
		if (fullScreen == this.isFullScreen)
		{
			return;
		}
		this.isFullScreen = fullScreen;
		this.myFunctionText.text = (fullScreen ? string.Empty : this.functionText);
		RectTransform rectTransform = this.myScreenText.rectTransform;
		if (!fullScreen)
		{
			rectTransform.anchoredPosition = this.savedScreenTextPosition;
			rectTransform.sizeDelta = this.savedScreenTextSize;
			return;
		}
		if (!this.hasSavedScreenLayout)
		{
			this.savedScreenTextPosition = rectTransform.anchoredPosition;
			this.savedScreenTextSize = rectTransform.sizeDelta;
			this.hasSavedScreenLayout = true;
		}
		Rect rect = rectTransform.rect;
		this.myFunctionText.rectTransform.GetWorldCorners(GorillaComputerTerminal.s_functionTextCorners);
		Vector2 vector = rect.min;
		Vector2 vector2 = rect.max;
		for (int i = 0; i < GorillaComputerTerminal.s_functionTextCorners.Length; i++)
		{
			Vector2 vector3 = rectTransform.InverseTransformPoint(GorillaComputerTerminal.s_functionTextCorners[i]);
			vector = Vector2.Min(vector, vector3);
			vector2 = Vector2.Max(vector2, vector3);
		}
		rectTransform.sizeDelta = this.savedScreenTextSize + (vector2 - vector - rect.size);
		Vector2 vector4 = (vector + vector2) * 0.5f - rectTransform.rect.center;
		rectTransform.position += rectTransform.TransformVector(vector4);
	}

	private void OnFunctionTextChanged(string text)
	{
		this.functionText = text;
		if (!this.isFullScreen)
		{
			this.myFunctionText.text = text;
		}
	}

	private void OnMaterialsChanged(Material[] materials)
	{
		this.monitorMesh.sharedMaterials = materials;
	}

	private void OnLanguageChanged()
	{
		LocalisationFontPair localisationFontPair;
		if (LocalisationManager.GetFontAssetForCurrentLocale(out localisationFontPair))
		{
			this.myFunctionText.font = localisationFontPair.fontAsset;
			if (this.usingMonospaceFont)
			{
				this.savedFont = localisationFontPair.fontAsset;
				this.savedCharacterSpacing = localisationFontPair.charSpacing;
				return;
			}
			this.myScreenText.font = localisationFontPair.fontAsset;
			this.myScreenText.characterSpacing = localisationFontPair.charSpacing;
		}
	}

	public TextMeshPro myScreenText;

	public TextMeshPro myFunctionText;

	public MeshRenderer monitorMesh;

	private bool isFullScreen;

	private bool hasSavedScreenLayout;

	private Vector2 savedScreenTextPosition;

	private Vector2 savedScreenTextSize;

	private static readonly Vector3[] s_functionTextCorners = new Vector3[4];

	private string functionText = string.Empty;

	private bool usingMonospaceFont;

	private TMP_FontAsset savedFont;

	private float savedCharacterSpacing;
}
