using System;
using System.Collections.Generic;
using UnityEngine;

namespace GorillaUtil
{
	[CreateAssetMenu(fileName = "StringTable", menuName = "ScriptableObjects/Data/StringTable")]
	public class StringTable : ScriptableObject
	{
		public int Count
		{
			get
			{
				return this.entries.Length;
			}
		}

		public string KeyList
		{
			get
			{
				if (this.keyList.IsNullOrEmpty() && this.entries.Length != 0)
				{
					return this.buildKeyList();
				}
				return this.keyList;
			}
		}

		private string buildKeyList()
		{
			this.keyList = string.Empty;
			if (this.entries.Length != 0)
			{
				for (int i = 0; i < this.entries.Length - 1; i++)
				{
					this.keyList = this.keyList + this.entries[i].Key + ", ";
				}
				this.keyList += this.entries[this.entries.Length - 1].Key;
			}
			return this.keyList;
		}

		public bool ContainsKey(string key)
		{
			if (this.dict == null)
			{
				this.dict = new Dictionary<string, string>();
				for (int i = 0; i < this.entries.Length; i++)
				{
					this.dict.Add(this.entries[i].Key, this.entries[i].Value);
				}
			}
			return this.dict.ContainsKey(key);
		}

		public string FetchValue(string key)
		{
			if (this.ContainsKey(key))
			{
				return this.dict[key];
			}
			return null;
		}

		[SerializeField]
		private StringTable.StringPair[] entries;

		private Dictionary<string, string> dict;

		private string keyList;

		[Serializable]
		private struct StringPair
		{
			public string Key;

			public string Value;
		}
	}
}
