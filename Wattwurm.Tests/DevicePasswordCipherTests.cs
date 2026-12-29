using System.Security.Cryptography;
using Wattwurm.Core.Devices;
using Xunit;

namespace Wattwurm.Tests;

public class DevicePasswordCipherTests
{
	private const string MacAddress = "AABBCCDDEEFF";

	private const string Password = "pässword";

	private readonly DevicePasswordCipher _cipher = new(RandomNumberGenerator.GetBytes(32));

	[Fact]
	public void Encrypt_SamePasswordTwice_ReturnsDifferentReadableValues()
	{
		byte[] first  = _cipher.Encrypt(MacAddress, Password);
		byte[] second = _cipher.Encrypt(MacAddress, Password);

		Assert.NotEqual(first, second);
		Assert.Equal(Password, _cipher.Decrypt(MacAddress, first));
		Assert.Equal(Password, _cipher.Decrypt(MacAddress, second));
	}

	[Fact]
	public void Decrypt_OtherDevice_IsRejected()
	{
		Assert.Null(_cipher.Decrypt("AABBCCDDEE00", _cipher.Encrypt(MacAddress, Password)));
	}

	[Fact]
	public void Decrypt_OtherKey_IsRejected()
	{
		DevicePasswordCipher otherCipher = new(RandomNumberGenerator.GetBytes(32));

		Assert.Null(otherCipher.Decrypt(MacAddress, _cipher.Encrypt(MacAddress, Password)));
	}

	[Fact]
	public void Decrypt_DamagedValue_IsRejected()
	{
		byte[] value = _cipher.Encrypt(MacAddress, Password);
		value[^1] ^= 1;

		Assert.Null(_cipher.Decrypt(MacAddress, value));
		Assert.Null(_cipher.Decrypt(MacAddress, value[..10]));
	}
}
