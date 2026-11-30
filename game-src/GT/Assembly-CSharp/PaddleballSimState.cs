using System;
using UnityEngine;

public struct PaddleballSimState
{
	public object[] Serialize()
	{
		PaddleballSimState.serializedSpace[0] = (short)this.P0Y;
		PaddleballSimState.serializedSpace[1] = (short)this.P1Y;
		PaddleballSimState.serializedSpace[2] = (short)this.P2Y;
		PaddleballSimState.serializedSpace[3] = (short)this.P3Y;
		PaddleballSimState.serializedSpace[4] = (short)this.BallPos.x;
		PaddleballSimState.serializedSpace[5] = (short)this.BallPos.y;
		PaddleballSimState.serializedSpace[6] = (byte)(this.ScoreL * 12 + this.ScoreR);
		PaddleballSimState.serializedSpace[7] = (short)this.BallTrajectory.x;
		PaddleballSimState.serializedSpace[8] = (short)this.BallTrajectory.y;
		PaddleballSimState.serializedSpace[9] = this.BallSpeed;
		PaddleballSimState.serializedSpace[10] = (byte)this.ActivePaddles;
		PaddleballSimState.serializedSpace[11] = this.GameActive;
		return PaddleballSimState.serializedSpace;
	}

	public bool Deserialize(object[] data)
	{
		if (data.Length == 12)
		{
			object obj = data[0];
			if (obj is short)
			{
				short num = (short)obj;
				obj = data[1];
				if (obj is short)
				{
					short num2 = (short)obj;
					obj = data[2];
					if (obj is short)
					{
						short num3 = (short)obj;
						obj = data[3];
						if (obj is short)
						{
							short num4 = (short)obj;
							obj = data[4];
							if (obj is short)
							{
								short num5 = (short)obj;
								obj = data[5];
								if (obj is short)
								{
									short num6 = (short)obj;
									obj = data[6];
									if (obj is byte)
									{
										byte b = (byte)obj;
										obj = data[7];
										if (obj is short)
										{
											short num7 = (short)obj;
											obj = data[8];
											if (obj is short)
											{
												short num8 = (short)obj;
												obj = data[9];
												if (obj is int)
												{
													int num9 = (int)obj;
													obj = data[10];
													if (obj is byte)
													{
														byte b2 = (byte)obj;
														obj = data[11];
														if (obj is bool)
														{
															bool flag = (bool)obj;
															this.P0Y = (int)num;
															this.P1Y = (int)num2;
															this.P2Y = (int)num3;
															this.P3Y = (int)num4;
															this.BallPos.x = (int)num5;
															this.BallPos.y = (int)num6;
															this.ScoreL = (int)(b / 12);
															this.ScoreR = (int)(b % 12);
															this.BallTrajectory.x = (int)num7;
															this.BallTrajectory.y = (int)num8;
															this.BallSpeed = num9;
															this.ActivePaddles = (int)b2;
															this.GameActive = flag;
															return true;
														}
													}
												}
											}
										}
									}
								}
							}
						}
					}
				}
			}
		}
		return false;
	}

	public int P0Y;

	public int P1Y;

	public int P2Y;

	public int P3Y;

	public Vector2Int BallPos;

	public int ScoreL;

	public int ScoreR;

	public Vector2Int BallTrajectory;

	public int BallSpeed;

	public bool GameActive;

	public int ActivePaddles;

	private static object[] serializedSpace = new object[12];
}
