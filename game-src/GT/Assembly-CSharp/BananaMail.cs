using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using GorillaNetworking;
using GorillaTagScripts;
using Newtonsoft.Json;
using PlayFab;
using UnityEngine;

public class BananaMail : MonoBehaviour
{
	public static event Action BananaMailStatusChange;

	public static event Action BananaMailUnreadChange;

	public static BananaMail.BananaMailStatus Status
	{
		get
		{
			return BananaMail._status;
		}
		internal set
		{
			BananaMail._status = value;
			Action bananaMailStatusChange = BananaMail.BananaMailStatusChange;
			if (bananaMailStatusChange == null)
			{
				return;
			}
			bananaMailStatusChange();
		}
	}

	[RuntimeInitializeOnLoadMethod]
	private static void Init()
	{
		BananaMail.Unread = 0;
		BananaMail.Messages = null;
		BananaMail._status = BananaMail.BananaMailStatus.none;
		BananaMail.readMessageIds.Clear();
	}

	private static void LoadReadMessageIds()
	{
		BananaMail.readMessageIds.Clear();
		string[] array = PlayerPrefs.GetString("BananaMailRead", string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			int num;
			if (int.TryParse(array[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out num))
			{
				BananaMail.readMessageIds.Add(num);
			}
		}
	}

	private static void SaveReadMessageIds()
	{
		PlayerPrefs.SetString("BananaMailRead", string.Join<int>(",", BananaMail.readMessageIds));
	}

	public static void MarkMessageRead(int id)
	{
		if (BananaMail.Status != BananaMail.BananaMailStatus.ready)
		{
			return;
		}
		if (!BananaMail.readMessageIds.Add(id))
		{
			return;
		}
		BananaMail.Unread = Math.Max(0, BananaMail.Unread - 1);
		Action bananaMailUnreadChange = BananaMail.BananaMailUnreadChange;
		if (bananaMailUnreadChange != null)
		{
			bananaMailUnreadChange();
		}
		BananaMail.SaveReadMessageIds();
	}

	private async void Start()
	{
		int tdCallsOut = 0;
		while (PlayFabTitleDataCache.Instance == null || GorillaComputer.instance == null || GorillaComputer.instance.GetServerTime().Year < 2000)
		{
			await Task.Delay(500);
		}
		List<BananaMail.BananaMailMessage> messages = new List<BananaMail.BananaMailMessage>();
		tdCallsOut++;
		PlayFabTitleDataCache.Instance.GetTitleData(this.titleDataKey, delegate(string data)
		{
			try
			{
				BananaMail.BananaMailMessage[] array = JsonConvert.DeserializeObject<BananaMail.BananaMailMessage[]>(data);
				if (array != null)
				{
					messages.AddRange(array);
				}
			}
			catch (Exception ex)
			{
				Debug.LogError("BananaMail :: Start :: Couldn't read the " + this.titleDataKey + " title data: " + ex.Message);
			}
			finally
			{
				int tdCallsOut3 = tdCallsOut;
				tdCallsOut = tdCallsOut3 - 1;
			}
		}, delegate(PlayFabError err)
		{
			Debug.Log(string.Format("BananaMail :: Start :: TitleData Error {0}", err));
			int tdCallsOut2 = tdCallsOut;
			tdCallsOut = tdCallsOut2 - 1;
		}, false);
		while (tdCallsOut > 0)
		{
			await Task.Yield();
		}
		SubscriptionManager.SubscriptionDetails subscriptionDetails = SubscriptionManager.LocalSubscriptionDetails();
		if (!subscriptionDetails.active && subscriptionDetails.daysAccrued > 0 && subscriptionDetails.subscriptionActiveUntilDate < GorillaComputer.instance.GetServerTime())
		{
			messages.Add(new BananaMail.BananaMailMessage
			{
				Subject = "WE'LL MISS YOU!!",
				Body = "Hello Very Important Monke!\n\nLooks like your Gorilla Tag Fan Club subscription has ended. I hope you had a good time and I'd love to see you come back soon! Sign up again by pressing OPTION 1 or at any GTFC Kiosk. -Lemming",
				SubjectKey = "MAIL_FAN_CLUB_ENDED_SUBJECT",
				BodyKey = "MAIL_FAN_CLUB_ENDED_BODY",
				HighlightPhrases = new string[] { "OPTION 1" },
				OffersFanClubSignUp = true,
				Sent = subscriptionDetails.subscriptionActiveUntilDate,
				Expires = subscriptionDetails.subscriptionActiveUntilDate.AddYears(1)
			});
		}
		messages.RemoveAll(new Predicate<BananaMail.BananaMailMessage>(BananaMail.BadDates));
		BananaMail.Unread = 0;
		BananaMail.LoadReadMessageIds();
		HashSet<int> hashSet = new HashSet<int>();
		for (int i = messages.Count - 1; i >= 0; i--)
		{
			int id = messages[i].GetId();
			if (BananaMail.readMessageIds.Contains(id))
			{
				hashSet.Add(id);
			}
			else
			{
				BananaMail.Unread++;
			}
		}
		BananaMail.readMessageIds.Clear();
		BananaMail.readMessageIds.UnionWith(hashSet);
		BananaMail.SaveReadMessageIds();
		messages.Sort();
		BananaMail.Messages = messages.ToArray();
		BananaMail.Status = BananaMail.BananaMailStatus.ready;
	}

	private static bool BadDates(BananaMail.BananaMailMessage m)
	{
		DateTime serverTime = GorillaComputer.instance.GetServerTime();
		return m.Expires < serverTime || m.Sent > serverTime;
	}

	[SerializeField]
	private string titleDataKey;

	[SerializeField]
	private BananaMail.BananaMailMessage[] messages;

	[Tooltip("Editor only: pretend the fan club (VIM) subscription ended, so the goodbye mail shows when playing")]
	[SerializeField]
	private bool testFanClubEnded;

	[Tooltip("Editor only: how many days ago the pretend subscription ended (the goodbye mail's sent date)")]
	[SerializeField]
	[Min(0f)]
	private int testFanClubEndedDaysAgo = 3;

	[Tooltip("Editor only: add a long lorem ipsum message, to check how a long body fits on the computer screen")]
	[SerializeField]
	private bool testLongMessage;

	[Tooltip("Editor only: show the Steam details before the fan club checkout on the computer, as on a Steam build")]
	[SerializeField]
	private bool testSteamWarning;

	public static BananaMail.BananaMailMessage[] Messages;

	private static BananaMail.BananaMailStatus _status;

	public static int Unread;

	private const string ReadMessagesPrefKey = "BananaMailRead";

	private static readonly HashSet<int> readMessageIds = new HashSet<int>();

	[Serializable]
	public class BananaMailMessage : IComparable<BananaMail.BananaMailMessage>
	{
		public int GetId()
		{
			return (this.subject + this.body + this.sent).GetHashCode();
		}

		public string Subject
		{
			get
			{
				return this.subject;
			}
			set
			{
				this.subject = value;
			}
		}

		public string Body
		{
			get
			{
				return this.body;
			}
			set
			{
				this.body = value;
			}
		}

		[JsonIgnore]
		public string SubjectKey { get; set; }

		[JsonIgnore]
		public string BodyKey { get; set; }

		[JsonIgnore]
		public string[] HighlightPhrases { get; set; }

		[JsonIgnore]
		public bool OffersFanClubSignUp { get; set; }

		public DateTime Sent
		{
			get
			{
				if (this.dtSent != null)
				{
					return this.dtSent.Value;
				}
				try
				{
					this.dtSent = new DateTime?(DateTime.Parse(this.sent, CultureInfo.InvariantCulture));
				}
				catch
				{
					this.dtSent = new DateTime?(DateTime.MinValue);
				}
				return this.dtSent.Value;
			}
			set
			{
				this.dtSent = new DateTime?(value);
			}
		}

		public DateTime Expires
		{
			get
			{
				if (this.dtExpires != null)
				{
					return this.dtExpires.Value;
				}
				try
				{
					this.dtExpires = new DateTime?(DateTime.Parse(this.expires, CultureInfo.InvariantCulture));
				}
				catch
				{
					this.dtExpires = new DateTime?(DateTime.MaxValue);
				}
				return this.dtExpires.Value;
			}
			set
			{
				this.dtExpires = new DateTime?(value);
			}
		}

		public int CompareTo(BananaMail.BananaMailMessage bmm)
		{
			return -this.Sent.CompareTo(bmm.Sent);
		}

		[SerializeField]
		private string subject;

		[SerializeField]
		private string body;

		[SerializeField]
		private string sent;

		[SerializeField]
		private string expires;

		private DateTime? dtSent;

		private DateTime? dtExpires;
	}

	public enum BananaMailStatus
	{
		none,
		loading,
		error,
		ready
	}
}
