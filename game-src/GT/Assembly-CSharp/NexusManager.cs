using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NexusSDK;
using UnityEngine;
using UnityEngine.Networking;

[AddComponentMenu("GorillaTag/Cosmetics/Nexus Manager")]
public class NexusManager : MonoBehaviour
{
	public NexusManager.Environment CurrentEnvironment
	{
		get
		{
			return this.environment;
		}
	}

	private void Awake()
	{
		if (NexusManager.instance == null)
		{
			this.environment = NexusManager.Environment.PRODUCTION;
			NexusManager.instance = this;
			return;
		}
		Object.Destroy(this);
	}

	private void Start()
	{
		SDKInitializer.Init((this.environment == NexusManager.Environment.SANDBOX) ? "nexus_pk_ba155a8c229740489d214f024e25f25c" : "nexus_pk_4c18dcb1531846c7abad4cb00c5242bb", (this.environment == NexusManager.Environment.SANDBOX) ? "sandbox" : "production");
	}

	public async Task<Member> VerifyCreatorCode(string terminalId, string code, NexusGroupId id)
	{
		string text = SDKInitializer.ApiBaseUrl + "/manage/members/{memberCode}";
		text = text.Replace("{memberCode}", code);
		List<string> list = new List<string>();
		list.Add("groupId=" + id.Code);
		text += "?";
		text += string.Join("&", list);
		Debug.Log("CreatorCodeTerminal " + terminalId + " :: GetMemberByCode :: " + text);
		Member member;
		using (UnityWebRequest webRequest = UnityWebRequest.Get(text))
		{
			webRequest.SetRequestHeader("x-shared-secret", SDKInitializer.ApiKey);
			await webRequest.SendWebRequest();
			if (webRequest.responseCode == 200L)
			{
				Debug.Log("CreatorCodeTerminal " + terminalId + " :: GetMemberByCode :: valid");
				member = JsonConvert.DeserializeObject<Member>(webRequest.downloadHandler.text, new JsonSerializerSettings
				{
					NullValueHandling = NullValueHandling.Ignore
				});
			}
			else
			{
				Debug.Log("CreatorCodeTerminal " + terminalId + " :: GetMemberByCode :: invalid");
				member = default(Member);
			}
		}
		return member;
	}

	public async Task<bool> VerifyCreatorCodeJIT(string memberCode, string groupCode)
	{
		string text = SDKInitializer.ApiBaseUrl + "/manage/members/{memberCode}";
		text = text.Replace("{memberCode}", memberCode);
		List<string> list = new List<string>();
		list.Add("groupId=" + groupCode);
		text += "?";
		text += string.Join("&", list);
		bool flag;
		using (UnityWebRequest webRequest = UnityWebRequest.Get(text))
		{
			webRequest.SetRequestHeader("x-shared-secret", SDKInitializer.ApiKey);
			await webRequest.SendWebRequest();
			if (webRequest.responseCode == 200L)
			{
				flag = true;
			}
			else
			{
				flag = false;
			}
		}
		return flag;
	}

	private const string ENV_PRODUCTION = "production";

	private const string ENV_SANDBOX = "sandbox";

	private const string ENV_PRODUCTION_PUBLIC_API_KEY = "nexus_pk_4c18dcb1531846c7abad4cb00c5242bb";

	private const string ENV_SANDBOX_PUBLIC_API_KEY = "nexus_pk_ba155a8c229740489d214f024e25f25c";

	private NexusManager.Environment environment = NexusManager.Environment.SANDBOX;

	public static NexusManager instance;

	private Member[] validatedMembers;

	public enum Environment
	{
		PRODUCTION,
		SANDBOX
	}

	[Serializable]
	public class MemberCode
	{
		public string memberCode { get; set; }

		public NexusGroupId groupId { get; set; }
	}

	[Serializable]
	public struct GetMembersRequest
	{
		public int page { readonly get; set; }

		public int pageSize { readonly get; set; }
	}
}
