using System;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;

public class ArcadeMachineJoystick : HandHold, ISnapTurnOverride, IRequestableOwnershipGuardCallbacks
{
	public bool heldByLocalPlayer { get; private set; }

	public bool IsHeldRightHanded
	{
		get
		{
			return this.heldByLocalPlayer && this.xrNode == XRNode.RightHand;
		}
	}

	public int player { get; private set; }

	public void Init(IResimulateRequest resimulate, int player)
	{
		this.resimulate = resimulate;
		this.player = player;
		this.guard = base.GetComponent<RequestableOwnershipGuard>();
		this.guard.AddCallbackTarget(this);
	}

	public void BindController(bool leftHand)
	{
		this.xrNode = (leftHand ? XRNode.LeftHand : XRNode.RightHand);
		this.heldByLocalPlayer = true;
		if (!leftHand)
		{
			if (!this.snapTurn)
			{
				this.snapTurn = GorillaTagger.Instance.GetComponent<GorillaSnapTurn>();
			}
			if (this.snapTurn != null)
			{
				this.snapTurnOverride = true;
				this.snapTurn.SetTurningOverride(this);
			}
		}
		if (PhotonNetwork.IsMasterClient)
		{
			this.guard.TransferOwnership(PhotonNetwork.LocalPlayer, "");
			return;
		}
		if (!this.guard.isMine)
		{
			this.guard.RequestOwnership(new Action(this.OnOwnershipSuccess), new Action(this.OnOwnershipFail));
		}
	}

	private void OnOwnershipSuccess()
	{
	}

	private void OnOwnershipFail()
	{
		this.ForceRelease();
	}

	public void UnbindController()
	{
		this.heldByLocalPlayer = false;
		if (this.snapTurnOverride)
		{
			this.snapTurnOverride = false;
			this.snapTurn.UnsetTurningOverride(this);
		}
	}

	private ArcadeButtons OnInputUpdate()
	{
		ArcadeButtons arcadeButtons = (ArcadeButtons)0;
		if (this.heldByLocalPlayer)
		{
			arcadeButtons |= ArcadeButtons.GRAB;
			if (ControllerInputPoller.Primary2DAxis(this.xrNode).y > 0.5f)
			{
				arcadeButtons |= ArcadeButtons.UP;
			}
			if (ControllerInputPoller.Primary2DAxis(this.xrNode).y < -0.5f)
			{
				arcadeButtons |= ArcadeButtons.DOWN;
			}
			if (ControllerInputPoller.Primary2DAxis(this.xrNode).x < -0.5f)
			{
				arcadeButtons |= ArcadeButtons.LEFT;
			}
			if (ControllerInputPoller.Primary2DAxis(this.xrNode).x > 0.5f)
			{
				arcadeButtons |= ArcadeButtons.RIGHT;
			}
			if (ControllerInputPoller.PrimaryButtonPress(this.xrNode))
			{
				arcadeButtons |= ArcadeButtons.B0;
			}
			if (ControllerInputPoller.SecondaryButtonPress(this.xrNode))
			{
				arcadeButtons |= ArcadeButtons.B1;
			}
			if (ControllerInputPoller.TriggerFloat(this.xrNode) > 0.5f)
			{
				arcadeButtons |= ArcadeButtons.TRIGGER;
			}
		}
		return arcadeButtons;
	}

	public void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		if (info.Sender != info.photonView.Owner)
		{
			return;
		}
		if (stream.Count < 2)
		{
			return;
		}
		object obj = stream.ReceiveNext();
		if (!(obj is int))
		{
			return;
		}
		int num = (int)obj;
		int num2 = num >> 8;
		byte b = (byte)(num & 255);
		if (num2 < 0)
		{
			return;
		}
		byte[] array = stream.ReceiveNext() as byte[];
		if (array == null || array.Length > 4096)
		{
			return;
		}
		this.incomingInputHistory.Clear();
		this.incomingInputHistory.Add(new ArcadeMachineJoystick.InputHistoryEntry
		{
			frame = num2,
			state = (ArcadeButtons)b
		});
		for (int i = 0; i < array.Length; i++)
		{
			byte b2 = array[i];
			int num3 = b2 >> 3;
			int num4 = (int)(b2 & 7);
			b ^= (byte)(1 << num4);
			if (num3 != 0)
			{
				if (num3 == 31)
				{
					if (i + 1 >= array.Length)
					{
						return;
					}
					i++;
					num3 = (int)array[i];
					if (num3 == 255)
					{
						if (i + 2 >= array.Length)
						{
							return;
						}
						num3 = (int)(byte.MaxValue * array[i + 1] + array[i + 2]);
						i += 2;
					}
					if (num3 == 0)
					{
						return;
					}
				}
				num2 += num3;
				this.incomingInputHistory.Add(new ArcadeMachineJoystick.InputHistoryEntry
				{
					frame = num2,
					state = (ArcadeButtons)b
				});
			}
		}
		for (int j = 0; j < this.incomingInputHistory.Count; j++)
		{
			ArcadeMachineJoystick.InputHistoryEntry inputHistoryEntry = this.incomingInputHistory[j];
			ArcadeButtons inputState = this.GetInputState(inputHistoryEntry.frame);
			if (inputHistoryEntry.state != inputState)
			{
				this.resimulate.RequestResimulate(inputHistoryEntry.frame);
				break;
			}
		}
		List<ArcadeMachineJoystick.InputHistoryEntry> list = this.incomingInputHistory;
		List<ArcadeMachineJoystick.InputHistoryEntry> list2 = this.inputHistory;
		this.inputHistory = list;
		this.incomingInputHistory = list2;
	}

	public void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
	{
		bool flag = this.historyHasChanged;
		if (this.lastSentArray != null && !this.historyHasChanged)
		{
			stream.SendNext(this.lastSentHeader);
			stream.SendNext(this.lastSentArray);
			return;
		}
		this.historyHasChanged = false;
		this.scratchBytes.Clear();
		int num;
		byte b;
		if (this.inputHistory.Count == 0)
		{
			num = 0;
			b = 0;
		}
		else
		{
			num = this.inputHistory[0].frame;
			b = (byte)this.inputHistory[0].state;
		}
		int num2 = (num << 8) | (int)(b & byte.MaxValue);
		stream.SendNext(num2);
		this.lastSentHeader = num2;
		for (int i = 1; i < this.inputHistory.Count; i++)
		{
			ArcadeMachineJoystick.InputHistoryEntry inputHistoryEntry = this.inputHistory[i];
			int num3 = inputHistoryEntry.frame - num;
			byte b2 = (byte)inputHistoryEntry.state ^ b;
			byte b3 = 0;
			while (b2 != 0)
			{
				byte b4 = b2 & (b2 - 1);
				int num4 = (int)(b2 - b4);
				if (num4 <= 16)
				{
					switch (num4)
					{
					case 1:
						b3 = 0;
						break;
					case 2:
						b3 = 1;
						break;
					case 3:
						break;
					case 4:
						b3 = 2;
						break;
					default:
						if (num4 != 8)
						{
							if (num4 == 16)
							{
								b3 = 4;
							}
						}
						else
						{
							b3 = 3;
						}
						break;
					}
				}
				else if (num4 != 32)
				{
					if (num4 != 64)
					{
						if (num4 == 128)
						{
							b3 = 7;
						}
					}
					else
					{
						b3 = 6;
					}
				}
				else
				{
					b3 = 5;
				}
				if (b4 != 0)
				{
					this.scratchBytes.Add(b3);
				}
				b2 = b4;
			}
			byte b5 = 0;
			byte b6 = 0;
			if (num3 > 30)
			{
				if (num3 >= 255)
				{
					b6 = (byte)(num3 / 255);
					b5 = (byte)(num3 - (int)(b6 * byte.MaxValue));
				}
				else
				{
					b5 = (byte)num3;
				}
				num3 = 31;
			}
			this.scratchBytes.Add((byte)((num3 << 3) | (int)b3));
			if (b6 != 0)
			{
				this.scratchBytes.Add(byte.MaxValue);
				this.scratchBytes.Add(b6);
				this.scratchBytes.Add(b5);
			}
			else if (b5 != 0)
			{
				this.scratchBytes.Add(b5);
			}
			num = inputHistoryEntry.frame;
			b = (byte)inputHistoryEntry.state;
		}
		byte[] array = new byte[this.scratchBytes.Count];
		this.scratchBytes.CopyTo(array);
		this.lastSentArray = array;
		stream.SendNext(array);
	}

	public void ReceiveRemoteState(ArcadeButtons newState)
	{
	}

	public bool TurnOverrideActive()
	{
		return this.snapTurnOverride;
	}

	public override bool CanBeGrabbed(GorillaGrabber grabber)
	{
		return true;
	}

	public void ForceRelease()
	{
		this.heldByLocalPlayer = false;
	}

	public void OnOwnershipTransferred(NetPlayer toPlayer, NetPlayer fromPlayer)
	{
		if (this.heldByLocalPlayer && (toPlayer == null || !toPlayer.IsLocal))
		{
			this.ForceRelease();
		}
	}

	public bool OnOwnershipRequest(NetPlayer fromPlayer)
	{
		return !this.heldByLocalPlayer;
	}

	public bool OnMasterClientAssistedTakeoverRequest(NetPlayer fromPlayer, NetPlayer toPlayer)
	{
		return !this.heldByLocalPlayer;
	}

	public void OnMyOwnerLeft()
	{
	}

	public void OnMyCreatorLeft()
	{
	}

	public void ClearInputHistory()
	{
		this.inputHistory.Clear();
		this.historyHasChanged = true;
	}

	public void Tick(int frame)
	{
		this.lastTickFrame = frame;
		Player owner = this.guard.photonView.Owner;
		if (!(((owner != null) ? new bool?(owner.IsLocal) : null) ?? false))
		{
			return;
		}
		if (this.inputHistory.Count > 0 && frame <= this.inputHistory[this.inputHistory.Count - 1].frame)
		{
			return;
		}
		ArcadeButtons arcadeButtons = this.OnInputUpdate();
		if (this.inputHistory.Count == 0 || arcadeButtons != this.inputHistory[this.inputHistory.Count - 1].state)
		{
			this.inputHistory.Add(new ArcadeMachineJoystick.InputHistoryEntry
			{
				frame = frame,
				state = arcadeButtons
			});
			int num = frame - this.historyDurationFrames;
			int num2 = 0;
			while (this.inputHistory.Count > 1 && this.inputHistory[1].frame < num)
			{
				this.inputHistory.RemoveAt(0);
				num2++;
			}
			this.historyHasChanged = true;
		}
	}

	private string InputHistoryToString(List<ArcadeMachineJoystick.InputHistoryEntry> inputHistory)
	{
		string text = "[";
		foreach (ArcadeMachineJoystick.InputHistoryEntry inputHistoryEntry in inputHistory)
		{
			text += string.Format("{0}:{1}\n", inputHistoryEntry.frame, inputHistoryEntry.state);
		}
		text += "]";
		return text;
	}

	public ArcadeButtons GetInputState(int frame)
	{
		if (this.inputHistory.Count == 0)
		{
			return (ArcadeButtons)0;
		}
		ArcadeMachineJoystick.InputHistoryEntry inputHistoryEntry = new ArcadeMachineJoystick.InputHistoryEntry
		{
			frame = frame
		};
		int num = this.inputHistory.BinarySearch(inputHistoryEntry, this.historyComparer);
		if (num < 0)
		{
			int num2 = ~num;
			return this.inputHistory[(num2 == 0) ? 0 : (num2 - 1)].state;
		}
		return this.inputHistory[num].state;
	}

	public void GetInputStates(int frame, out ArcadeButtons thisFrame, out ArcadeButtons lastFrame)
	{
		if (this.inputHistory.Count == 0)
		{
			thisFrame = (ArcadeButtons)0;
			lastFrame = (ArcadeButtons)0;
			return;
		}
		ArcadeMachineJoystick.InputHistoryEntry inputHistoryEntry = new ArcadeMachineJoystick.InputHistoryEntry
		{
			frame = frame
		};
		int num = this.inputHistory.BinarySearch(inputHistoryEntry, this.historyComparer);
		int num3;
		if (num < 0)
		{
			int num2 = ~num;
			if (num2 == 0)
			{
				num3 = 0;
			}
			else
			{
				num3 = num2 - 1;
			}
		}
		else
		{
			num3 = num;
		}
		thisFrame = this.inputHistory[num3].state;
		lastFrame = this.inputHistory[(num3 > 0) ? (num3 - 1) : 0].state;
	}

	private XRNode xrNode;

	private RequestableOwnershipGuard guard;

	private GorillaSnapTurn snapTurn;

	private bool snapTurnOverride;

	private IResimulateRequest resimulate;

	private List<byte> scratchBytes = new List<byte>();

	private bool historyHasChanged;

	private int lastSentHeader;

	private byte[] lastSentArray;

	private List<ArcadeMachineJoystick.InputHistoryEntry> inputHistory = new List<ArcadeMachineJoystick.InputHistoryEntry>();

	private List<ArcadeMachineJoystick.InputHistoryEntry> incomingInputHistory = new List<ArcadeMachineJoystick.InputHistoryEntry>();

	private int historyDurationFrames = 180;

	private int lastTickFrame;

	private const int MaxHistoryPackedBytes = 4096;

	private ArcadeMachineJoystick.HistoryComparer historyComparer = new ArcadeMachineJoystick.HistoryComparer();

	private struct InputHistoryEntry
	{
		public ArcadeButtons state;

		public int frame;
	}

	private class HistoryComparer : IComparer<ArcadeMachineJoystick.InputHistoryEntry>
	{
		public int Compare(ArcadeMachineJoystick.InputHistoryEntry a, ArcadeMachineJoystick.InputHistoryEntry b)
		{
			return a.frame.CompareTo(b.frame);
		}
	}
}
