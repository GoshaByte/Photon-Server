using System;
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

internal class RollbackGameEngine<T> : IResimulateRequest
{
	public int currentFrame
	{
		get
		{
			return this.currentState.frame;
		}
	}

	public RollbackGameEngine(IArcadeSimulator<T> simulator, ArcadeMachineJoystick[] sticks, int frameRate = 30, float timeBetweenAnchorStates = 0.5f, float maxRollbackDuration = 6f, float settleDuration = 1.5f)
	{
		this.simulator = simulator;
		this.sticks = sticks;
		this.buttonsArray = new ArcadeButtons[sticks.Length];
		this.buttonsArrayLastFrame = new ArcadeButtons[sticks.Length];
		this.anchorStateFrameInterval = Mathf.FloorToInt(timeBetweenAnchorStates * (float)frameRate);
		this.frameDuration = 1f / (float)frameRate;
		this.anchorStateMaxCount = Mathf.CeilToInt(maxRollbackDuration / timeBetweenAnchorStates);
		this.anchorStates = new List<RollbackGameEngine<T>.GameStateAtFrame>(this.anchorStateMaxCount);
		this.settleFrames = Mathf.CeilToInt(settleDuration * (float)frameRate);
		for (int i = 0; i < sticks.Length; i++)
		{
			sticks[i].Init(this, i);
		}
	}

	public void FinalizeJoinGameData(out double anchorFrameTimestamp, out int anchorFrame, out T anchorState)
	{
		int num = this.currentState.frame - this.settleFrames;
		int num2 = 0;
		for (int i = this.anchorStates.Count - 1; i > 0; i--)
		{
			if (this.anchorStates[i].frame <= num)
			{
				num2 = i;
				break;
			}
		}
		this.anchorStates.RemoveRange(0, num2);
		this.finalizedFrame = this.anchorStates[0].frame;
		anchorFrame = this.anchorStates[0].frame;
		anchorState = this.anchorStates[0].gameState;
		anchorFrameTimestamp = this.nextFrameTimestamp - (double)(this.currentState.frame + 1 - anchorFrame) * (double)this.frameDuration;
	}

	public void JoinGameInProgress(double anchorFrameTimestamp, int anchorFrame, T anchorState)
	{
		this.anchorStates.Clear();
		this.currentState = new RollbackGameEngine<T>.GameStateAtFrame
		{
			frame = anchorFrame,
			gameState = anchorState
		};
		this.anchorStates.Add(this.currentState);
		this.nextAnchorStateFrame = anchorFrame + this.anchorStateFrameInterval;
		this.finalizedFrame = anchorFrame;
		int num = anchorFrame + (int)Math.Floor((PhotonNetwork.Time - anchorFrameTimestamp) / (double)this.frameDuration);
		this.nextFrameTimestamp = anchorFrameTimestamp + (double)(num + 1 - anchorFrame) * (double)this.frameDuration;
		while (this.currentState.frame < num)
		{
			this.NextFrame(false);
		}
	}

	public void StartGame(T startState)
	{
		this.currentState = new RollbackGameEngine<T>.GameStateAtFrame
		{
			frame = 0,
			gameState = startState
		};
		ArcadeMachineJoystick[] array = this.sticks;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].ClearInputHistory();
		}
		this.anchorStates.Clear();
		this.anchorStates.Add(this.currentState);
		this.nextAnchorStateFrame = this.anchorStateFrameInterval;
		this.finalizedFrame = -1;
		if (PhotonNetwork.Time == 0.0)
		{
			this.nextFrameTimestamp = 0.0;
		}
		else
		{
			this.nextFrameTimestamp = PhotonNetwork.Time + (double)this.frameDuration;
		}
		this.resimulateFromFrame = -1;
	}

	public void RequestResimulate(int fromFrame)
	{
		this.resimulateFromFrame = ((this.resimulateFromFrame < 0) ? fromFrame : Math.Min(this.resimulateFromFrame, fromFrame));
	}

	public void Update()
	{
		if (this.nextFrameTimestamp == 0.0)
		{
			if (!PhotonNetwork.InRoom || PhotonNetwork.Time == 0.0)
			{
				return;
			}
			this.nextFrameTimestamp = PhotonNetwork.Time + (double)this.frameDuration;
		}
		double time = PhotonNetwork.Time;
		while (time >= this.nextFrameTimestamp)
		{
			if (this.resimulateFromFrame >= 0)
			{
				this.HandleRollback(this.resimulateFromFrame, this.currentState.frame);
				this.resimulateFromFrame = -1;
			}
			this.Tick();
			this.nextFrameTimestamp += (double)this.frameDuration;
			if (Math.Abs(this.nextFrameTimestamp - time) > 10.0)
			{
				return;
			}
		}
	}

	public void Rewind()
	{
		this.HandleRollback(this.currentState.frame - 1, this.currentState.frame - 1);
		this.simulator.Display(this.currentState.gameState);
	}

	public void Tick()
	{
		int num = this.currentState.frame + 1;
		ArcadeMachineJoystick[] array = this.sticks;
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Tick(num);
		}
		this.NextFrame(true);
		this.simulator.Display(this.currentState.gameState);
	}

	private void NextFrame(bool withAudio = true)
	{
		int num = this.currentState.frame + 1;
		this.PopulateInputs(this.buttonsArray, this.buttonsArrayLastFrame, num);
		this.simulator.Tick(ref this.currentState.gameState, this.buttonsArray, this.buttonsArrayLastFrame, num, withAudio);
		this.currentState.frame = num;
		if (this.currentState.frame == this.nextAnchorStateFrame)
		{
			if (this.anchorStates.Count == this.anchorStateMaxCount)
			{
				this.anchorStates.RemoveAt(0);
			}
			this.anchorStates.Add(this.currentState);
			this.nextAnchorStateFrame += this.anchorStateFrameInterval;
		}
	}

	private void HandleRollback(int fromFrame, int toFrame)
	{
		fromFrame = Math.Max(fromFrame, this.finalizedFrame + 1);
		RollbackGameEngine<T>.GameStateAtFrame gameStateAtFrame = this.currentState;
		int num = this.anchorStates.Count - 1;
		int i = 0;
		while (i < this.anchorStates.Count)
		{
			RollbackGameEngine<T>.GameStateAtFrame gameStateAtFrame2 = this.anchorStates[i];
			if (gameStateAtFrame2.frame == fromFrame - 1)
			{
				gameStateAtFrame = gameStateAtFrame2;
				num = i;
				break;
			}
			if (gameStateAtFrame2.frame >= fromFrame)
			{
				if (i == 0)
				{
					gameStateAtFrame = gameStateAtFrame2;
					num = i;
					break;
				}
				gameStateAtFrame = this.anchorStates[i - 1];
				num = i - 1;
				break;
			}
			else
			{
				gameStateAtFrame = gameStateAtFrame2;
				num = i;
				i++;
			}
		}
		this.anchorStates.RemoveRange(num + 1, this.anchorStates.Count - (num + 1));
		this.nextAnchorStateFrame = this.anchorStates[num].frame + this.anchorStateFrameInterval;
		this.currentState = gameStateAtFrame;
		while (this.currentState.frame < toFrame)
		{
			this.NextFrame(false);
		}
	}

	private void PopulateInputs(ArcadeButtons[] buttonsArray, int frame)
	{
		for (int i = 0; i < buttonsArray.Length; i++)
		{
			buttonsArray[i] = this.sticks[i].GetInputState(frame);
		}
	}

	private void PopulateInputs(ArcadeButtons[] buttonsArray, ArcadeButtons[] buttonsArrayLastFrame, int frame)
	{
		for (int i = 0; i < buttonsArray.Length; i++)
		{
			this.sticks[i].GetInputStates(frame, out buttonsArray[i], out buttonsArrayLastFrame[i]);
		}
	}

	private IArcadeSimulator<T> simulator;

	private int resimulateFromFrame;

	private int nextAnchorStateFrame;

	private int anchorStateFrameInterval;

	private int anchorStateMaxCount;

	private List<RollbackGameEngine<T>.GameStateAtFrame> anchorStates;

	private RollbackGameEngine<T>.GameStateAtFrame currentState;

	private int settleFrames;

	private int finalizedFrame = -1;

	private double nextFrameTimestamp;

	public float frameDuration;

	private ArcadeMachineJoystick[] sticks;

	private ArcadeButtons[] buttonsArray;

	private ArcadeButtons[] buttonsArrayLastFrame;

	private struct GameStateAtFrame
	{
		public T gameState;

		public int frame;
	}
}
