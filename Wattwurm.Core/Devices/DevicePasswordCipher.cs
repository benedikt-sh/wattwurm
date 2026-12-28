using System;
using System.Security.Cryptography;
using System.Text;

namespace Wattwurm.Core.Devices;

// Encrypts with AES-256-GCM. The value consists of the nonce, the tag and the encrypted password.
public class DevicePasswordCipher(byte[] key)
{
	private static readonly int NonceLength = AesGcm.NonceByteSizes.MaxSize;

	private static readonly int TagLength = AesGcm.TagByteSizes.MaxSize;

	private static readonly int HeaderLength = NonceLength + TagLength;

	public byte[] Encrypt(string macAddress, string password)
	{
		byte[]     plaintext = Encoding.UTF8.GetBytes(password);
		byte[]     value     = new byte[HeaderLength + plaintext.Length];
		Span<byte> nonce     = value.AsSpan(0, NonceLength);
		RandomNumberGenerator.Fill(nonce);

		using AesGcm aes = new(key, TagLength);
		aes.Encrypt(
			nonce,
			plaintext,
			value.AsSpan(HeaderLength),
			value.AsSpan(NonceLength, TagLength),
			GetAssociatedData(macAddress));

		return value;
	}

	// Returns null if the value is damaged, or was encrypted with another key or for another device.
	public string? Decrypt(string macAddress, byte[] value)
	{
		if (value.Length < HeaderLength)
		{
			return null;
		}

		byte[]       plaintext = new byte[value.Length - HeaderLength];
		using AesGcm aes       = new(key, TagLength);
		try
		{
			aes.Decrypt(
				value.AsSpan(0, NonceLength),
				value.AsSpan(HeaderLength),
				value.AsSpan(NonceLength, TagLength),
				plaintext,
				GetAssociatedData(macAddress));
		}
		catch (AuthenticationTagMismatchException)
		{
			return null;
		}

		return Encoding.UTF8.GetString(plaintext);
	}

	private static byte[] GetAssociatedData(string macAddress)
	{
		return Encoding.ASCII.GetBytes(macAddress);
	}
}
