using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

public static class NativeArrayPool<T> where T : struct
{
	static NativeArrayPool()
	{
		Application.quitting += NativeArrayPool<T>.OnQuit;
	}

	private static void OnQuit()
	{
		NativeArrayPool<T>.Dispose();
	}

	[OnEnterPlay_Run]
	public static void Dispose()
	{
		if (NativeArrayPool<T>._lookup == null)
		{
			return;
		}
		foreach (Stack<NativeArray<T>> stack in NativeArrayPool<T>._lookup.Values)
		{
			foreach (NativeArray<T> nativeArray in stack)
			{
				nativeArray.Dispose();
			}
		}
		NativeArrayPool<T>._lookup.Clear();
	}

	public static NativeArray<T> Get(int length)
	{
		NativeArray<T> nativeArray;
		if (!NativeArrayPool<T>.GetCollectionForLength(length).TryPop(out nativeArray))
		{
			nativeArray = new NativeArray<T>(length, Allocator.Persistent, NativeArrayOptions.ClearMemory);
		}
		return nativeArray;
	}

	public static void Return(NativeArray<T> item)
	{
		NativeArrayPool<T>.GetCollectionForLength(item.Length).Push(item);
	}

	private static Stack<NativeArray<T>> GetCollectionForLength(int length)
	{
		Stack<NativeArray<T>> stack;
		if (!NativeArrayPool<T>._lookup.TryGetValue(length, out stack))
		{
			stack = new Stack<NativeArray<T>>();
			NativeArrayPool<T>._lookup.Add(length, stack);
		}
		return stack;
	}

	private static Dictionary<int, Stack<NativeArray<T>>> _lookup = new Dictionary<int, Stack<NativeArray<T>>>();
}
