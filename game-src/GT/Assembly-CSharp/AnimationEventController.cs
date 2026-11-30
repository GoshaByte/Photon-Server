using System;
using UnityEngine;

[AddComponentMenu("GorillaTag/Environment/Animation Event Controller")]
public class AnimationEventController : MonoBehaviour
{
	public void TriggerAttackVFX()
	{
		this.fxAttack.SetActive(false);
		this.fxAttack.SetActive(true);
	}

	public GameObject fxAttack;
}
