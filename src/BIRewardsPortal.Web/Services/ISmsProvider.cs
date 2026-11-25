namespace BIRewardsPortal.Web.Services;

public interface ISmsProvider
{
    // Sends the already-generated plaintext code. The provider implementation
    // never sees or stores the hash; the caller is responsible for hashing
    // and persisting the OTP record before calling this.
    Task SendOtpAsync(string phoneNumber, string code, CancellationToken ct = default);
}
