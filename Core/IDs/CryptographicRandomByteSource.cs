using System;
using System.Security.Cryptography;

namespace LazyRedpaw.AID.Core
{
	internal sealed class CryptographicRandomByteSource : IRandomByteSource
	{
		private static readonly RandomNumberGenerator Generator = RandomNumberGenerator.Create();

		public void Fill(byte[] buffer)
		{
			if (buffer == null)
			{
				throw new ArgumentNullException(nameof(buffer));
			}

			Generator.GetBytes(buffer);
		}
	}
}
