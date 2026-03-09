namespace EmailBridge.Core.Interfaces;

public interface IEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
    string HashToken(string token);
    bool VerifyToken(string token, string hash);
    string GenerateToken();
}
