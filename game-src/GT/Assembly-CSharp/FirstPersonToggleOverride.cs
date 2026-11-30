using System;
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class FirstPersonToggleOverride : MonoBehaviour
{
	public bool Toggle
	{
		get
		{
			return this.toggle;
		}
	}

	public Renderer Renderer
	{
		get
		{
			return this._renderer;
		}
	}

	[SerializeField]
	private Renderer _renderer;

	[SerializeField]
	private bool toggle;

	[SerializeField]
	private bool doNotToggle = true;
}
