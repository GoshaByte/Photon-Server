using System;

namespace Photon.Voice
{
	public struct Flip
	{
		public bool IsVertical { readonly get; private set; }

		public bool IsHorizontal { readonly get; private set; }

		public static bool operator ==(Flip f1, Flip f2)
		{
			return f1.IsVertical == f2.IsVertical && f1.IsHorizontal == f2.IsHorizontal;
		}

		public static bool operator !=(Flip f1, Flip f2)
		{
			return f1.IsVertical != f2.IsVertical || f1.IsHorizontal != f2.IsHorizontal;
		}

		public override bool Equals(object obj)
		{
			return base.Equals(obj);
		}

		public override int GetHashCode()
		{
			return base.GetHashCode();
		}

		public static Flip operator *(Flip f1, Flip f2)
		{
			return new Flip
			{
				IsVertical = (f1.IsVertical != f2.IsVertical),
				IsHorizontal = (f1.IsHorizontal != f2.IsHorizontal)
			};
		}

		public static Flip None;

		public static Flip Vertical = new Flip
		{
			IsVertical = true
		};

		public static Flip Horizontal = new Flip
		{
			IsHorizontal = true
		};

		public static Flip Both = Flip.Vertical * Flip.Horizontal;
	}
}
