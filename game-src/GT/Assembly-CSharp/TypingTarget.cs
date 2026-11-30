using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class TypingTarget : GenericObservable
{
	public string Text
	{
		get
		{
			return this.value;
		}
	}

	private void Awake()
	{
		this.tmp = base.GetComponent<TMP_Text>();
		this.tmp.text = " ";
		this.cursor.gameObject.SetActive(false);
	}

	public void Append(string s)
	{
		if (this.value.Length == this.charLength)
		{
			return;
		}
		this.index++;
		List<char> list = new List<char>(this.value.ToCharArray());
		list.Insert(this.index, s[0]);
		this.value = new string(list.ToArray());
	}

	public void Delete()
	{
		if (this.value.Length == 0)
		{
			return;
		}
		List<char> list = new List<char>(this.value.ToCharArray());
		list.RemoveAt(this.index);
		this.value = new string(list.ToArray());
		this.index--;
	}

	public void Clear()
	{
		this.index = -1;
		this.value = string.Empty;
		this.cursor.gameObject.SetActive(false);
	}

	public void MoveCursor(int i)
	{
		this.index = Mathf.Clamp(this.index + i, -1, this.value.Length - 1);
	}

	protected override void OnLostObservable()
	{
		base.OnLostObservable();
		if (this.backupId.IsNullOrEmpty())
		{
			return;
		}
		PlayerPrefs.SetString("TypingTarget" + this.backupId, this.value);
		PlayerPrefs.Save();
		this.Clear();
	}

	protected override void OnBecameObservable()
	{
		base.OnBecameObservable();
		if (this.backupId.IsNullOrEmpty())
		{
			return;
		}
		this.value = PlayerPrefs.GetString("TypingTarget" + this.backupId, string.Empty);
		this.index = this.value.Length - 1;
	}

	protected override void ObservableSliceUpdate()
	{
		if (this.tmp.text != this.value + " ")
		{
			this.tmp.text = this.value + " ";
		}
		if (this.index != this.pindex && this.index >= -1 && this.index + 1 < this.tmp.textInfo.characterCount)
		{
			this.cursor.gameObject.SetActive(true);
			this.cursor.localPosition = this.tmp.textInfo.characterInfo[this.index + 1].bottomLeft;
			this.pindex = this.index;
		}
	}

	private int index = -1;

	private int pindex = -1;

	private TMP_Text tmp;

	private string value;

	[SerializeField]
	private int charLength = 500;

	[SerializeField]
	private Transform cursor;

	[SerializeField]
	private string backupId;
}
