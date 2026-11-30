using System;
using UnityEngine;

public static class ObjectExtensions
{
	public static void Destroy(this Object target)
	{
		Object.Destroy(target);
	}

	public static T Instantiate<T>(this T obj) where T : Object
	{
		return Object.Instantiate<T>(obj);
	}

	public static T Instantiate<T>(this T obj, Transform parent) where T : Object
	{
		return Object.Instantiate<T>(obj, parent);
	}

	public static T Instantiate<T>(this T obj, Vector3 position, Quaternion rotation) where T : Object
	{
		return Object.Instantiate<T>(obj, position, rotation);
	}

	public static T Instantiate<T>(this T obj, Vector3 position, Quaternion rotation, Transform parent) where T : Object
	{
		return Object.Instantiate<T>(obj, position, rotation, parent);
	}

	private static Transform GetTransform(Object obj)
	{
		GameObject gameObject = obj as GameObject;
		Transform transform;
		if (gameObject == null)
		{
			Component component = obj as Component;
			if (component == null)
			{
				transform = null;
			}
			else
			{
				transform = component.transform;
			}
		}
		else
		{
			transform = gameObject.transform;
		}
		return transform;
	}
}
