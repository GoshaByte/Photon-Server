using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

[AddComponentMenu("Gorilla Tag/Basketball Scoreboard")]
public class BasketballScoreboard : MonoBehaviour
{
	private void OnEnable()
	{
		if (!this.hoop)
		{
			return;
		}
		this.hoop.OnScoresChanged += this.UpdateDisplay;
		this.UpdateDisplay();
	}

	private void OnDisable()
	{
		if (this.hoop)
		{
			this.hoop.OnScoresChanged -= this.UpdateDisplay;
		}
	}

	private void UpdateDisplay()
	{
		this._sorted.Clear();
		foreach (BasketballHoop.ScoreEntry scoreEntry in this.hoop.Scores)
		{
			if (Utils.PlayerInRoom(scoreEntry.actorNumber))
			{
				this._sorted.Add(scoreEntry);
			}
		}
		if (this._sorted.Count == 0)
		{
			this.text.text = "<align=center>" + this.emptyText + "</align>";
			return;
		}
		for (int i = 1; i < this._sorted.Count; i++)
		{
			BasketballHoop.ScoreEntry scoreEntry2 = this._sorted[i];
			int num = i - 1;
			while (num >= 0 && this._sorted[num].score < scoreEntry2.score)
			{
				this._sorted[num + 1] = this._sorted[num];
				num--;
			}
			this._sorted[num + 1] = scoreEntry2;
		}
		this._sb.Clear();
		this._sb.Append("<align=left>PLAYER<pos=").Append(this.scoreColumnPercent).Append("%>PTS\n");
		int num2 = Mathf.Min(this._sorted.Count, this.maxLines);
		for (int j = 0; j < num2; j++)
		{
			NetPlayer netPlayer = NetPlayer.Get(this._sorted[j].actorNumber);
			string text = ((netPlayer != null) ? netPlayer.SanitizedNickName : null);
			if (string.IsNullOrEmpty(text))
			{
				text = ((netPlayer != null) ? netPlayer.DefaultName : null) ?? "UNKNOWN";
			}
			if (text.Length > this.maxNameLength)
			{
				text = text.Substring(0, this.maxNameLength);
			}
			this._sb.Append("<noparse>").Append(text).Append("</noparse><pos=")
				.Append(this.scoreColumnPercent)
				.Append("%>")
				.Append(this._sorted[j].score)
				.Append('\n');
		}
		this.text.text = this._sb.ToString();
	}

	[SerializeField]
	private BasketballHoop hoop;

	[SerializeField]
	private TMP_Text text;

	[SerializeField]
	private int maxLines = 10;

	[SerializeField]
	private int maxNameLength = 12;

	[Tooltip("Horizontal position of the score column, as a percentage of the text width")]
	[SerializeField]
	private int scoreColumnPercent = 78;

	[TextArea]
	[SerializeField]
	private string emptyText = "Grab a ball from the bin\nand shoot some hoops!";

	private readonly List<BasketballHoop.ScoreEntry> _sorted = new List<BasketballHoop.ScoreEntry>();

	private readonly StringBuilder _sb = new StringBuilder(512);
}
