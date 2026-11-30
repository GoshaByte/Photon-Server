using System;
using UnityEngine;

[AddComponentMenu("Gorilla Tag/Experience Selector")]
public class ExperienceSelector : MonoBehaviour
{
	public int Selected
	{
		get
		{
			return this.selected;
		}
	}

	[SerializeField]
	private int selected;

	[SerializeField]
	private ExperienceSelector.Experience[] experiences = Array.Empty<ExperienceSelector.Experience>();

	[Serializable]
	public class Experience
	{
		public string name;

		[Tooltip("Enabled when this experience is selected, disabled when any other is")]
		public GameObject[] objects = Array.Empty<GameObject>();
	}
}
