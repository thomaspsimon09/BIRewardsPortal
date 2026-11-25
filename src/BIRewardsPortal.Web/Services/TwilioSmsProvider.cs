using Microsoft.Extensions.Options;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace BIRewardsPortal.Web.Services;

public class TwilioOptions
{
    public string AccountSid { get; set; } = string.Empty;
    public string AuthToken { get; set; } = string.Empty;
    public string FromNumber { get; set; } = string.Empty;
}

public class TwilioSmsProvider : ISmsProvider
{
    private readonly TwilioOptions _options;
    private readonly ILogger<TwilioSmsProvider> _logger;
    private static bool _initialized;
    private static readonly object InitLock = new();

    public TwilioSmsProvider(IOptions<TwilioOptions> options, ILogger<TwilioSmsProvider> logger)
    {
        _options = options.Value;
        _logger = logger;

        // TwilioClient.Init sets static state on the SDK - only needs to run once
        // per process, but is cheap to guard with a lock for safety under
        // concurrent first requests.
        if (!_initialized)
        {
            lock (InitLock)
            {
                if (!_initialized)
                {
                    TwilioClient.Init(_options.AccountSid, _options.AuthToken);
                    _initialized = true;
                }
            }
        }
    }

    public async Task SendOtpAsync(string phoneNumber, string code, CancellationToken ct = default)
    {
        // Twilio's SDK does not currently accept a CancellationToken on CreateAsync;
        // ct is accepted here to satisfy the interface and for future-proofing.
        var message = await MessageResource.CreateAsync(
            body: $"Your BI Bahrain verification code is {code}. It expires in 5 minutes.",
            from: new PhoneNumber(_options.FromNumber),
            to: new PhoneNumber(phoneNumber)
        );

        _logger.LogInformation(
            "OTP SMS queued via Twilio. Sid={MessageSid} Status={Status} To={PhoneLast4}",
            message.Sid, message.Status, phoneNumber.Length >= 4 ? phoneNumber[^4..] : phoneNumber);
    }
}
