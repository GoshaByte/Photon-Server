using System;
using System.Threading.Tasks;
using GorillaNetworking;
using UnityEngine;
using UnityEngine.Events;

public class FirstTimeThisVersion : MonoBehaviour
{
	private async void Start()
	{
		while (GorillaComputer.instance == null || GorillaComputer.instance.GetServerTime().Year < 2000)
		{
			await Task.Delay(500);
		}
		this.oldData = PlayerPrefs.GetString("Version%Build", "0%0");
		this.newData = GorillaComputer.instance.version + "%" + GorillaComputer.instance.buildCode;
		if (this.oldData != this.newData)
		{
			if (this.oldData.Split("%", StringSplitOptions.None)[0] != this.newData.Split("%", StringSplitOptions.None)[0])
			{
				UnityEvent onFirstTimeThisVersion = this.OnFirstTimeThisVersion;
				if (onFirstTimeThisVersion != null)
				{
					onFirstTimeThisVersion.Invoke();
				}
			}
			UnityEvent onFirstTimeThisBuild = this.OnFirstTimeThisBuild;
			if (onFirstTimeThisBuild != null)
			{
				onFirstTimeThisBuild.Invoke();
			}
			PlayerPrefs.SetString("Version%Build", this.newData);
		}
	}

	private void InvokeVersion()
	{
		UnityEvent onFirstTimeThisVersion = this.OnFirstTimeThisVersion;
		if (onFirstTimeThisVersion == null)
		{
			return;
		}
		onFirstTimeThisVersion.Invoke();
	}

	private void InvokeBuild()
	{
		UnityEvent onFirstTimeThisBuild = this.OnFirstTimeThisBuild;
		if (onFirstTimeThisBuild == null)
		{
			return;
		}
		onFirstTimeThisBuild.Invoke();
	}

	private const string PP_KEY = "Version%Build";

	[SerializeField]
	private UnityEvent OnFirstTimeThisVersion;

	[SerializeField]
	private UnityEvent OnFirstTimeThisBuild;

	private string oldData;

	private string newData;
}
