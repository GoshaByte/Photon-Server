using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[AddComponentMenu("GorillaTag/Seasonal/Prop Selector")]
public class PropSelector : MonoBehaviour
{
	private void Start()
	{
		foreach (GameObject gameObject in new List<GameObject>(this._props.OrderBy<GameObject, int>((GameObject x) => PropSelector._gRandom.Next()).Take<GameObject>(this._desiredActivePropsNum)))
		{
			gameObject.SetActive(true);
		}
	}

	[SerializeField]
	private List<GameObject> _props = new List<GameObject>();

	[SerializeField]
	private int _desiredActivePropsNum = 1;

	private static readonly Random _gRandom = new Random();
}
