using System;
using System.Text;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaNetworking
{
	[Serializable]
	public class GorillaText
	{
		public bool IsFailed
		{
			get
			{
				return this.failedState;
			}
		}

		public void Initialize(Material[] originalMaterials, Material failureMaterial, UnityEvent<string> callback = null, UnityEvent<Material[]> materialCallback = null)
		{
			this.failureMaterial = failureMaterial;
			this.originalMaterials = originalMaterials;
			this.failureMaterials = null;
			this.currentMaterials = originalMaterials;
			this.updateTextCallback = callback;
			this.updateMaterialCallback = materialCallback;
			GorillaTextManager.RegisterText(this);
		}

		public void InvokeIfUpdated()
		{
			if (!this.modified || this.failedState)
			{
				return;
			}
			this.modified = false;
			if (this.currentText != null && this.stringBuilder.Equals(this.currentText.AsSpan()))
			{
				return;
			}
			this.currentText = this.stringBuilder.ToString();
			UnityEvent<string> unityEvent = this.updateTextCallback;
			if (unityEvent == null)
			{
				return;
			}
			unityEvent.Invoke(this.currentText);
		}

		public void EnableFailedState(string failText)
		{
			if (!this.failedState)
			{
				this.originalText = this.currentText;
				this.failedState = true;
			}
			UnityEvent<string> unityEvent = this.updateTextCallback;
			if (unityEvent != null)
			{
				unityEvent.Invoke(failText);
			}
			this.currentText = failText;
			if (this.failureMaterials == null)
			{
				this.failureMaterials = (Material[])this.originalMaterials.Clone();
				this.failureMaterials[0] = this.failureMaterial;
			}
			this.currentMaterials = this.failureMaterials;
			UnityEvent<Material[]> unityEvent2 = this.updateMaterialCallback;
			if (unityEvent2 == null)
			{
				return;
			}
			unityEvent2.Invoke(this.currentMaterials);
		}

		public void DisableFailedState()
		{
			this.failedState = false;
			UnityEvent<string> unityEvent = this.updateTextCallback;
			if (unityEvent != null)
			{
				unityEvent.Invoke(this.originalText);
			}
			this.currentText = this.originalText;
			this.currentMaterials = this.originalMaterials;
			UnityEvent<Material[]> unityEvent2 = this.updateMaterialCallback;
			if (unityEvent2 == null)
			{
				return;
			}
			unityEvent2.Invoke(this.currentMaterials);
		}

		public void Append(string str)
		{
			this.modified = true;
			this.stringBuilder.Append(str);
		}

		public void Set(string str)
		{
			this.modified = true;
			this.stringBuilder.Clear();
			this.stringBuilder.Append(str);
		}

		public string currentText;

		private string originalText = string.Empty;

		private StringBuilder stringBuilder = new StringBuilder();

		private bool modified;

		private bool failedState;

		private Material[] originalMaterials;

		private Material failureMaterial;

		private Material[] failureMaterials;

		internal Material[] currentMaterials;

		private UnityEvent<string> updateTextCallback;

		private UnityEvent<Material[]> updateMaterialCallback;
	}
}
