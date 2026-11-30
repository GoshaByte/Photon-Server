using System;

namespace ExitGames.Client.Photon.StructWrapping
{
	public class StructWrapperPool
	{
		public static WrappedType GetWrappedType(Type type)
		{
			bool flag = type == typeof(bool);
			WrappedType wrappedType;
			if (flag)
			{
				wrappedType = WrappedType.Bool;
			}
			else
			{
				bool flag2 = type == typeof(byte);
				if (flag2)
				{
					wrappedType = WrappedType.Byte;
				}
				else
				{
					bool flag3 = type == typeof(short);
					if (flag3)
					{
						wrappedType = WrappedType.Int16;
					}
					else
					{
						bool flag4 = type == typeof(int);
						if (flag4)
						{
							wrappedType = WrappedType.Int32;
						}
						else
						{
							bool flag5 = type == typeof(long);
							if (flag5)
							{
								wrappedType = WrappedType.Int64;
							}
							else
							{
								bool flag6 = type == typeof(float);
								if (flag6)
								{
									wrappedType = WrappedType.Single;
								}
								else
								{
									bool flag7 = type == typeof(double);
									if (flag7)
									{
										wrappedType = WrappedType.Double;
									}
									else
									{
										wrappedType = WrappedType.Unknown;
									}
								}
							}
						}
					}
				}
			}
			return wrappedType;
		}
	}
}
