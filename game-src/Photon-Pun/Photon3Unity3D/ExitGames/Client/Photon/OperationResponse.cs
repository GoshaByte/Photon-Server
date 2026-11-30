using System;

namespace ExitGames.Client.Photon
{
	public class OperationResponse
	{
		public object this[byte parameterCode]
		{
			get
			{
				object obj;
				this.Parameters.TryGetValue(parameterCode, out obj);
				return obj;
			}
			set
			{
				this.Parameters.Add(parameterCode, value);
			}
		}

		public override string ToString()
		{
			return string.Format("OperationResponse {0}: ReturnCode: {1}.", this.OperationCode, this.ReturnCode);
		}

		public string ToStringFull()
		{
			return string.Format("OperationResponse {0}: ReturnCode: {1} ({3}). Parameters: {2}", new object[]
			{
				this.OperationCode,
				this.ReturnCode,
				SupportClass.DictionaryToString(this.Parameters, true),
				this.DebugMessage
			});
		}

		public byte OperationCode;

		public short ReturnCode;

		public string DebugMessage;

		public ParameterDictionary Parameters;
	}
}
