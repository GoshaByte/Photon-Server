using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace MaterialCycler
{
	public class MaterialCycler : MonoBehaviour
	{
		public int index { get; private set; }

		public GrabbingColorPicker ColorPicker
		{
			get
			{
				return this._colorPicker;
			}
		}

		public int NumMaterials
		{
			get
			{
				return this.materials.Length;
			}
		}

		public int KeyHash
		{
			get
			{
				int num = this._keyHash.GetValueOrDefault();
				if (this._keyHash == null)
				{
					num = this._cyclerKey.GetStaticHash();
					this._keyHash = new int?(num);
					return num;
				}
				return num;
			}
		}

		private void Awake()
		{
			this.SetMaterials();
			if (string.IsNullOrEmpty(this._cyclerKey))
			{
				throw new Exception("Must have a defined Cycler Key on all MaterialCyclers.");
			}
		}

		private void OnEnable()
		{
			if (string.IsNullOrEmpty(this._cyclerKey))
			{
				throw new Exception("Must have a defined Cycler Key on all MaterialCyclers.");
			}
			MaterialCyclerManager.Instance.RegisterCycler(this.KeyHash, this);
		}

		private void OnDisable()
		{
			MaterialCyclerManager.Instance.UnregisterCycler(this);
		}

		internal void MaterialCyclerNetworked_OnSynchronize(int idx, Color rgb)
		{
			if (idx < 0 || idx >= this.materials.Length)
			{
				return;
			}
			this.index = idx;
			for (int i = 0; i < this.renderers.Length; i++)
			{
				this.renderers[i].material = this.materials[this.index].Materials[i];
				this.renderers[i].material.SetColor(this.setColorTarget, rgb);
			}
			this.reset.Invoke(new Vector3(this.renderers[0].material.color.r, this.renderers[0].material.color.g, this.renderers[0].material.color.b));
		}

		public void SynchronizeLocal(float r, float g, float b)
		{
			for (int i = 0; i < this.renderers.Length; i++)
			{
				this.renderers[i].material = this.materials[this.index].Materials[i];
				this.renderers[i].material.SetColor(this.setColorTarget, new Color(r, g, b));
			}
			this.reset.Invoke(new Vector3(this.renderers[0].material.color.r, this.renderers[0].material.color.g, this.renderers[0].material.color.b));
		}

		private void SetMaterials()
		{
			for (int i = 0; i < this.renderers.Length; i++)
			{
				if (this.materials[this.index].Materials.Length > i)
				{
					this.renderers[i].material = this.materials[this.index].Materials[i];
				}
				else
				{
					this.renderers[i].material = null;
				}
			}
			this.reset.Invoke(new Vector3(this.renderers[0].material.color.r, this.renderers[0].material.color.g, this.renderers[0].material.color.b));
		}

		public void NextMaterial()
		{
			this.CycleMaterial((this.index + 1) % this.materials.Length);
		}

		internal void CycleMaterial(int newIndex)
		{
			this.index = newIndex;
			this.SetMaterials();
			this.SetDirty();
		}

		private void SetDirty()
		{
			this.synchTime = Time.time + MaterialCyclerManager.Instance.SyncTimeOut;
			if (this.crDirty == null)
			{
				this.crDirty = base.StartCoroutine(this.timeOutDirty());
			}
		}

		private IEnumerator timeOutDirty()
		{
			while (this.synchTime > Time.time)
			{
				yield return null;
			}
			this.synchronize();
			this.crDirty = null;
			yield break;
		}

		private void synchronize()
		{
			MaterialCyclerManager.Instance.Synchronize(this.KeyHash, this.index, this.renderers[0].material.color);
		}

		public void SetColor(Vector3 rgb)
		{
			for (int i = 0; i < this.renderers.Length; i++)
			{
				this.renderers[i].material.SetColor(this.setColorTarget, new Color(rgb.x, rgb.y, rgb.z));
			}
			this.SetDirty();
		}

		[SerializeField]
		private string _cyclerKey;

		[SerializeField]
		private MaterialCycler.MaterialPack[] materials;

		[SerializeField]
		private Renderer[] renderers;

		[SerializeField]
		private string setColorTarget = "_BaseColor";

		[SerializeField]
		private UnityEvent<Vector3> reset;

		[SerializeField]
		private GrabbingColorPicker _colorPicker;

		private Coroutine crDirty;

		private float synchTime;

		private int? _keyHash;

		[Serializable]
		private class MaterialPack
		{
			public Material[] Materials
			{
				get
				{
					return this.materials;
				}
			}

			[SerializeField]
			private Material[] materials;
		}
	}
}
