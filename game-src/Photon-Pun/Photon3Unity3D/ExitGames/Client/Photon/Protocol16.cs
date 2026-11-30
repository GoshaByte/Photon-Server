using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using ExitGames.Client.Photon.StructWrapping;

namespace ExitGames.Client.Photon
{
	public class Protocol16 : IProtocol
	{
		public override string ProtocolType
		{
			get
			{
				return "GpBinaryV16";
			}
		}

		public override byte[] VersionBytes
		{
			get
			{
				return this.versionBytes;
			}
		}

		private bool SerializeCustom(StreamBuffer dout, object serObject)
		{
			StructWrapper structWrapper = serObject as StructWrapper;
			bool flag = structWrapper == null;
			Type type;
			if (flag)
			{
				type = serObject.GetType();
			}
			else
			{
				type = structWrapper.ttype;
			}
			CustomType customType;
			bool flag2 = Protocol.TypeDict.TryGetValue(type, out customType);
			bool flag4;
			if (flag2)
			{
				bool flag3 = customType.SerializeStreamFunction == null;
				if (flag3)
				{
					byte[] array = customType.SerializeFunction(serObject);
					dout.WriteByte(99);
					dout.WriteByte(customType.Code);
					this.SerializeLengthAsShort(dout, array.Length, "Custom Type " + customType.Code.ToString());
					dout.Write(array, 0, array.Length);
					flag4 = true;
				}
				else
				{
					dout.WriteByte(99);
					dout.WriteByte(customType.Code);
					int position = dout.Position;
					dout.Position += 2;
					short num = customType.SerializeStreamFunction(dout, serObject);
					long num2 = (long)dout.Position;
					dout.Position = position;
					this.SerializeLengthAsShort(dout, (int)num, "Custom Type " + customType.Code.ToString());
					dout.Position += (int)num;
					bool flag5 = (long)dout.Position != num2;
					if (flag5)
					{
						throw new Exception(string.Concat(new string[]
						{
							"Serialization failed. Stream position corrupted. Should be ",
							num2.ToString(),
							" is now: ",
							dout.Position.ToString(),
							" serializedLength: ",
							num.ToString()
						}));
					}
					flag4 = true;
				}
			}
			else
			{
				flag4 = false;
			}
			return flag4;
		}

		private object DeserializeCustom(StreamBuffer din, byte customTypeCode, IProtocol.DeserializationFlags flags = IProtocol.DeserializationFlags.None)
		{
			short num = this.DeserializeShort(din);
			bool flag = num < 0;
			if (flag)
			{
				throw new InvalidDataException("DeserializeCustom read negative length value: " + num.ToString() + " before position: " + din.Position.ToString());
			}
			CustomType customType;
			bool flag2 = (int)num <= din.Available && Protocol.CodeDict.TryGetValue(customTypeCode, out customType);
			object obj;
			if (flag2)
			{
				bool flag3 = customType.DeserializeStreamFunction == null;
				if (flag3)
				{
					byte[] array = new byte[(int)num];
					din.Read(array, 0, (int)num);
					obj = customType.DeserializeFunction(array);
				}
				else
				{
					int position = din.Position;
					object obj2 = customType.DeserializeStreamFunction(din, num);
					int num2 = din.Position - position;
					bool flag4 = num2 != (int)num;
					if (flag4)
					{
						din.Position = position + (int)num;
					}
					obj = obj2;
				}
			}
			else
			{
				int num3 = (int)(((int)num <= din.Available) ? num : ((short)din.Available));
				byte[] array2 = new byte[num3];
				din.Read(array2, 0, num3);
				obj = array2;
			}
			return obj;
		}

		private Type GetTypeOfCode(byte typeCode)
		{
			byte b = typeCode;
			byte b2 = b;
			if (b2 <= 42)
			{
				if (b2 == 0 || b2 == 42)
				{
					return typeof(object);
				}
			}
			else
			{
				if (b2 == 68)
				{
					return typeof(IDictionary);
				}
				switch (b2)
				{
				case 97:
					return typeof(string[]);
				case 98:
					return typeof(byte);
				case 99:
					return typeof(CustomType);
				case 100:
					return typeof(double);
				case 101:
					return typeof(EventData);
				case 102:
					return typeof(float);
				case 104:
					return typeof(Hashtable);
				case 105:
					return typeof(int);
				case 107:
					return typeof(short);
				case 108:
					return typeof(long);
				case 110:
					return typeof(int[]);
				case 111:
					return typeof(bool);
				case 112:
					return typeof(OperationResponse);
				case 113:
					return typeof(OperationRequest);
				case 115:
					return typeof(string);
				case 120:
					return typeof(byte[]);
				case 121:
					return typeof(Array);
				case 122:
					return typeof(object[]);
				}
			}
			Debug.WriteLine("missing type: " + typeCode.ToString());
			throw new Exception("deserialize(): " + typeCode.ToString());
		}

		private Protocol16.GpType GetCodeOfType(Type type)
		{
			TypeCode typeCode = Type.GetTypeCode(type);
			TypeCode typeCode2 = typeCode;
			TypeCode typeCode3 = typeCode2;
			switch (typeCode3)
			{
			case TypeCode.Boolean:
				return Protocol16.GpType.Boolean;
			case TypeCode.Char:
			case TypeCode.SByte:
			case TypeCode.UInt16:
			case TypeCode.UInt32:
			case TypeCode.UInt64:
				break;
			case TypeCode.Byte:
				return Protocol16.GpType.Byte;
			case TypeCode.Int16:
				return Protocol16.GpType.Short;
			case TypeCode.Int32:
				return Protocol16.GpType.Integer;
			case TypeCode.Int64:
				return Protocol16.GpType.Long;
			case TypeCode.Single:
				return Protocol16.GpType.Float;
			case TypeCode.Double:
				return Protocol16.GpType.Double;
			default:
				if (typeCode3 == TypeCode.String)
				{
					return Protocol16.GpType.String;
				}
				break;
			}
			bool isArray = type.IsArray;
			Protocol16.GpType gpType;
			if (isArray)
			{
				bool flag = type == typeof(byte[]);
				if (flag)
				{
					gpType = Protocol16.GpType.ByteArray;
				}
				else
				{
					gpType = Protocol16.GpType.Array;
				}
			}
			else
			{
				bool flag2 = type == typeof(Hashtable);
				if (flag2)
				{
					gpType = Protocol16.GpType.Hashtable;
				}
				else
				{
					bool flag3 = type == typeof(List<object>);
					if (flag3)
					{
						gpType = Protocol16.GpType.ObjectArray;
					}
					else
					{
						bool flag4 = type.IsGenericType && typeof(Dictionary<, >) == type.GetGenericTypeDefinition();
						if (flag4)
						{
							gpType = Protocol16.GpType.Dictionary;
						}
						else
						{
							bool flag5 = type == typeof(EventData);
							if (flag5)
							{
								gpType = Protocol16.GpType.EventData;
							}
							else
							{
								bool flag6 = type == typeof(OperationRequest);
								if (flag6)
								{
									gpType = Protocol16.GpType.OperationRequest;
								}
								else
								{
									bool flag7 = type == typeof(OperationResponse);
									if (flag7)
									{
										gpType = Protocol16.GpType.OperationResponse;
									}
									else
									{
										gpType = Protocol16.GpType.Unknown;
									}
								}
							}
						}
					}
				}
			}
			return gpType;
		}

		private Array CreateArrayByType(byte arrayType, short length)
		{
			return Array.CreateInstance(this.GetTypeOfCode(arrayType), (int)length);
		}

		public void SerializeOperationRequest(StreamBuffer stream, OperationRequest operation, bool setType)
		{
			this.SerializeOperationRequest(stream, operation.OperationCode, operation.Parameters, setType);
		}

		[Obsolete("Use ParameterDictionary instead.")]
		public override void SerializeOperationRequest(StreamBuffer stream, byte operationCode, Dictionary<byte, object> parameters, bool setType)
		{
			if (setType)
			{
				stream.WriteByte(113);
			}
			stream.WriteByte(operationCode);
			this.SerializeParameterTable(stream, parameters);
		}

		public override void SerializeOperationRequest(StreamBuffer stream, byte operationCode, ParameterDictionary parameters, bool setType)
		{
			if (setType)
			{
				stream.WriteByte(113);
			}
			stream.WriteByte(operationCode);
			this.SerializeParameterTable(stream, parameters);
		}

		public override OperationRequest DeserializeOperationRequest(StreamBuffer din, IProtocol.DeserializationFlags flags)
		{
			OperationRequest operationRequest = new OperationRequest();
			operationRequest.OperationCode = this.DeserializeByte(din);
			operationRequest.Parameters = this.DeserializeParameterDictionary(din, operationRequest.Parameters, flags);
			return operationRequest;
		}

		public override void SerializeOperationResponse(StreamBuffer stream, OperationResponse serObject, bool setType)
		{
			if (setType)
			{
				stream.WriteByte(112);
			}
			stream.WriteByte(serObject.OperationCode);
			this.SerializeShort(stream, serObject.ReturnCode, false);
			bool flag = string.IsNullOrEmpty(serObject.DebugMessage);
			if (flag)
			{
				stream.WriteByte(42);
			}
			else
			{
				this.SerializeString(stream, serObject.DebugMessage, false);
			}
			this.SerializeParameterTable(stream, serObject.Parameters);
		}

		public override DisconnectMessage DeserializeDisconnectMessage(StreamBuffer stream)
		{
			return new DisconnectMessage
			{
				Code = this.DeserializeShort(stream),
				DebugMessage = (this.Deserialize(stream, this.DeserializeByte(stream), IProtocol.DeserializationFlags.None) as string),
				Parameters = this.DeserializeParameterTable(stream, null)
			};
		}

		public override OperationResponse DeserializeOperationResponse(StreamBuffer stream, IProtocol.DeserializationFlags flags = IProtocol.DeserializationFlags.None)
		{
			return new OperationResponse
			{
				OperationCode = this.DeserializeByte(stream),
				ReturnCode = this.DeserializeShort(stream),
				DebugMessage = (this.Deserialize(stream, this.DeserializeByte(stream), IProtocol.DeserializationFlags.None) as string),
				Parameters = this.DeserializeParameterDictionary(stream, null, IProtocol.DeserializationFlags.None)
			};
		}

		public override void SerializeEventData(StreamBuffer stream, EventData serObject, bool setType)
		{
			if (setType)
			{
				stream.WriteByte(101);
			}
			stream.WriteByte(serObject.Code);
			this.SerializeParameterTable(stream, serObject.Parameters);
		}

		public override EventData DeserializeEventData(StreamBuffer din, EventData target = null, IProtocol.DeserializationFlags flags = IProtocol.DeserializationFlags.None)
		{
			bool flag = target != null;
			EventData eventData;
			if (flag)
			{
				target.Reset();
				eventData = target;
			}
			else
			{
				eventData = new EventData();
			}
			eventData.Code = this.DeserializeByte(din);
			this.DeserializeParameterDictionary(din, eventData.Parameters, IProtocol.DeserializationFlags.None);
			return eventData;
		}

		[Obsolete("Use ParameterDictionary instead of Dictionary<byte, object>.")]
		private void SerializeParameterTable(StreamBuffer stream, Dictionary<byte, object> parameters)
		{
			bool flag = parameters == null || parameters.Count == 0;
			if (flag)
			{
				this.SerializeShort(stream, 0, false);
			}
			else
			{
				this.SerializeLengthAsShort(stream, parameters.Count, "ParameterTable");
				foreach (KeyValuePair<byte, object> keyValuePair in parameters)
				{
					stream.WriteByte(keyValuePair.Key);
					this.Serialize(stream, keyValuePair.Value, true);
				}
			}
		}

		private void SerializeParameterTable(StreamBuffer stream, ParameterDictionary parameters)
		{
			bool flag = parameters == null || parameters.Count == 0;
			if (flag)
			{
				this.SerializeShort(stream, 0, false);
			}
			else
			{
				this.SerializeLengthAsShort(stream, parameters.Count, "Array");
				foreach (KeyValuePair<byte, object> keyValuePair in parameters)
				{
					stream.WriteByte(keyValuePair.Key);
					this.Serialize(stream, keyValuePair.Value, true);
				}
			}
		}

		private Dictionary<byte, object> DeserializeParameterTable(StreamBuffer stream, Dictionary<byte, object> target = null)
		{
			short num = this.DeserializeShort(stream);
			Dictionary<byte, object> dictionary = ((target != null) ? target : new Dictionary<byte, object>((int)num));
			for (int i = 0; i < (int)num; i++)
			{
				byte b = stream.ReadByte();
				object obj = this.Deserialize(stream, stream.ReadByte(), IProtocol.DeserializationFlags.None);
				dictionary[b] = obj;
			}
			return dictionary;
		}

		private ParameterDictionary DeserializeParameterDictionary(StreamBuffer stream, ParameterDictionary target = null, IProtocol.DeserializationFlags flags = IProtocol.DeserializationFlags.None)
		{
			short num = this.DeserializeShort(stream);
			ParameterDictionary parameterDictionary = ((target != null) ? target : new ParameterDictionary((int)num));
			for (int i = 0; i < (int)num; i++)
			{
				byte b = stream.ReadByte();
				object obj = this.Deserialize(stream, stream.ReadByte(), flags);
				parameterDictionary.Add(b, obj);
			}
			return parameterDictionary;
		}

		public override void Serialize(StreamBuffer dout, object serObject, bool setType)
		{
			bool flag = serObject == null;
			if (flag)
			{
				if (setType)
				{
					dout.WriteByte(42);
				}
			}
			else
			{
				StructWrapper structWrapper = serObject as StructWrapper;
				bool flag2 = structWrapper == null;
				Type type;
				if (flag2)
				{
					type = serObject.GetType();
				}
				else
				{
					type = structWrapper.ttype;
				}
				Protocol16.GpType codeOfType = this.GetCodeOfType(type);
				Protocol16.GpType gpType = codeOfType;
				Protocol16.GpType gpType2 = gpType;
				if (gpType2 != Protocol16.GpType.Dictionary)
				{
					switch (gpType2)
					{
					case Protocol16.GpType.Byte:
						this.SerializeByte(dout, serObject.Get<byte>(), setType);
						return;
					case Protocol16.GpType.Double:
						this.SerializeDouble(dout, serObject.Get<double>(), setType);
						return;
					case Protocol16.GpType.EventData:
						this.SerializeEventData(dout, (EventData)serObject, setType);
						return;
					case Protocol16.GpType.Float:
						this.SerializeFloat(dout, serObject.Get<float>(), setType);
						return;
					case Protocol16.GpType.Hashtable:
						this.SerializeHashTable(dout, (Hashtable)serObject, setType);
						return;
					case Protocol16.GpType.Integer:
						this.SerializeInteger(dout, serObject.Get<int>(), setType);
						return;
					case Protocol16.GpType.Short:
						this.SerializeShort(dout, serObject.Get<short>(), setType);
						return;
					case Protocol16.GpType.Long:
						this.SerializeLong(dout, serObject.Get<long>(), setType);
						return;
					case Protocol16.GpType.Boolean:
						this.SerializeBoolean(dout, serObject.Get<bool>(), setType);
						return;
					case Protocol16.GpType.OperationResponse:
						this.SerializeOperationResponse(dout, (OperationResponse)serObject, setType);
						return;
					case Protocol16.GpType.OperationRequest:
						this.SerializeOperationRequest(dout, (OperationRequest)serObject, setType);
						return;
					case Protocol16.GpType.String:
						this.SerializeString(dout, (string)serObject, setType);
						return;
					case Protocol16.GpType.ByteArray:
						this.SerializeByteArray(dout, (byte[])serObject, setType);
						return;
					case Protocol16.GpType.Array:
					{
						bool flag3 = serObject is int[];
						if (flag3)
						{
							this.SerializeIntArrayOptimized(dout, (int[])serObject, setType);
						}
						else
						{
							bool flag4 = type.GetElementType() == typeof(object);
							if (flag4)
							{
								this.SerializeObjectArray(dout, serObject as object[], setType);
							}
							else
							{
								this.SerializeArray(dout, (Array)serObject, setType);
							}
						}
						return;
					}
					case Protocol16.GpType.ObjectArray:
						this.SerializeObjectArray(dout, (IList)serObject, setType);
						return;
					}
					bool flag5 = serObject is ArraySegment<byte>;
					if (flag5)
					{
						ArraySegment<byte> arraySegment = (ArraySegment<byte>)serObject;
						this.SerializeByteArraySegment(dout, arraySegment.Array, arraySegment.Offset, arraySegment.Count, setType);
					}
					else
					{
						bool flag6 = !this.SerializeCustom(dout, serObject);
						if (flag6)
						{
							bool flag7 = serObject is StructWrapper;
							if (flag7)
							{
								throw new Exception("cannot serialize(): StructWrapper<" + (serObject as StructWrapper).ttype.Name + ">");
							}
							string text = "cannot serialize(): ";
							Type type2 = type;
							throw new Exception(text + ((type2 != null) ? type2.ToString() : null));
						}
					}
				}
				else
				{
					this.SerializeDictionary(dout, (IDictionary)serObject, setType);
				}
			}
		}

		private void SerializeByte(StreamBuffer dout, byte serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(98);
			}
			dout.WriteByte(serObject);
		}

		private void SerializeBoolean(StreamBuffer dout, bool serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(111);
			}
			dout.WriteByte(serObject ? 1 : 0);
		}

		public override void SerializeShort(StreamBuffer dout, short serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(107);
			}
			byte[] array = this.memShort;
			lock (array)
			{
				byte[] array2 = this.memShort;
				array2[0] = (byte)(serObject >> 8);
				array2[1] = (byte)serObject;
				dout.Write(array2, 0, 2);
			}
		}

		public void SerializeLengthAsShort(StreamBuffer dout, int serObject, string type)
		{
			bool flag = serObject > 32767 || serObject < 0;
			if (flag)
			{
				throw new NotSupportedException(string.Format("Exceeding 32767 (short.MaxValue) entries are not supported. Failed writing {0}. Length: {1}", type, serObject));
			}
			byte[] array = this.memShort;
			lock (array)
			{
				byte[] array2 = this.memShort;
				array2[0] = (byte)(serObject >> 8);
				array2[1] = (byte)serObject;
				dout.Write(array2, 0, 2);
			}
		}

		private void SerializeInteger(StreamBuffer dout, int serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(105);
			}
			byte[] array = this.memInteger;
			lock (array)
			{
				byte[] array2 = this.memInteger;
				array2[0] = (byte)(serObject >> 24);
				array2[1] = (byte)(serObject >> 16);
				array2[2] = (byte)(serObject >> 8);
				array2[3] = (byte)serObject;
				dout.Write(array2, 0, 4);
			}
		}

		private void SerializeLong(StreamBuffer dout, long serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(108);
			}
			long[] array = this.memLongBlock;
			lock (array)
			{
				this.memLongBlock[0] = serObject;
				Buffer.BlockCopy(this.memLongBlock, 0, this.memLongBlockBytes, 0, 8);
				byte[] array2 = this.memLongBlockBytes;
				bool isLittleEndian = BitConverter.IsLittleEndian;
				if (isLittleEndian)
				{
					byte b = array2[0];
					byte b2 = array2[1];
					byte b3 = array2[2];
					byte b4 = array2[3];
					array2[0] = array2[7];
					array2[1] = array2[6];
					array2[2] = array2[5];
					array2[3] = array2[4];
					array2[4] = b4;
					array2[5] = b3;
					array2[6] = b2;
					array2[7] = b;
				}
				dout.Write(array2, 0, 8);
			}
		}

		private void SerializeFloat(StreamBuffer dout, float serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(102);
			}
			byte[] array = Protocol16.memFloatBlockBytes;
			lock (array)
			{
				Protocol16.memFloatBlock[0] = serObject;
				Buffer.BlockCopy(Protocol16.memFloatBlock, 0, Protocol16.memFloatBlockBytes, 0, 4);
				bool isLittleEndian = BitConverter.IsLittleEndian;
				if (isLittleEndian)
				{
					byte b = Protocol16.memFloatBlockBytes[0];
					byte b2 = Protocol16.memFloatBlockBytes[1];
					Protocol16.memFloatBlockBytes[0] = Protocol16.memFloatBlockBytes[3];
					Protocol16.memFloatBlockBytes[1] = Protocol16.memFloatBlockBytes[2];
					Protocol16.memFloatBlockBytes[2] = b2;
					Protocol16.memFloatBlockBytes[3] = b;
				}
				dout.Write(Protocol16.memFloatBlockBytes, 0, 4);
			}
		}

		private void SerializeDouble(StreamBuffer dout, double serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(100);
			}
			byte[] array = this.memDoubleBlockBytes;
			lock (array)
			{
				this.memDoubleBlock[0] = serObject;
				Buffer.BlockCopy(this.memDoubleBlock, 0, this.memDoubleBlockBytes, 0, 8);
				byte[] array2 = this.memDoubleBlockBytes;
				bool isLittleEndian = BitConverter.IsLittleEndian;
				if (isLittleEndian)
				{
					byte b = array2[0];
					byte b2 = array2[1];
					byte b3 = array2[2];
					byte b4 = array2[3];
					array2[0] = array2[7];
					array2[1] = array2[6];
					array2[2] = array2[5];
					array2[3] = array2[4];
					array2[4] = b4;
					array2[5] = b3;
					array2[6] = b2;
					array2[7] = b;
				}
				dout.Write(array2, 0, 8);
			}
		}

		public override void SerializeString(StreamBuffer stream, string value, bool setType)
		{
			if (setType)
			{
				stream.WriteByte(115);
			}
			int byteCount = Encoding.UTF8.GetByteCount(value);
			bool flag = byteCount > 32767;
			if (flag)
			{
				throw new NotSupportedException("Strings that exceed a UTF8-encoded byte-length of 32767 (short.MaxValue) are not supported. Yours is: " + byteCount.ToString());
			}
			this.SerializeLengthAsShort(stream, byteCount, "String");
			int num = 0;
			byte[] bufferAndAdvance = stream.GetBufferAndAdvance(byteCount, out num);
			Encoding.UTF8.GetBytes(value, 0, value.Length, bufferAndAdvance, num);
		}

		private void SerializeArray(StreamBuffer dout, Array serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(121);
			}
			this.SerializeLengthAsShort(dout, serObject.Length, "Array");
			Type elementType = serObject.GetType().GetElementType();
			Protocol16.GpType codeOfType = this.GetCodeOfType(elementType);
			bool flag = codeOfType > Protocol16.GpType.Unknown;
			if (flag)
			{
				dout.WriteByte((byte)codeOfType);
				bool flag2 = codeOfType == Protocol16.GpType.Dictionary;
				if (flag2)
				{
					bool flag3;
					bool flag4;
					this.SerializeDictionaryHeader(dout, serObject, out flag3, out flag4);
					for (int i = 0; i < serObject.Length; i++)
					{
						object value = serObject.GetValue(i);
						this.SerializeDictionaryElements(dout, value, flag3, flag4);
					}
				}
				else
				{
					for (int j = 0; j < serObject.Length; j++)
					{
						object value2 = serObject.GetValue(j);
						this.Serialize(dout, value2, false);
					}
				}
			}
			else
			{
				CustomType customType;
				bool flag5 = Protocol.TypeDict.TryGetValue(elementType, out customType);
				if (!flag5)
				{
					string text = "cannot serialize array of type ";
					Type type = elementType;
					throw new NotSupportedException(text + ((type != null) ? type.ToString() : null));
				}
				dout.WriteByte(99);
				dout.WriteByte(customType.Code);
				for (int k = 0; k < serObject.Length; k++)
				{
					object value3 = serObject.GetValue(k);
					bool flag6 = customType.SerializeStreamFunction == null;
					if (flag6)
					{
						byte[] array = customType.SerializeFunction(value3);
						this.SerializeLengthAsShort(dout, array.Length, "Custom Type " + customType.Code.ToString());
						dout.Write(array, 0, array.Length);
					}
					else
					{
						int position = dout.Position;
						dout.Position += 2;
						short num = customType.SerializeStreamFunction(dout, value3);
						long num2 = (long)dout.Position;
						dout.Position = position;
						this.SerializeLengthAsShort(dout, (int)num, "Custom Type " + customType.Code.ToString());
						dout.Position += (int)num;
						bool flag7 = (long)dout.Position != num2;
						if (flag7)
						{
							throw new Exception(string.Concat(new string[]
							{
								"Serialization failed. Stream position corrupted. Should be ",
								num2.ToString(),
								" is now: ",
								dout.Position.ToString(),
								" serializedLength: ",
								num.ToString()
							}));
						}
					}
				}
			}
		}

		private void SerializeByteArray(StreamBuffer dout, byte[] serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(120);
			}
			this.SerializeInteger(dout, serObject.Length, false);
			dout.Write(serObject, 0, serObject.Length);
		}

		private void SerializeByteArraySegment(StreamBuffer dout, byte[] serObject, int offset, int count, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(120);
			}
			this.SerializeInteger(dout, count, false);
			dout.Write(serObject, offset, count);
		}

		private void SerializeIntArrayOptimized(StreamBuffer inWriter, int[] serObject, bool setType)
		{
			if (setType)
			{
				inWriter.WriteByte(121);
			}
			this.SerializeLengthAsShort(inWriter, serObject.Length, "int[]");
			inWriter.WriteByte(105);
			byte[] array = new byte[serObject.Length * 4];
			int num = 0;
			for (int i = 0; i < serObject.Length; i++)
			{
				array[num++] = (byte)(serObject[i] >> 24);
				array[num++] = (byte)(serObject[i] >> 16);
				array[num++] = (byte)(serObject[i] >> 8);
				array[num++] = (byte)serObject[i];
			}
			inWriter.Write(array, 0, array.Length);
		}

		private void SerializeStringArray(StreamBuffer dout, string[] serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(97);
			}
			this.SerializeLengthAsShort(dout, serObject.Length, "string[]");
			for (int i = 0; i < serObject.Length; i++)
			{
				this.SerializeString(dout, serObject[i], false);
			}
		}

		private void SerializeObjectArray(StreamBuffer dout, IList objects, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(122);
			}
			this.SerializeLengthAsShort(dout, objects.Count, "object[]");
			for (int i = 0; i < objects.Count; i++)
			{
				object obj = objects[i];
				this.Serialize(dout, obj, true);
			}
		}

		private void SerializeHashTable(StreamBuffer dout, Hashtable serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(104);
			}
			this.SerializeLengthAsShort(dout, serObject.Count, "Hashtable");
			Dictionary<object, object>.KeyCollection keys = serObject.Keys;
			foreach (object obj in keys)
			{
				this.Serialize(dout, obj, true);
				this.Serialize(dout, serObject[obj], true);
			}
		}

		private void SerializeDictionary(StreamBuffer dout, IDictionary serObject, bool setType)
		{
			if (setType)
			{
				dout.WriteByte(68);
			}
			bool flag;
			bool flag2;
			this.SerializeDictionaryHeader(dout, serObject, out flag, out flag2);
			this.SerializeDictionaryElements(dout, serObject, flag, flag2);
		}

		private void SerializeDictionaryHeader(StreamBuffer writer, Type dictType)
		{
			bool flag;
			bool flag2;
			this.SerializeDictionaryHeader(writer, dictType, out flag, out flag2);
		}

		private void SerializeDictionaryHeader(StreamBuffer writer, object dict, out bool setKeyType, out bool setValueType)
		{
			Type[] genericArguments = dict.GetType().GetGenericArguments();
			setKeyType = genericArguments[0] == typeof(object);
			setValueType = genericArguments[1] == typeof(object);
			bool flag = setKeyType;
			if (flag)
			{
				writer.WriteByte(0);
			}
			else
			{
				Protocol16.GpType codeOfType = this.GetCodeOfType(genericArguments[0]);
				bool flag2 = codeOfType == Protocol16.GpType.Unknown || codeOfType == Protocol16.GpType.Dictionary;
				if (flag2)
				{
					string text = "Unexpected - cannot serialize Dictionary with key type: ";
					Type type = genericArguments[0];
					throw new Exception(text + ((type != null) ? type.ToString() : null));
				}
				writer.WriteByte((byte)codeOfType);
			}
			bool flag3 = setValueType;
			if (flag3)
			{
				writer.WriteByte(0);
			}
			else
			{
				Protocol16.GpType codeOfType2 = this.GetCodeOfType(genericArguments[1]);
				bool flag4 = codeOfType2 == Protocol16.GpType.Unknown;
				if (flag4)
				{
					string text2 = "Unexpected - cannot serialize Dictionary with value type: ";
					Type type2 = genericArguments[1];
					throw new Exception(text2 + ((type2 != null) ? type2.ToString() : null));
				}
				writer.WriteByte((byte)codeOfType2);
				bool flag5 = codeOfType2 == Protocol16.GpType.Dictionary;
				if (flag5)
				{
					this.SerializeDictionaryHeader(writer, genericArguments[1]);
				}
			}
		}

		private void SerializeDictionaryElements(StreamBuffer writer, object dict, bool setKeyType, bool setValueType)
		{
			IDictionary dictionary = (IDictionary)dict;
			this.SerializeLengthAsShort(writer, dictionary.Count, "Dictionary elements");
			foreach (object obj in dictionary)
			{
				DictionaryEntry dictionaryEntry = (DictionaryEntry)obj;
				bool flag = !setValueType && dictionaryEntry.Value == null;
				if (flag)
				{
					throw new Exception("Can't serialize null in Dictionary with specific value-type.");
				}
				bool flag2 = !setKeyType && dictionaryEntry.Key == null;
				if (flag2)
				{
					throw new Exception("Can't serialize null in Dictionary with specific key-type.");
				}
				this.Serialize(writer, dictionaryEntry.Key, setKeyType);
				this.Serialize(writer, dictionaryEntry.Value, setValueType);
			}
		}

		public override object Deserialize(StreamBuffer din, byte type, IProtocol.DeserializationFlags flags = IProtocol.DeserializationFlags.None)
		{
			byte b = type;
			byte b2 = b;
			if (b2 <= 42)
			{
				if (b2 == 0 || b2 == 42)
				{
					return null;
				}
			}
			else
			{
				if (b2 == 68)
				{
					return this.DeserializeDictionary(din);
				}
				switch (b2)
				{
				case 97:
					return this.DeserializeStringArray(din);
				case 98:
					return this.DeserializeByte(din);
				case 99:
				{
					byte b3 = din.ReadByte();
					return this.DeserializeCustom(din, b3, IProtocol.DeserializationFlags.None);
				}
				case 100:
					return this.DeserializeDouble(din);
				case 101:
					return this.DeserializeEventData(din, null, IProtocol.DeserializationFlags.None);
				case 102:
					return this.DeserializeFloat(din);
				case 104:
					return this.DeserializeHashTable(din);
				case 105:
					return this.DeserializeInteger(din);
				case 107:
					return this.DeserializeShort(din);
				case 108:
					return this.DeserializeLong(din);
				case 110:
					return this.DeserializeIntArray(din, -1);
				case 111:
					return this.DeserializeBoolean(din);
				case 112:
					return this.DeserializeOperationResponse(din, flags);
				case 113:
					return this.DeserializeOperationRequest(din, flags);
				case 115:
					return this.DeserializeString(din);
				case 120:
					return this.DeserializeByteArray(din, -1);
				case 121:
					return this.DeserializeArray(din);
				case 122:
					return this.DeserializeObjectArray(din);
				}
			}
			throw new Exception(string.Concat(new string[]
			{
				"Deserialize(): ",
				type.ToString(),
				" pos: ",
				din.Position.ToString(),
				" bytes: ",
				din.Length.ToString(),
				". ",
				SupportClass.ByteArrayToString(din.GetBuffer(), -1)
			}));
		}

		public override byte DeserializeByte(StreamBuffer din)
		{
			return din.ReadByte();
		}

		private bool DeserializeBoolean(StreamBuffer din)
		{
			return din.ReadByte() > 0;
		}

		public override short DeserializeShort(StreamBuffer din)
		{
			byte[] array = this.memShort;
			short num;
			lock (array)
			{
				byte[] array2 = this.memShort;
				din.Read(array2, 0, 2);
				num = (short)(((int)array2[0] << 8) | (int)array2[1]);
			}
			return num;
		}

		private int DeserializeInteger(StreamBuffer din)
		{
			byte[] array = this.memInteger;
			int num;
			lock (array)
			{
				byte[] array2 = this.memInteger;
				din.Read(array2, 0, 4);
				num = ((int)array2[0] << 24) | ((int)array2[1] << 16) | ((int)array2[2] << 8) | (int)array2[3];
			}
			return num;
		}

		private long DeserializeLong(StreamBuffer din)
		{
			byte[] array = this.memLong;
			long num;
			lock (array)
			{
				byte[] array2 = this.memLong;
				din.Read(array2, 0, 8);
				bool isLittleEndian = BitConverter.IsLittleEndian;
				if (isLittleEndian)
				{
					num = (long)(((ulong)array2[0] << 56) | ((ulong)array2[1] << 48) | ((ulong)array2[2] << 40) | ((ulong)array2[3] << 32) | ((ulong)array2[4] << 24) | ((ulong)array2[5] << 16) | ((ulong)array2[6] << 8) | (ulong)array2[7]);
				}
				else
				{
					num = BitConverter.ToInt64(array2, 0);
				}
			}
			return num;
		}

		private float DeserializeFloat(StreamBuffer din)
		{
			byte[] array = this.memFloat;
			float num;
			lock (array)
			{
				byte[] array2 = this.memFloat;
				din.Read(array2, 0, 4);
				bool isLittleEndian = BitConverter.IsLittleEndian;
				if (isLittleEndian)
				{
					byte b = array2[0];
					byte b2 = array2[1];
					array2[0] = array2[3];
					array2[1] = array2[2];
					array2[2] = b2;
					array2[3] = b;
				}
				num = BitConverter.ToSingle(array2, 0);
			}
			return num;
		}

		private double DeserializeDouble(StreamBuffer din)
		{
			byte[] array = this.memDouble;
			double num;
			lock (array)
			{
				byte[] array2 = this.memDouble;
				din.Read(array2, 0, 8);
				bool isLittleEndian = BitConverter.IsLittleEndian;
				if (isLittleEndian)
				{
					byte b = array2[0];
					byte b2 = array2[1];
					byte b3 = array2[2];
					byte b4 = array2[3];
					array2[0] = array2[7];
					array2[1] = array2[6];
					array2[2] = array2[5];
					array2[3] = array2[4];
					array2[4] = b4;
					array2[5] = b3;
					array2[6] = b2;
					array2[7] = b;
				}
				num = BitConverter.ToDouble(array2, 0);
			}
			return num;
		}

		private string DeserializeString(StreamBuffer din)
		{
			short num = this.DeserializeShort(din);
			bool flag = num == 0;
			string text;
			if (flag)
			{
				text = string.Empty;
			}
			else
			{
				bool flag2 = num < 0;
				if (flag2)
				{
					throw new NotSupportedException("Received string type with unsupported length: " + num.ToString());
				}
				int num2 = 0;
				byte[] bufferAndAdvance = din.GetBufferAndAdvance((int)num, out num2);
				text = Encoding.UTF8.GetString(bufferAndAdvance, num2, (int)num);
			}
			return text;
		}

		private Array DeserializeArray(StreamBuffer din)
		{
			short num = this.DeserializeShort(din);
			byte b = din.ReadByte();
			bool flag = b == 121;
			Array array2;
			if (flag)
			{
				Array array = this.DeserializeArray(din);
				Type type = array.GetType();
				array2 = Array.CreateInstance(type, (int)num);
				array2.SetValue(array, 0);
				for (short num2 = 1; num2 < num; num2 += 1)
				{
					array = this.DeserializeArray(din);
					array2.SetValue(array, (int)num2);
				}
			}
			else
			{
				bool flag2 = b == 120;
				if (flag2)
				{
					array2 = Array.CreateInstance(typeof(byte[]), (int)num);
					for (short num3 = 0; num3 < num; num3 += 1)
					{
						Array array3 = this.DeserializeByteArray(din, -1);
						array2.SetValue(array3, (int)num3);
					}
				}
				else
				{
					bool flag3 = b == 98;
					if (flag3)
					{
						array2 = this.DeserializeByteArray(din, (int)num);
					}
					else
					{
						bool flag4 = b == 105;
						if (flag4)
						{
							array2 = this.DeserializeIntArray(din, (int)num);
						}
						else
						{
							bool flag5 = b == 99;
							if (flag5)
							{
								byte b2 = din.ReadByte();
								CustomType customType;
								bool flag6 = Protocol.CodeDict.TryGetValue(b2, out customType);
								if (!flag6)
								{
									throw new Exception("Cannot find deserializer for custom type: " + b2.ToString());
								}
								array2 = Array.CreateInstance(customType.Type, (int)num);
								for (int i = 0; i < (int)num; i++)
								{
									short num4 = this.DeserializeShort(din);
									bool flag7 = num4 < 0;
									if (flag7)
									{
										throw new InvalidDataException("DeserializeArray read negative objLength value: " + num4.ToString() + " before position: " + din.Position.ToString());
									}
									bool flag8 = customType.DeserializeStreamFunction == null;
									if (flag8)
									{
										byte[] array4 = new byte[(int)num4];
										din.Read(array4, 0, (int)num4);
										array2.SetValue(customType.DeserializeFunction(array4), i);
									}
									else
									{
										int position = din.Position;
										object obj = customType.DeserializeStreamFunction(din, num4);
										int num5 = din.Position - position;
										bool flag9 = num5 != (int)num4;
										if (flag9)
										{
											din.Position = position + (int)num4;
										}
										array2.SetValue(obj, i);
									}
								}
							}
							else
							{
								bool flag10 = b == 68;
								if (flag10)
								{
									Array array5 = null;
									this.DeserializeDictionaryArray(din, num, out array5);
									return array5;
								}
								array2 = this.CreateArrayByType(b, num);
								for (short num6 = 0; num6 < num; num6 += 1)
								{
									array2.SetValue(this.Deserialize(din, b, IProtocol.DeserializationFlags.None), (int)num6);
								}
							}
						}
					}
				}
			}
			return array2;
		}

		private byte[] DeserializeByteArray(StreamBuffer din, int size = -1)
		{
			bool flag = size == -1;
			if (flag)
			{
				size = this.DeserializeInteger(din);
			}
			byte[] array = new byte[size];
			din.Read(array, 0, size);
			return array;
		}

		private int[] DeserializeIntArray(StreamBuffer din, int size = -1)
		{
			bool flag = size == -1;
			if (flag)
			{
				size = this.DeserializeInteger(din);
			}
			int[] array = new int[size];
			for (int i = 0; i < size; i++)
			{
				array[i] = this.DeserializeInteger(din);
			}
			return array;
		}

		private string[] DeserializeStringArray(StreamBuffer din)
		{
			int num = (int)this.DeserializeShort(din);
			string[] array = new string[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = this.DeserializeString(din);
			}
			return array;
		}

		private object[] DeserializeObjectArray(StreamBuffer din)
		{
			short num = this.DeserializeShort(din);
			object[] array = new object[(int)num];
			for (int i = 0; i < (int)num; i++)
			{
				byte b = din.ReadByte();
				array[i] = this.Deserialize(din, b, IProtocol.DeserializationFlags.None);
			}
			return array;
		}

		private Hashtable DeserializeHashTable(StreamBuffer din)
		{
			int num = (int)this.DeserializeShort(din);
			Hashtable hashtable = new Hashtable(num);
			for (int i = 0; i < num; i++)
			{
				object obj = this.Deserialize(din, din.ReadByte(), IProtocol.DeserializationFlags.None);
				object obj2 = this.Deserialize(din, din.ReadByte(), IProtocol.DeserializationFlags.None);
				bool flag = obj == null;
				if (!flag)
				{
					hashtable[obj] = obj2;
				}
			}
			return hashtable;
		}

		private IDictionary DeserializeDictionary(StreamBuffer din)
		{
			byte b = din.ReadByte();
			byte b2 = din.ReadByte();
			bool flag = b == 68 || b == 121;
			if (flag)
			{
				throw new NotSupportedException("Client serialization protocol 1.6 does not support nesting Dictionary or Arrays into Dictionary keys.");
			}
			bool flag2 = b2 == 68 || b2 == 121;
			if (flag2)
			{
				throw new NotSupportedException("Client serialization protocol 1.6 does not support nesting Dictionary or Arrays into Dictionary values.");
			}
			int num = (int)this.DeserializeShort(din);
			bool flag3 = b == 0 || b == 42;
			bool flag4 = b2 == 0 || b2 == 42;
			Type typeOfCode = this.GetTypeOfCode(b);
			Type typeOfCode2 = this.GetTypeOfCode(b2);
			Type type = typeof(Dictionary<, >).MakeGenericType(new Type[] { typeOfCode, typeOfCode2 });
			IDictionary dictionary = Activator.CreateInstance(type) as IDictionary;
			for (int i = 0; i < num; i++)
			{
				object obj = this.Deserialize(din, flag3 ? din.ReadByte() : b, IProtocol.DeserializationFlags.None);
				object obj2 = this.Deserialize(din, flag4 ? din.ReadByte() : b2, IProtocol.DeserializationFlags.None);
				bool flag5 = obj == null;
				if (!flag5)
				{
					dictionary.Add(obj, obj2);
				}
			}
			return dictionary;
		}

		private bool DeserializeDictionaryArray(StreamBuffer din, short size, out Array arrayResult)
		{
			byte b;
			byte b2;
			Type type = this.DeserializeDictionaryType(din, out b, out b2);
			arrayResult = Array.CreateInstance(type, (int)size);
			for (short num = 0; num < size; num += 1)
			{
				IDictionary dictionary = Activator.CreateInstance(type) as IDictionary;
				bool flag = dictionary == null;
				if (flag)
				{
					return false;
				}
				short num2 = this.DeserializeShort(din);
				for (int i = 0; i < (int)num2; i++)
				{
					bool flag2 = b > 0;
					object obj;
					if (flag2)
					{
						obj = this.Deserialize(din, b, IProtocol.DeserializationFlags.None);
					}
					else
					{
						byte b3 = din.ReadByte();
						obj = this.Deserialize(din, b3, IProtocol.DeserializationFlags.None);
					}
					bool flag3 = b2 > 0;
					object obj2;
					if (flag3)
					{
						obj2 = this.Deserialize(din, b2, IProtocol.DeserializationFlags.None);
					}
					else
					{
						byte b4 = din.ReadByte();
						obj2 = this.Deserialize(din, b4, IProtocol.DeserializationFlags.None);
					}
					bool flag4 = obj == null;
					if (!flag4)
					{
						dictionary.Add(obj, obj2);
					}
				}
				arrayResult.SetValue(dictionary, (int)num);
			}
			return true;
		}

		private Type DeserializeDictionaryType(StreamBuffer reader, out byte keyTypeCode, out byte valTypeCode)
		{
			keyTypeCode = reader.ReadByte();
			valTypeCode = reader.ReadByte();
			Protocol16.GpType gpType = (Protocol16.GpType)keyTypeCode;
			Protocol16.GpType gpType2 = (Protocol16.GpType)valTypeCode;
			bool flag = gpType == Protocol16.GpType.Unknown;
			Type type;
			if (flag)
			{
				type = typeof(object);
			}
			else
			{
				bool flag2 = gpType == Protocol16.GpType.Dictionary || gpType == Protocol16.GpType.Array;
				if (flag2)
				{
					throw new NotSupportedException("Client serialization protocol 1.6 does not support nesting Dictionary or Arrays into Dictionary keys.");
				}
				type = this.GetTypeOfCode(keyTypeCode);
			}
			bool flag3 = gpType2 == Protocol16.GpType.Unknown;
			Type type2;
			if (flag3)
			{
				type2 = typeof(object);
			}
			else
			{
				bool flag4 = gpType2 == Protocol16.GpType.Dictionary || gpType2 == Protocol16.GpType.Array;
				if (flag4)
				{
					throw new NotSupportedException("Client serialization protocol 1.6 does not support nesting Dictionary or Arrays into Dictionary values.");
				}
				type2 = this.GetTypeOfCode(valTypeCode);
			}
			return typeof(Dictionary<, >).MakeGenericType(new Type[] { type, type2 });
		}

		private readonly byte[] versionBytes = new byte[] { 1, 6 };

		private readonly byte[] memShort = new byte[2];

		private readonly long[] memLongBlock = new long[1];

		private readonly byte[] memLongBlockBytes = new byte[8];

		private static readonly float[] memFloatBlock = new float[1];

		private static readonly byte[] memFloatBlockBytes = new byte[4];

		private readonly double[] memDoubleBlock = new double[1];

		private readonly byte[] memDoubleBlockBytes = new byte[8];

		private readonly byte[] memInteger = new byte[4];

		private readonly byte[] memLong = new byte[8];

		private readonly byte[] memFloat = new byte[4];

		private readonly byte[] memDouble = new byte[8];

		public enum GpType : byte
		{
			Unknown,
			Array = 121,
			Boolean = 111,
			Byte = 98,
			ByteArray = 120,
			ObjectArray = 122,
			Short = 107,
			Float = 102,
			Dictionary = 68,
			Double = 100,
			Hashtable = 104,
			Integer,
			IntegerArray = 110,
			Long = 108,
			String = 115,
			StringArray = 97,
			Custom = 99,
			Null = 42,
			EventData = 101,
			OperationRequest = 113,
			OperationResponse = 112
		}
	}
}
