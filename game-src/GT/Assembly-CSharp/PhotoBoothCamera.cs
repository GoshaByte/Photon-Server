using System;
using System.Collections.Generic;
using System.IO;
using GorillaNetworking;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

public class PhotoBoothCamera : MonoBehaviour
{
	public void SetSaveImageToDevice(bool b)
	{
		this.saveImageToDevice = b;
	}

	public void Clear()
	{
		this.rt.Clear();
	}

	public void Capture(float FOV = 60f)
	{
		this.cam.fieldOfView = FOV;
		this.cam.Render();
		this.rt.Add(new RenderTexture(this.renderTexture.width, this.renderTexture.height, 1));
		Graphics.Blit(this.renderTexture, this.rt[this.rt.Count - 1]);
		Action<Texture, int> onCapture = this.OnCapture;
		if (onCapture != null)
		{
			onCapture(this.rt[this.rt.Count - 1], this.rt.Count - 1);
		}
		UnityEvent onCaptureImage = this.OnCaptureImage;
		if (onCaptureImage == null)
		{
			return;
		}
		onCaptureImage.Invoke();
	}

	private void _print()
	{
		string fileName = this.saveName;
		if (this.appendDateToFile)
		{
			DateTime dateTime = DateTime.UtcNow;
			if (GorillaComputer.instance != null)
			{
				dateTime = GorillaComputer.instance.GetServerTime();
			}
			fileName += dateTime.ToString("yyyyMMddHHmmss");
		}
		Texture2D print = new Texture2D(this.renderTexture.width, this.renderTexture.height * this.rt.Count);
		for (int i = 0; i < this.rt.Count; i++)
		{
			Graphics.CopyTexture(this.rt[i], 0, 0, 0, 0, this.rt[i].width, this.rt[i].height, print, 0, 0, 0, this.rt[i].height * i);
		}
		NativeArray<Color32> narray = new NativeArray<Color32>(print.width * print.height, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		AsyncGPUReadback.RequestIntoNativeArray<Color32>(ref narray, print, 0, delegate(AsyncGPUReadbackRequest request)
		{
			if (!request.hasError)
			{
				if (this.overlay)
				{
					Color32[] pixels = this.overlay.GetPixels32();
					for (int j = 0; j < narray.Length; j++)
					{
						if (j < pixels.Length && pixels[j].a > 0)
						{
							narray[j] = pixels[j];
						}
					}
				}
				this.SaveImage(print, narray, fileName, this.imageDescription);
			}
			narray.Dispose();
			UnityEvent onSaveImage = this.OnSaveImage;
			if (onSaveImage == null)
			{
				return;
			}
			onSaveImage.Invoke();
		});
	}

	public void Print()
	{
		if (this.saveImageToDevice)
		{
			this._print();
		}
	}

	private void SaveImage(Texture rt, NativeArray<Color32> narray, string fileName, string desc)
	{
		NativeArray<byte> nativeArray = ImageConversion.EncodeNativeArrayToJPG<Color32>(narray, rt.graphicsFormat, (uint)rt.width, (uint)rt.height, 0U, 75);
		File.WriteAllBytes(Path.Combine(Application.persistentDataPath, fileName + ".jpg"), nativeArray.ToArray());
		nativeArray.Dispose();
	}

	[SerializeField]
	private Camera cam;

	[SerializeField]
	private RenderTexture renderTexture;

	[SerializeField]
	private string saveName = "img";

	[SerializeField]
	private bool appendDateToFile;

	[SerializeField]
	private string imageDescription = "";

	[SerializeField]
	private Texture2D overlay;

	[SerializeField]
	private UnityEvent OnCaptureImage;

	[SerializeField]
	private UnityEvent OnSaveImage;

	private List<RenderTexture> rt = new List<RenderTexture>();

	public Action<Texture, int> OnCapture;

	private bool saveImageToDevice;
}
