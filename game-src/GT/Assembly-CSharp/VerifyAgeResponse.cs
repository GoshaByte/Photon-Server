using System;
using System.Runtime.CompilerServices;
using KID.Model;

[NullableContext(2)]
[Nullable(0)]
public class VerifyAgeResponse
{
	public SessionStatus Status { get; set; }

	public Session Session { get; set; }

	public KIDDefaultSession DefaultSession { get; set; }
}
