using System;
using UnityEngine;

public class EventDialogueBank : MonoBehaviour
{
	private void Awake()
	{
		for (int i = 0; i < this.bank.Length; i++)
		{
			if (this.bank[i].audioSource == null)
			{
				this.bank[i].audioSource = this.defaultAudioSource;
			}
			this.bank[i].audioSource.playOnAwake = false;
			this.bank[i].audioSource.gameObject.SetActive(true);
		}
	}

	private void LateUpdate()
	{
		if (this._index == Mathf.FloorToInt(this.index) - 1)
		{
			return;
		}
		this._index = Mathf.FloorToInt(this.index) - 1;
		if (this._index < 0 || this._index >= this.bank.Length || this.bank[this._index].audioClip == null || this.bank[this._index].audioSource == null)
		{
			return;
		}
		if (this.bank[this._index].audioSource.isPlaying)
		{
			this.bank[this._index].audioSource.Stop();
		}
		this.bank[this._index].audioSource.clip = this.bank[this._index].audioClip;
		this.bank[this._index].audioSource.Play();
	}

	[SerializeField]
	private EventDialogueBank.EventDialogueBankEntry[] bank;

	[SerializeField]
	private AudioSource defaultAudioSource;

	[SerializeField]
	private float index;

	private int _index = -1;

	[Serializable]
	public struct EventDialogueBankEntry
	{
		public AudioClip audioClip;

		public AudioSource audioSource;
	}
}
