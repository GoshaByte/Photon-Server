using System;
using System.Text;

namespace GorillaExtensions
{
	public static class StringExtensions
	{
		public static string UnicodeStrikethrough(this string str)
		{
			StringBuilder stringBuilder = new StringBuilder();
			foreach (char c in str)
			{
				stringBuilder.Append(c).Append('\u0336');
			}
			return stringBuilder.ToString();
		}
	}
}
