using System.Security.Cryptography;
using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Services;

public enum PasswordResetCheckResult
{
    Approved,
    IncorrectCode,
    Expired,
    TooManyAttempts,
    NotFound
}

public class PasswordResetService
{
    private const int CodeLength = 6;
    private const int MaxAttempts = 5;
    private static readonly TimeSpan Expiry = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private const int MaxSendsPerWindow = 3;

    private readonly AppDbContext _db;
    private readonly IEmailSender _email;

    public PasswordResetService(AppDbContext db, IEmailSender email)
    {
        _db = db;
        _email = email;
    }

    public async Task<(bool Sent, string? Error)> RequestResetAsync(int resellerId, string emailAddress, CancellationToken ct = default)
    {
        var recentSends = await _db.PasswordResetTokens
            .Where(t => t.ResellerId == resellerId)
            .OrderByDescending(t => t.CreatedDate)
            .Take(MaxSendsPerWindow)
            .ToListAsync(ct);

        if (recentSends.Count > 0)
        {
            var mostRecent = recentSends[0];
            if (DateTime.UtcNow - mostRecent.CreatedDate < ResendCooldown)
                return (false, "Please wait before requesting another code.");

            if (recentSends.Count >= MaxSendsPerWindow &&
                recentSends.All(t => DateTime.UtcNow - t.CreatedDate < TimeSpan.FromMinutes(30)))
            {
                return (false, "Too many reset requests. Please try again later or contact support.");
            }
        }

        var code = GenerateNumericCode(CodeLength);
        var token = new PasswordResetToken
        {
            ResellerId = resellerId,
            CodeHash = HashCode(code),
            ExpiresAt = DateTime.UtcNow.Add(Expiry),
            Attempts = 0,
            Used = false,
            CreatedDate = DateTime.UtcNow
        };

        _db.PasswordResetTokens.Add(token);
        await _db.SaveChangesAsync(ct);

        var body = $"<p>Your iPoint Rewards password reset code is:</p><h2>{code}</h2>" +
                   "<p>This code expires in 15 minutes. If you didn't request this, you can ignore " +
                   "this email and your password will remain unchanged.</p>";
        await _email.SendAsync(emailAddress, "Your iPoint Rewards password reset code", body, ct);

        return (true, null);
    }

    public async Task<PasswordResetCheckResult> VerifyAsync(int resellerId, string enteredCode, CancellationToken ct = default)
    {
        var token = await _db.PasswordResetTokens
            .Where(t => t.ResellerId == resellerId && !t.Used)
            .OrderByDescending(t => t.CreatedDate)
            .FirstOrDefaultAsync(ct);

        if (token is null)
            return PasswordResetCheckResult.NotFound;

        if (token.Attempts >= MaxAttempts)
            return PasswordResetCheckResult.TooManyAttempts;

        if (DateTime.UtcNow > token.ExpiresAt)
            return PasswordResetCheckResult.Expired;

        if (!FixedTimeEquals(HashCode(enteredCode), token.CodeHash))
        {
            token.Attempts += 1;
            await _db.SaveChangesAsync(ct);
            return token.Attempts >= MaxAttempts ? PasswordResetCheckResult.TooManyAttempts : PasswordResetCheckResult.IncorrectCode;
        }

        return PasswordResetCheckResult.Approved;
    }

    public async Task MarkUsedAsync(int resellerId, CancellationToken ct = default)
    {
        var token = await _db.PasswordResetTokens
            .Where(t => t.ResellerId == resellerId && !t.Used)
            .OrderByDescending(t => t.CreatedDate)
            .FirstOrDefaultAsync(ct);

        if (token is not null)
        {
            token.Used = true;
            await _db.SaveChangesAsync(ct);
        }
    }

    private static string GenerateNumericCode(int length)
    {
        Span<byte> bytes = stackalloc byte[length];
        RandomNumberGenerator.Fill(bytes);
        var chars = new char[length];
        for (int i = 0; i < length; i++)
            chars[i] = (char)('0' + (bytes[i] % 10));
        return new string(chars);
    }

    private static string HashCode(string code)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(code);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        var aBytes = System.Text.Encoding.UTF8.GetBytes(a);
        var bBytes = System.Text.Encoding.UTF8.GetBytes(b);
        if (aBytes.Length != bBytes.Length) return false;
        return CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
    }
}
