using System;

internal interface IArcadeSimulator<T> : IArcadeSimulator
{
	void Tick(ref T gameState, ArcadeButtons[] playerInputs, ArcadeButtons[] playerInputsLastFrame, int frame, bool withAudio = false);

	void Display(T gameState);
}
