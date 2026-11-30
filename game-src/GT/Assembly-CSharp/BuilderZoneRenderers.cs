using System;
using System.Collections.Generic;
using UnityEngine;

public class BuilderZoneRenderers : MonoBehaviour
{
	private void Start()
	{
		this.allRenderers.Clear();
		foreach (Renderer renderer in this.renderers)
		{
			if (renderer != null)
			{
				this.allRenderers.Add(renderer);
			}
		}
		foreach (GameObject gameObject in this.rootObjects)
		{
			if (gameObject != null)
			{
				this.allRenderers.AddRange(gameObject.GetComponentsInChildren<Renderer>(true));
			}
		}
		this.canvases.RemoveAll((Canvas c) => c == null);
		ZoneManagement instance = ZoneManagement.instance;
		instance.onZoneChanged = (Action)Delegate.Combine(instance.onZoneChanged, new Action(this.OnZoneChanged));
		this.inBuilderZone = true;
		this.OnZoneChanged();
	}

	private void OnDestroy()
	{
		if (ZoneManagement.instance != null)
		{
			ZoneManagement instance = ZoneManagement.instance;
			instance.onZoneChanged = (Action)Delegate.Remove(instance.onZoneChanged, new Action(this.OnZoneChanged));
		}
	}

	private void OnZoneChanged()
	{
		bool flag = ZoneManagement.instance.IsZoneActive(GTZone.monkeBlocks);
		if (flag == this.inBuilderZone)
		{
			return;
		}
		this.inBuilderZone = flag;
		this.SetVisible(flag);
	}

	private void SetVisible(bool visible)
	{
		foreach (Renderer renderer in this.allRenderers)
		{
			if (renderer != null)
			{
				renderer.enabled = visible;
			}
		}
		foreach (Canvas canvas in this.canvases)
		{
			if (canvas != null)
			{
				canvas.enabled = visible;
			}
		}
	}

	public List<Renderer> renderers;

	public List<Canvas> canvases;

	public List<GameObject> rootObjects;

	private bool inBuilderZone;

	private List<Renderer> allRenderers = new List<Renderer>(200);
}
