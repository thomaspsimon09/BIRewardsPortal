using System.Security.Cryptography;
using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Services;

public enum OtpChannel
{
    Sms,
    Email
}

public enum OtpCheckResult
{
    Approved,
    IncorrectCode,
    Expired,
    TooManyAttempts,
    NotFound
}

public class OtpService
{
    private const int CodeLength = 6;
    private const int MaxAttempts = 5;
    private static readonly TimeSpan Expiry = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private const int MaxSendsPerRegistration = 3;

    private readonly AppDbContext _db;
    private readonly ISmsProvider _sms;
    private readonly IEmailSender _email;

    public OtpService(AppDbContext db, ISmsProvider sms, IEmailSender email)
    {
        _db = db;
        _sms = sms;
        _email = email;
    }

    public Task<(bool Sent, string? Error)> SendSmsAsync(int resellerId, string phoneNumber, CancellationToken ct = default)
        => SendInternalAsync(resellerId, OtpChannel.Sms, phoneNumber, ct);

    public Task<(bool Sent, string? Error)> SendEmailAsync(int resellerId, string emailAddress, CancellationToken ct = default)
        => SendInternalAsync(resellerId, OtpChannel.Email, emailAddress, ct);

    private async Task<(bool Sent, string? Error)> SendInternalAsync(int resellerId, OtpChannel channel, string destination, CancellationToken ct)
    {
        var channelName = channel.ToString();

        var recentSends = await _db.RegistrationOtps
            .Where(o => o.ResellerId == resellerId && o.Channel == channelName)
            .OrderByDescending(o => o.CreatedDate)
            .Take(MaxSendsPerRegistration)
            .ToListAsync(ct);

        if (recentSends.Count > 0)
        {
            var mostRecent = recentSends[0];
            if (DateTime.UtcNow - mostRecent.CreatedDate < ResendCooldown)
                return (false, "Please wait before requesting another code.");

            if (recentSends.Count >= MaxSendsPerRegistration &&
                recentSends.All(o => DateTime.UtcNow - o.CreatedDate < TimeSpan.FromMinutes(15)))
            {
                return (false, "Too many code requests. Please try again later or contact support.");
            }
        }

        var code = GenerateNumericCode(CodeLength);
        var otp = new RegistrationOtp
        {
            ResellerId = resellerId,
            Channel = channelName,
            PhoneNumber = channel == OtpChannel.Sms ? destination : string.Empty,
            EmailAddress = channel == OtpChannel.Email ? destination : null,
            CodeHash = HashCode(code),
            ExpiresAt = DateTime.UtcNow.Add(Expiry),
            Attempts = 0,
            Verified = false,
            CreatedDate = DateTime.UtcNow
        };

        _db.RegistrationOtps.Add(otp);
        await _db.SaveChangesAsync(ct);

        if (channel == OtpChannel.Sms)
        {
            await _sms.SendOtpAsync(destination, code, ct);
        }
        else
        {
            var body = $"<p>Your iPoint Rewards verification code is:</p><h2>{code}</h2>" +
                       "<p>This code expires in 5 minutes. If you didn't request this, you can ignore this email.</p>";
            await _email.SendAsync(destination, "Your iPoint Rewards verification code", body, ct);
        }

        return (true, null);
    }

    public async Task<OtpCheckResult> VerifyAsync(int resellerId, OtpChannel channel, string enteredCode, CancellationToken ct = default)
    {
        var channelName = channel.ToString();

        var otp = await _db.RegistrationOtps
            .Where(o => o.ResellerId == resellerId && o.Channel == channelName && !o.Verified)
            .OrderByDescending(o => o.CreatedDate)
            .FirstOrDefaultAsync(ct);

        if (otp is null)
            return OtpCheckResult.NotFound;

        if (otp.Attempts >= MaxAttempts)
            return OtpCheckResult.TooManyAttempts;

        if (DateTime.UtcNow > otp.ExpiresAt)
            return OtpCheckResult.Expired;

        if (!FixedTimeEquals(HashCode(enteredCode), otp.CodeHash))
        {
            otp.Attempts += 1;
            await _db.SaveChangesAsync(ct);
            return otp.Attempts >= MaxAttempts ? OtpCheckResult.TooManyAttempts : OtpCheckResult.IncorrectCode;
        }

        otp.Verified = true;
        await _db.SaveChangesAsync(ct);
        return OtpCheckResult.Approved;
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
