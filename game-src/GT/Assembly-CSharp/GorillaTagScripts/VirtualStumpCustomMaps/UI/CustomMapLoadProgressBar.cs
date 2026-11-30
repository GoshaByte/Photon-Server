using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.VirtualStumpCustomMaps.UI
{
	public class CustomMapLoadProgressBar : MonoBehaviour
	{
		public CustomMapLoadProgressBar.BarState State { get; private set; }

		public MapLoadStatus Phase { get; private set; }

		public int PercentComplete { get; private set; }

		public bool HasMeasurablePercent { get; private set; }

		public float NormalizedProgress
		{
			get
			{
				return this.targetFill;
			}
		}

		public float DisplayedProgress
		{
			get
			{
				return this.displayedFill;
			}
		}

		public string DetailMessage
		{
			get
			{
				return this.detailTextWithoutEllipsis;
			}
		}

		private void OnEnable()
		{
			CustomMapManager.OnMapLoadStatusChanged.AddListener(new UnityAction<MapLoadStatus, int, string>(this.OnMapLoadStatusChanged));
			CustomMapManager.OnMapLoadComplete.AddListener(new UnityAction<bool>(this.OnMapLoadComplete));
			CustomMapManager.OnMapUnloadComplete.AddListener(new UnityAction(this.OnMapUnloadComplete));
			this.SyncToCurrentState();
		}

		private void OnDisable()
		{
			CustomMapManager.OnMapLoadStatusChanged.RemoveListener(new UnityAction<MapLoadStatus, int, string>(this.OnMapLoadStatusChanged));
			CustomMapManager.OnMapLoadComplete.RemoveListener(new UnityAction<bool>(this.OnMapLoadComplete));
			CustomMapManager.OnMapUnloadComplete.RemoveListener(new UnityAction(this.OnMapUnloadComplete));
		}

		private void Update()
		{
			if (!Mathf.Approximately(this.displayedFill, this.targetFill))
			{
				this.displayedFill = ((this.fillLerpSpeed > 0f) ? Mathf.MoveTowards(this.displayedFill, this.targetFill, this.fillLerpSpeed * Time.deltaTime) : this.targetFill);
				this.ApplyFill(this.displayedFill);
			}
			if (this.showEllipsis)
			{
				this.UpdateEllipsis();
			}
			if (this.finished && this.hideDelayAfterFinished > 0f && Time.time - this.finishedAtTime >= this.hideDelayAfterFinished)
			{
				this.ShowIdle();
			}
		}

		public void SyncToCurrentState()
		{
			MapLoadStatus currentLoadStatus = CustomMapManager.CurrentLoadStatus;
			if (currentLoadStatus != MapLoadStatus.None)
			{
				this.ApplyStatus(currentLoadStatus, CustomMapManager.CurrentLoadProgress, CustomMapManager.CurrentLoadMessage);
				this.displayedFill = this.targetFill;
				this.ApplyFill(this.displayedFill);
				return;
			}
			if (CustomMapManager.IsUnloading())
			{
				this.ApplyStatus(MapLoadStatus.Unloading, 0, "");
				return;
			}
			if (CustomMapLoader.IsMapLoaded())
			{
				this.ShowFinished(this.readyString, this.readyDetailString, this.readyColor, 1f, true);
				return;
			}
			this.ShowIdle();
		}

		private void OnMapLoadStatusChanged(MapLoadStatus status, int progress, string message)
		{
			this.ApplyStatus(status, progress, message);
		}

		private void OnMapLoadComplete(bool success)
		{
			if (success)
			{
				this.ShowFinished(this.readyString, this.readyDetailString, this.readyColor, 1f, true);
				return;
			}
			this.ShowFinished(this.failedString, CustomMapManager.CurrentLoadMessage, this.failedColor, this.displayedFill, false);
		}

		private void OnMapUnloadComplete()
		{
			this.ShowIdle();
		}

		private void ApplyStatus(MapLoadStatus status, int progress, string message)
		{
			this.Phase = status;
			switch (status)
			{
			case MapLoadStatus.None:
				this.ShowIdle();
				return;
			case MapLoadStatus.Downloading:
				this.SetWorking(this.downloadingString, message, progress, progress > 0);
				return;
			case MapLoadStatus.Loading:
				this.SetWorking((progress > 0) ? this.loadingString : this.preparingString, message, progress, progress > 0);
				return;
			case MapLoadStatus.Unloading:
				this.SetWorking(this.unloadingString, message, 100, false);
				return;
			case MapLoadStatus.Error:
				this.ShowFinished(this.failedString, message, this.failedColor, this.displayedFill, false);
				return;
			case MapLoadStatus.Installing:
				this.SetWorking(this.installingString, message, progress, progress > 0);
				return;
			default:
				return;
			}
		}

		private void SetWorking(string status, string detail, int percent, bool hasMeasurableProgress)
		{
			this.finished = false;
			this.SetContentActive(true);
			this.State = CustomMapLoadProgressBar.BarState.Working;
			this.HasMeasurablePercent = hasMeasurableProgress;
			this.PercentComplete = Mathf.Clamp(percent, 0, 100);
			CustomMapLoadProgressBar.SetText(this.statusLabel, status);
			if (this.tintStatusLabelByStatus && this.statusLabel != null)
			{
				this.statusLabel.color = this.workingColor;
			}
			if (this.percentLabel != null)
			{
				this.percentLabel.gameObject.SetActive(hasMeasurableProgress);
				if (hasMeasurableProgress)
				{
					CustomMapLoadProgressBar.SharedStringBuilder.Clear();
					CustomMapLoadProgressBar.SharedStringBuilder.Append(this.PercentComplete);
					CustomMapLoadProgressBar.SharedStringBuilder.Append('%');
					this.percentLabel.SetText(CustomMapLoadProgressBar.SharedStringBuilder);
				}
			}
			this.SetDetail(detail, !hasMeasurableProgress);
			this.targetFill = (float)this.PercentComplete / 100f;
			this.SetFillColor(this.workingColor);
		}

		private void ShowFinished(string status, string detail, Color color, float fill, bool succeeded)
		{
			this.finished = true;
			this.finishedAtTime = Time.time;
			this.SetContentActive(true);
			this.State = (succeeded ? CustomMapLoadProgressBar.BarState.Ready : CustomMapLoadProgressBar.BarState.Failed);
			this.Phase = (succeeded ? MapLoadStatus.None : MapLoadStatus.Error);
			this.HasMeasurablePercent = false;
			this.PercentComplete = Mathf.RoundToInt(Mathf.Clamp01(fill) * 100f);
			CustomMapLoadProgressBar.SetText(this.statusLabel, status);
			if (this.tintStatusLabelByStatus && this.statusLabel != null)
			{
				this.statusLabel.color = color;
			}
			if (this.percentLabel != null)
			{
				this.percentLabel.gameObject.SetActive(false);
			}
			this.SetDetail(detail, false);
			this.targetFill = Mathf.Clamp01(fill);
			this.SetFillColor(color);
		}

		private void ShowIdle()
		{
			this.finished = false;
			this.showEllipsis = false;
			this.State = CustomMapLoadProgressBar.BarState.Idle;
			this.Phase = MapLoadStatus.None;
			this.PercentComplete = 0;
			this.HasMeasurablePercent = false;
			this.targetFill = 0f;
			this.displayedFill = 0f;
			this.ApplyFill(0f);
			if (this.contentRoot != null)
			{
				this.SetContentActive(false);
				return;
			}
			CustomMapLoadProgressBar.SetText(this.statusLabel, "");
			if (this.percentLabel != null)
			{
				this.percentLabel.gameObject.SetActive(false);
			}
			this.SetDetail("", false);
		}

		private void SetContentActive(bool active)
		{
			if (this.contentRoot != null && this.contentRoot.activeSelf != active)
			{
				this.contentRoot.SetActive(active);
			}
		}

		private void SetDetail(string detail, bool animateEllipsis)
		{
			this.detailTextWithoutEllipsis = detail ?? "";
			this.showEllipsis = animateEllipsis && this.detailLabel != null && this.detailTextWithoutEllipsis.Length > 0;
			this.ellipsisDotCount = -1;
			if (this.detailLabel == null)
			{
				return;
			}
			this.detailLabel.gameObject.SetActive(this.detailTextWithoutEllipsis.Length > 0);
			if (this.showEllipsis)
			{
				this.UpdateEllipsis();
				return;
			}
			this.detailLabel.SetText(this.detailTextWithoutEllipsis);
		}

		private void UpdateEllipsis()
		{
			int num = (int)(Time.time / Mathf.Max(0.01f, this.ellipsisSecondsPerDot)) % 4;
			if (num == this.ellipsisDotCount)
			{
				return;
			}
			this.ellipsisDotCount = num;
			CustomMapLoadProgressBar.SharedStringBuilder.Clear();
			CustomMapLoadProgressBar.SharedStringBuilder.Append(this.detailTextWithoutEllipsis);
			for (int i = 0; i < num; i++)
			{
				CustomMapLoadProgressBar.SharedStringBuilder.Append('.');
			}
			this.detailLabel.SetText(CustomMapLoadProgressBar.SharedStringBuilder);
		}

		private static void SetText(TMP_Text label, string text)
		{
			if (label == null)
			{
				return;
			}
			label.gameObject.SetActive(!string.IsNullOrEmpty(text));
			label.SetText(text);
		}

		private void ApplyFill(float fill)
		{
			if (this.fillTransform == null)
			{
				return;
			}
			Vector3 localScale = this.fillTransform.localScale;
			switch (this.fillAxis)
			{
			case CustomMapLoadProgressBar.FillAxis.X:
				localScale.x = fill;
				break;
			case CustomMapLoadProgressBar.FillAxis.Y:
				localScale.y = fill;
				break;
			case CustomMapLoadProgressBar.FillAxis.Z:
				localScale.z = fill;
				break;
			}
			this.fillTransform.localScale = localScale;
		}

		private void SetFillColor(Color color)
		{
			if (!this.tintFillByStatus || this.fillRenderer == null || string.IsNullOrEmpty(this.fillColorPropertyName))
			{
				return;
			}
			if (this.fillPropertyBlock == null)
			{
				this.fillPropertyBlock = new MaterialPropertyBlock();
			}
			if (this.fillColorPropertyId < 0)
			{
				this.fillColorPropertyId = Shader.PropertyToID(this.fillColorPropertyName);
			}
			this.fillRenderer.GetPropertyBlock(this.fillPropertyBlock);
			this.fillPropertyBlock.SetColor(this.fillColorPropertyId, color);
			this.fillRenderer.SetPropertyBlock(this.fillPropertyBlock);
		}

		[Header("Bar")]
		[Tooltip("Scaled from 0 to 1 along Fill Axis. Its pivot must be at the empty end of the bar.")]
		[SerializeField]
		private Transform fillTransform;

		[SerializeField]
		private CustomMapLoadProgressBar.FillAxis fillAxis;

		[Tooltip("[Optional] Tinted per status when Tint Fill By Status is on")]
		[SerializeField]
		private Renderer fillRenderer;

		[SerializeField]
		private bool tintFillByStatus = true;

		[SerializeField]
		private string fillColorPropertyName = "_Color";

		[SerializeField]
		private Color workingColor;

		[SerializeField]
		private Color readyColor;

		[SerializeField]
		private Color failedColor;

		[Header("Text")]
		[Tooltip("The phase - like DOWNLOADING.")]
		[SerializeField]
		private TMP_Text statusLabel;

		[Tooltip("The percentage - Hidden during phases that have no measurable progress")]
		[SerializeField]
		private TMP_Text percentLabel;

		[Tooltip("The detail message from the loader - like LOADING MAP SCENE.")]
		[SerializeField]
		private TMP_Text detailLabel;

		[SerializeField]
		private bool tintStatusLabelByStatus = true;

		[SerializeField]
		private string preparingString = "PREPARING";

		[SerializeField]
		private string downloadingString = "DOWNLOADING";

		[SerializeField]
		private string installingString = "INSTALLING";

		[SerializeField]
		private string loadingString = "LOADING";

		[SerializeField]
		private string unloadingString = "UNLOADING";

		[SerializeField]
		private string readyString = "READY";

		[SerializeField]
		private string failedString = "FAILED";

		[SerializeField]
		private string readyDetailString = "";

		[Header("Visibility")]
		[Tooltip("Toggled off while there is nothing to report.Leave empty to keep the bar visible at all times")]
		[SerializeField]
		private GameObject contentRoot;

		[Tooltip("How long READY / FAILED stays up before the bar hides itself. 0 keeps it up until the next load.")]
		[SerializeField]
		private float hideDelayAfterFinished = 6f;

		[Tooltip("How quickly the bar catches up to a new value")]
		[SerializeField]
		private float fillLerpSpeed = 5f;

		[Tooltip("Seconds per dot of the animated ellipsis shown while a phase has no measurable progress.")]
		[SerializeField]
		private float ellipsisSecondsPerDot = 0.35f;

		private static readonly StringBuilder SharedStringBuilder = new StringBuilder(32);

		private int fillColorPropertyId = -1;

		private MaterialPropertyBlock fillPropertyBlock;

		private float targetFill;

		private float displayedFill;

		private bool showEllipsis;

		private int ellipsisDotCount = -1;

		private string detailTextWithoutEllipsis = "";

		private bool finished;

		private float finishedAtTime;

		private enum FillAxis
		{
			X,
			Y,
			Z
		}

		public enum BarState
		{
			Idle,
			Working,
			Ready,
			Failed
		}
	}
}
