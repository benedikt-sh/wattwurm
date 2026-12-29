using System;
using System.Security.Cryptography;
using System.Text;

namespace Wattwurm.Core.Devices;

/// <summary>
///		Encrypts device passwords with AES-256-GCM.
///		The value consists of the nonce, the tag and the encrypted password.
/// </summary>
public class DevicePasswordCipher(byte[] key)
{
	/// <summary>
	///		The length of the nonce, 12 bytes.
	/// </summary>
	private static readonly int NonceLength = AesGcm.NonceByteSizes.MaxSize;

	/// <summary>
	///		The length of the authentication tag, 16 bytes.
	/// </summary>
	private static readonly int TagLength = AesGcm.TagByteSizes.MaxSize;

	/// <summary>
	///		The length of the nonce and the tag together, 28 bytes. The encrypted password follows after them.
	/// </summary>
	private static readonly int HeaderLength = NonceLength + TagLength;

	/// <summary>
	///		Encrypts a password. The value can only be decrypted for the same MAC address.
	/// </summary>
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

	/// <summary>
	///		Decrypts a password.
	/// </summary>
	/// <returns>The password, or <c>null</c> if the value is damaged or belongs to another key or device.</returns>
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
			// Thrown when the tag does not match: the key or the MAC address is wrong, or the value was changed.
			return null;
		}

		return Encoding.UTF8.GetString(plaintext);
	}

	/// <summary>
	///		Binds the encrypted password to the device.
	/// </summary>
	private static byte[] GetAssociatedData(string macAddress)
	{
		return Encoding.ASCII.GetBytes(macAddress);
	}
}
