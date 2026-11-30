using System;

internal interface IArcadeSimulator
{
	void FinalizeJoinGameData(out double anchorFrameTimestamp, out int anchorFrame, out object[] stateData);

	void JoinGameInProgress(double anchorFrameTimestamp, int anchorFrame, object[] stateData);

	void StartGame();

	int currentFrame { get; }
}
