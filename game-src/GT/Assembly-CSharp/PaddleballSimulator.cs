using System;
using GorillaExtensions;
using Photon.Pun;
using TMPro;
using UnityEngine;

public class PaddleballSimulator : MonoBehaviour, IArcadeSimulator<PaddleballSimState>, IArcadeSimulator
{
	public int currentFrame
	{
		get
		{
			return this.rollbackEngine.currentFrame;
		}
	}

	private void Start()
	{
		this.rollbackEngine = new RollbackGameEngine<PaddleballSimState>(this, this.sticks, 30, 0.5f, 6f, 1.5f);
		this.paddleX = new int[]
		{
			(int)(this.paddleVisuals[0].transform.localPosition.x / this.visualScale),
			(int)(this.paddleVisuals[1].transform.localPosition.x / this.visualScale),
			(int)(this.paddleVisuals[2].transform.localPosition.x / this.visualScale),
			(int)(this.paddleVisuals[3].transform.localPosition.x / this.visualScale)
		};
		this.tableSizeBall = this.tableHalfSize - this.ballHalfSize;
		this.tableSizePaddle = this.tableHalfSize - this.paddleHalfSize;
		this.ballPaddleCollisionSize = this.ballHalfSize + this.paddleHalfSize;
		this.StartGame();
	}

	private void Update()
	{
		if (!PhotonNetwork.InRoom)
		{
			this.ShowTitleOnly();
			return;
		}
		this.rollbackEngine.Update();
	}

	private void ShowTitleOnly()
	{
		PaddleballSimulator.SetVisible(this.titleVisual, true);
		PaddleballSimulator.SetVisible(this.ballVisual, false);
		PaddleballSimulator.SetVisible((this.scoreVisual != null) ? this.scoreVisual.gameObject : null, false);
		for (int i = 0; i < this.paddleVisuals.Length; i++)
		{
			PaddleballSimulator.SetVisible(this.paddleVisuals[i], false);
		}
	}

	public void Display(PaddleballSimState gameState)
	{
		PaddleballSimulator.SetVisible(this.titleVisual, !gameState.GameActive);
		PaddleballSimulator.SetVisible(this.ballVisual, gameState.GameActive);
		PaddleballSimulator.SetVisible(this.scoreVisual.gameObject, true);
		for (int i = 0; i < this.paddleVisuals.Length; i++)
		{
			PaddleballSimulator.SetVisible(this.paddleVisuals[i], gameState.GameActive && PaddleballSimulator.IsPaddleActive(in gameState, i));
		}
		this.ballVisual.transform.localPosition = new Vector3((float)gameState.BallPos.x * this.visualScale, (float)gameState.BallPos.y * this.visualScale, this.ballVisual.transform.localPosition.z);
		this.paddleVisuals[0].transform.localPosition = this.paddleVisuals[0].transform.localPosition.WithY((float)gameState.P0Y * this.visualScale);
		this.paddleVisuals[1].transform.localPosition = this.paddleVisuals[1].transform.localPosition.WithY((float)gameState.P1Y * this.visualScale);
		this.paddleVisuals[2].transform.localPosition = this.paddleVisuals[2].transform.localPosition.WithY((float)gameState.P2Y * this.visualScale);
		this.paddleVisuals[3].transform.localPosition = this.paddleVisuals[3].transform.localPosition.WithY((float)gameState.P3Y * this.visualScale);
		if (gameState.ScoreL != this.lastDisplayedScoreL || gameState.ScoreR != this.lastDisplayedScoreR)
		{
			this.scoreVisual.text = string.Format("<color=#00FF00>{0}</color> <color=#C000FF>{1}</color>", gameState.ScoreL, gameState.ScoreR);
			this.lastDisplayedScoreL = gameState.ScoreL;
			this.lastDisplayedScoreR = gameState.ScoreR;
		}
	}

	private static void SetVisible(GameObject obj, bool visible)
	{
		if (obj != null && obj.activeSelf != visible)
		{
			obj.SetActive(visible);
		}
	}

	private static bool IsPaddleActive(in PaddleballSimState gameState, int player)
	{
		return (gameState.ActivePaddles & (1 << player)) != 0;
	}

	public void StartGame()
	{
		this.rollbackEngine.StartGame(new PaddleballSimState
		{
			GameActive = false,
			BallSpeed = this.initialBallSpeed
		});
	}

	private void StartMatch(ref PaddleballSimState gameState, int frame)
	{
		gameState.GameActive = true;
		gameState.ScoreL = 0;
		gameState.ScoreR = 0;
		gameState.BallPos = Vector2Int.zero;
		gameState.BallSpeed = this.initialBallSpeed;
		gameState.BallTrajectory = new Vector2Int(((frame & 1) == 0) ? 75 : (-75), frame * 31 % 51 - 25);
	}

	public void JoinGameInProgress(double anchorFrameTimestamp, int anchorFrame, object[] anchorFrameData)
	{
		PaddleballSimState paddleballSimState = default(PaddleballSimState);
		if (paddleballSimState.Deserialize(anchorFrameData))
		{
			this.rollbackEngine.JoinGameInProgress(anchorFrameTimestamp, anchorFrame, paddleballSimState);
		}
	}

	public void FinalizeJoinGameData(out double anchorFrameTimestamp, out int anchorFrame, out object[] anchorFrameData)
	{
		PaddleballSimState paddleballSimState;
		this.rollbackEngine.FinalizeJoinGameData(out anchorFrameTimestamp, out anchorFrame, out paddleballSimState);
		anchorFrameData = paddleballSimState.Serialize();
	}

	public void Tick(ref PaddleballSimState gameState, ArcadeButtons[] playerInputs, ArcadeButtons[] playerInputsLastFrame, int frame, bool withAudio = false)
	{
		bool flag = false;
		gameState.ActivePaddles = 0;
		for (int i = 0; i < playerInputs.Length; i++)
		{
			if (playerInputs[i].HasFlag(ArcadeButtons.GRAB))
			{
				gameState.ActivePaddles |= 1 << i;
				if (!playerInputsLastFrame[i].HasFlag(ArcadeButtons.GRAB))
				{
					flag = true;
				}
			}
		}
		if (!gameState.GameActive)
		{
			if (!flag)
			{
				return;
			}
			this.StartMatch(ref gameState, frame);
		}
		Vector2Int ballPos = gameState.BallPos;
		Vector2Int ballTrajectory = gameState.BallTrajectory;
		Vector2Int vector2Int = new Vector2Int(gameState.BallTrajectory.x * gameState.BallSpeed / 100, gameState.BallTrajectory.y * gameState.BallSpeed / 100);
		gameState.BallPos.x = gameState.BallPos.x + vector2Int.x;
		gameState.BallPos.y = gameState.BallPos.y + vector2Int.y;
		if (gameState.BallPos.y > this.tableSizeBall.y)
		{
			gameState.BallPos.y = this.tableSizeBall.y;
			gameState.BallTrajectory.y = -gameState.BallTrajectory.y;
			this.PlaySound(this.wallBounceSound, withAudio);
		}
		if (gameState.BallPos.y < -this.tableSizeBall.y)
		{
			gameState.BallPos.y = -this.tableSizeBall.y;
			gameState.BallTrajectory.y = -gameState.BallTrajectory.y;
			this.PlaySound(this.wallBounceSound, withAudio);
		}
		if (gameState.BallPos.x > this.tableSizeBall.x)
		{
			gameState.BallPos.x = this.tableSizeBall.x;
			gameState.BallTrajectory.x = -gameState.BallTrajectory.x;
			gameState.ScoreL++;
			if (gameState.ScoreL >= this.MaxScore)
			{
				gameState.GameActive = false;
				this.PlaySound(this.winGameSound, withAudio);
				return;
			}
			this.PlaySound(this.scoreSound, withAudio);
			gameState.BallSpeed = this.initialBallSpeed + this.ballSpeedBoost * Mathf.Min(gameState.ScoreL, gameState.ScoreR);
		}
		if (gameState.BallPos.x < -this.tableSizeBall.x)
		{
			gameState.BallPos.x = -this.tableSizeBall.x;
			gameState.BallTrajectory.x = -gameState.BallTrajectory.x;
			gameState.ScoreR++;
			if (gameState.ScoreR >= this.MaxScore)
			{
				gameState.GameActive = false;
				this.PlaySound(this.winGameSound, withAudio);
				return;
			}
			this.PlaySound(this.scoreSound, withAudio);
			gameState.BallSpeed = this.initialBallSpeed + this.ballSpeedBoost * Mathf.Min(gameState.ScoreL, gameState.ScoreR);
		}
		for (int j = 0; j < playerInputs.Length; j++)
		{
			ArcadeButtons arcadeButtons = playerInputs[j];
			int num;
			switch (j)
			{
			case 0:
				num = gameState.P0Y;
				break;
			case 1:
				num = gameState.P1Y;
				break;
			case 2:
				num = gameState.P2Y;
				break;
			case 3:
				num = gameState.P3Y;
				break;
			default:
				num = 0;
				break;
			}
			int num2 = num;
			if (arcadeButtons.HasFlag(ArcadeButtons.UP))
			{
				num2 += this.paddleSpeed;
			}
			else if (arcadeButtons.HasFlag(ArcadeButtons.DOWN))
			{
				num2 -= this.paddleSpeed;
			}
			num2 = Mathf.Clamp(num2, -this.tableSizePaddle.y, this.tableSizePaddle.y);
			switch (j)
			{
			case 0:
				gameState.P0Y = num2;
				break;
			case 1:
				gameState.P1Y = num2;
				break;
			case 2:
				gameState.P2Y = num2;
				break;
			case 3:
				gameState.P3Y = num2;
				break;
			}
			if (PaddleballSimulator.IsPaddleActive(in gameState, j) && Mathf.Abs(gameState.BallPos.x - this.paddleX[j]) < this.ballPaddleCollisionSize.x && Mathf.Abs(gameState.BallPos.y - num2) < this.ballPaddleCollisionSize.y)
			{
				gameState.BallTrajectory.y = Mathf.Clamp((gameState.BallPos.y - num2) / this.ballDeflectDivisor, -this.ballDeflectMax, this.ballDeflectMax);
				gameState.BallTrajectory.x = Mathf.RoundToInt(Mathf.Sqrt((float)(10000 - gameState.BallTrajectory.y * gameState.BallTrajectory.y)));
				gameState.BallTrajectory.x = 100 - (100 - gameState.BallTrajectory.x) / 2;
				if (j > 1)
				{
					gameState.BallTrajectory.x = -gameState.BallTrajectory.x;
				}
				if (ballTrajectory.x > 0 != gameState.BallTrajectory.x > 0)
				{
					this.PlaySound(this.paddleBounceSound, withAudio);
					gameState.BallSpeed += this.ballSpeedBoost;
				}
				else if (gameState.BallPos.x < this.paddleX[j] != ballPos.x < this.paddleX[j])
				{
					gameState.BallSpeed += this.ballSpeedBoost;
				}
			}
		}
	}

	private void PlaySound(AudioClip clip, bool withAudio)
	{
		if (!withAudio)
		{
			return;
		}
		this.audioSource.PlayOneShot(clip);
	}

	[SerializeField]
	private GameObject[] paddleVisuals;

	[SerializeField]
	private GameObject ballVisual;

	[SerializeField]
	private GameObject titleVisual;

	[SerializeField]
	private TextMeshPro scoreVisual;

	[SerializeField]
	private int paddleSpeed = 17;

	[SerializeField]
	private int initialBallSpeed = 2;

	[SerializeField]
	private int ballSpeedBoost = 1;

	[SerializeField]
	private int ballDeflectDivisor = 16;

	[SerializeField]
	private int ballDeflectMax = 16;

	[SerializeField]
	private int MaxScore = 10;

	[SerializeField]
	private Vector2Int tableHalfSize;

	[SerializeField]
	private Vector2Int ballHalfSize;

	[SerializeField]
	private Vector2Int paddleHalfSize;

	private Vector2Int tableSizeBall;

	private Vector2Int tableSizePaddle;

	private Vector2Int ballPaddleCollisionSize;

	[SerializeField]
	private AudioSource audioSource;

	[SerializeField]
	private AudioClip wallBounceSound;

	[SerializeField]
	private AudioClip paddleBounceSound;

	[SerializeField]
	private AudioClip scoreSound;

	[SerializeField]
	private AudioClip winGameSound;

	private RollbackGameEngine<PaddleballSimState> rollbackEngine;

	[SerializeField]
	private ArcadeMachineJoystick[] sticks;

	private int[] paddleX;

	[SerializeField]
	private float visualScale = 0.0004f;

	private int lastDisplayedScoreL = -1;

	private int lastDisplayedScoreR = -1;
}
