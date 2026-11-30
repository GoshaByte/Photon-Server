using System;
using System.Collections;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

public class DearLemmingController : MonoBehaviour
{
	public static DearLemmingController instance { get; private set; }

	public event Action<DearLemmingController.DearLemmingResponse> OnCheckComplete;

	public event Action<DearLemmingController.DearLemmingResponse> OnSubmitComplete;

	public void Awake()
	{
		if (DearLemmingController.instance == null)
		{
			DearLemmingController.instance = this;
			return;
		}
		Object.Destroy(this);
	}

	public async void CheckCanSubmit()
	{
		if (!this.isChecking)
		{
			this.isChecking = true;
			await this.WaitForLogin();
			this.StartCheck();
		}
	}

	public async void SubmitMessage(string messageText)
	{
		if (!this.isSubmitting)
		{
			this.isSubmitting = true;
			await this.WaitForLogin();
			this.StartSubmit(messageText);
		}
	}

	private void StartCheck()
	{
		base.StartCoroutine(this.DoRequest("/api/CheckDearLemming", null, true));
	}

	private void StartSubmit(string messageText)
	{
		base.StartCoroutine(this.DoRequest("/api/SubmitDearLemming", messageText, false));
	}

	private IEnumerator DoRequest(string endpoint, string messageText, bool isCheckRequest)
	{
		DearLemmingController.DearLemmingRequest dearLemmingRequest = new DearLemmingController.DearLemmingRequest
		{
			MothershipId = MothershipClientContext.MothershipId,
			MothershipToken = MothershipClientContext.Token,
			MothershipTitleId = MothershipClientApiUnity.TitleId,
			MothershipEnvId = MothershipClientApiUnity.EnvironmentId,
			MessageText = messageText
		};
		UnityWebRequest request = new UnityWebRequest(BackendApiUrl.Build(PlayFabAuthenticatorSettings.VotingApiBaseUrl, endpoint), "POST");
		byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(dearLemmingRequest));
		bool retry = false;
		request.uploadHandler = new UploadHandlerRaw(bytes);
		request.downloadHandler = new DownloadHandlerBuffer();
		request.SetRequestHeader("Content-Type", "application/json");
		yield return request.SendWebRequest();
		if (request.result == UnityWebRequest.Result.Success || request.responseCode == 201L)
		{
			this.HandleResponse(request.downloadHandler.text, isCheckRequest);
		}
		else
		{
			long responseCode = request.responseCode;
			if ((responseCode < 500L || responseCode >= 600L) && request.result != UnityWebRequest.Result.ConnectionError)
			{
				this.HandleResponse(request.downloadHandler.text, isCheckRequest);
				yield break;
			}
			retry = true;
		}
		if (retry)
		{
			int num = (isCheckRequest ? this.checkRetryCount : this.submitRetryCount);
			if (num < this.maxRetriesOnFail)
			{
				int num2 = (int)Mathf.Pow(2f, (float)(num + 1));
				if (isCheckRequest)
				{
					this.checkRetryCount++;
				}
				else
				{
					this.submitRetryCount++;
				}
				yield return new WaitForSecondsRealtime((float)num2);
				if (isCheckRequest)
				{
					this.StartCheck();
				}
				else
				{
					this.StartSubmit(messageText);
				}
			}
			else
			{
				if (isCheckRequest)
				{
					this.checkRetryCount = 0;
				}
				else
				{
					this.submitRetryCount = 0;
				}
				this.HandleResponse(null, isCheckRequest);
			}
		}
		yield break;
	}

	private void HandleResponse(string json, bool isCheckRequest)
	{
		DearLemmingController.DearLemmingResponse dearLemmingResponse = null;
		if (!string.IsNullOrEmpty(json))
		{
			try
			{
				dearLemmingResponse = JsonConvert.DeserializeObject<DearLemmingController.DearLemmingResponse>(json);
			}
			catch
			{
			}
		}
		if (isCheckRequest)
		{
			this.isChecking = false;
			Action<DearLemmingController.DearLemmingResponse> onCheckComplete = this.OnCheckComplete;
			if (onCheckComplete == null)
			{
				return;
			}
			onCheckComplete(dearLemmingResponse);
			return;
		}
		else
		{
			this.isSubmitting = false;
			Action<DearLemmingController.DearLemmingResponse> onSubmitComplete = this.OnSubmitComplete;
			if (onSubmitComplete == null)
			{
				return;
			}
			onSubmitComplete(dearLemmingResponse);
			return;
		}
	}

	private async Task WaitForLogin()
	{
		while (!MothershipClientApiUnity.IsClientLoggedIn())
		{
			await Task.Yield();
			await Task.Delay(1000);
		}
	}

	private int maxRetriesOnFail = 3;

	private int checkRetryCount;

	private int submitRetryCount;

	private bool isChecking;

	private bool isSubmitting;

	[Serializable]
	private class DearLemmingRequest
	{
		public string MothershipId;

		public string MothershipToken;

		public string MothershipTitleId;

		public string MothershipEnvId;

		public string MessageText;
	}

	[Serializable]
	public class DearLemmingResponse
	{
		public bool CanSubmit;

		public DateTime? NextSubmitTimeUtc;

		public double? SecondsUntilNextSubmit;

		public string Error;

		public int StatusCode;
	}
}
