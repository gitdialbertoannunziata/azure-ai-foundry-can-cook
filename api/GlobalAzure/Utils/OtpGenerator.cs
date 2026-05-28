namespace GlobalAzure.Utils;

public static class OtpGenerator
{
    private static readonly Random Random = new();

    /// <summary>
    /// Generates a random 6-digit OTP code
    /// </summary>
    public static string GenerateOtp()
    {
        return Random.Next(100000, 999999).ToString();
    }

    /// <summary>
    /// Generates a random alphanumeric OTP code
    /// </summary>
    public static string GenerateOtpAlphanumeric(int length = 8)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var code = new char[length];
        for (int i = 0; i < length; i++)
        {
            code[i] = chars[Random.Next(chars.Length)];
        }
        return new string(code);
    }
}
