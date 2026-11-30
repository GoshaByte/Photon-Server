using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class ActivateGO : MonoBehaviour
{
	private void OnEnable()
	{
		this.active = PlayerPrefFlags.Check(this.flag) != this.invertFlag;
		if (this.mode == ActivateGO.ActivateGOMode.EnableRenderers)
		{
			base.StartCoroutine(this.SetGOsActiveStartup(0));
		}
		else
		{
			this.SetGOsActive(0);
		}
		PlayerPrefFlags.OnFlagChange = (Action<PlayerPrefFlags.Flag, bool>)Delegate.Combine(PlayerPrefFlags.OnFlagChange, new Action<PlayerPrefFlags.Flag, bool>(this.OnFlagChange));
	}

	private IEnumerator SetGOsActiveStartup(int fls)
	{
		float time = Time.time;
		List<Renderer> renderers = new List<Renderer>();
		for (;;)
		{
			renderers.AddRange(this.targetGO.GetComponentsInChildren<MeshRenderer>(true));
			renderers.AddRange(this.targetGO.GetComponentsInChildren<SkinnedMeshRenderer>(true));
			if (renderers.Count > 0)
			{
				goto IL_00A2;
			}
			if (Time.time - time > this.startupTimeout)
			{
				break;
			}
			yield return null;
		}
		yield break;
		IL_00A2:
		this.SetGOsActive(fls);
		yield break;
	}

	private void OnDisable()
	{
		PlayerPrefFlags.OnFlagChange = (Action<PlayerPrefFlags.Flag, bool>)Delegate.Remove(PlayerPrefFlags.OnFlagChange, new Action<PlayerPrefFlags.Flag, bool>(this.OnFlagChange));
	}

	private void OnDestroy()
	{
		PlayerPrefFlags.OnFlagChange = (Action<PlayerPrefFlags.Flag, bool>)Delegate.Remove(PlayerPrefFlags.OnFlagChange, new Action<PlayerPrefFlags.Flag, bool>(this.OnFlagChange));
	}

	public void OnFlagChange(PlayerPrefFlags.Flag f, bool value)
	{
		if (f != this.flag)
		{
			return;
		}
		if (this.invertFlag)
		{
			this.active = !value;
		}
		else
		{
			this.active = value;
		}
		this.SetGOsActive(this.flashes);
	}

	private async void SetGOsActive(int fls)
	{
		if (!this.flashing)
		{
			if (this.mode == ActivateGO.ActivateGOMode.EnableRenderers)
			{
				List<Renderer> renderers = new List<Renderer>();
				renderers.AddRange(this.targetGO.GetComponentsInChildren<MeshRenderer>(true));
				renderers.AddRange(this.targetGO.GetComponentsInChildren<SkinnedMeshRenderer>(true));
				FirstPersonToggleOverride[] componentsInChildren = this.targetGO.GetComponentsInChildren<FirstPersonToggleOverride>(true);
				for (int j = 0; j < componentsInChildren.Length; j++)
				{
					if (componentsInChildren[j].Toggle && !renderers.Contains(componentsInChildren[j].Renderer))
					{
						renderers.Add(componentsInChildren[j].Renderer);
					}
					else if (!componentsInChildren[j].Toggle && renderers.Contains(componentsInChildren[j].Renderer))
					{
						renderers.Remove(componentsInChildren[j].Renderer);
					}
				}
				for (int i = 0; i < fls; i++)
				{
					this.flashing = true;
					this.toggle(renderers, this.active);
					await Task.Delay(150);
					this.toggle(renderers, !this.active);
					await Task.Delay(100);
				}
				this.toggle(renderers, this.active);
				this.flashing = false;
				renderers = null;
			}
			else
			{
				for (int i = 0; i < fls; i++)
				{
					this.flashing = true;
					this.targetGO.SetActive(this.active);
					await Task.Delay(150);
					this.targetGO.SetActive(!this.active);
					await Task.Delay(100);
				}
				this.targetGO.SetActive(this.active);
				this.flashing = false;
			}
		}
	}

	private void toggle(List<Renderer> renderers, bool state)
	{
		for (int i = 0; i < renderers.Count; i++)
		{
			if ((this.layerMask.value & (1 << renderers[i].gameObject.layer)) != 0)
			{
				renderers[i].forceRenderingOff = !state;
			}
		}
	}

	[SerializeField]
	private GameObject targetGO;

	[SerializeField]
	private PlayerPrefFlags.Flag flag;

	[SerializeField]
	private bool invertFlag;

	[SerializeField]
	private int flashes;

	[SerializeField]
	private LayerMask layerMask;

	[SerializeField]
	private ActivateGO.ActivateGOMode mode;

	[SerializeField]
	private float startupTimeout = 30f;

	private bool active;

	private bool flashing;

	public enum ActivateGOMode
	{
		EnableRenderers,
		ActivateGameObjects
	}
}
