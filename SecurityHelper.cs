using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SafeNotesID
{
	public static class SecurityHelper
	{
		private static readonly string KeyFilePath = "master.key";

		public static byte[] GetMasterKey()
		{
			if (File.Exists(KeyFilePath))
			{
				byte[] protectedKey = File.ReadAllBytes(KeyFilePath);
				return ProtectedData.Unprotect(protectedKey, null, DataProtectionScope.CurrentUser);
			}
			else
			{
				byte[] newKey = new byte[32];
				RandomNumberGenerator.Fill(newKey);
				byte[] protectedKey = ProtectedData.Protect(newKey, null, DataProtectionScope.CurrentUser);
				File.WriteAllBytes(KeyFilePath, protectedKey);
				return newKey;
			}
		}

		public static (string Hash, string Salt) HashPassword(string password)
		{
			byte[] saltBytes = new byte[32];
			RandomNumberGenerator.Fill(saltBytes);
			string salt = Convert.ToBase64String(saltBytes);

			using var sha256 = SHA256.Create();
			byte[] combinedBytes = Encoding.UTF8.GetBytes(password + salt);
			byte[] hashBytes = sha256.ComputeHash(combinedBytes);
			string hash = Convert.ToHexString(hashBytes);

			return (hash, salt);
		}

		public static bool VerifyPassword(string enteredPassword, string storedHash, string storedSalt)
		{
			using var sha256 = SHA256.Create();
			byte[] combinedBytes = Encoding.UTF8.GetBytes(enteredPassword + storedSalt);
			byte[] hashBytes = sha256.ComputeHash(combinedBytes);
			string computedHash = Convert.ToHexString(hashBytes);
			return computedHash == storedHash;
		}

		public static (byte[] CipherText, byte[] Nonce, byte[] Tag) EncryptData(string plainText, byte[] masterKey)
		{
			using var aes = new AesGcm(masterKey, 16);
			byte[] nonce = new byte[12];
			RandomNumberGenerator.Fill(nonce);

			byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
			byte[] cipherBytes = new byte[plainBytes.Length];
			byte[] tag = new byte[16];

			aes.Encrypt(nonce, plainBytes, cipherBytes, tag);
			return (cipherBytes, nonce, tag);
		}

		public static string DecryptData(byte[] cipherText, byte[] nonce, byte[] tag, byte[] masterKey)
		{
			try
			{
				using var aes = new AesGcm(masterKey, 16);
				byte[] decryptedBytes = new byte[cipherText.Length];
				aes.Decrypt(nonce, cipherText, tag, decryptedBytes);
				return Encoding.UTF8.GetString(decryptedBytes);
			}
			catch
			{
				return "[DECRYPTION FAILED: Data Corrupt or Wrong Key]";
			}
		}
	}
}