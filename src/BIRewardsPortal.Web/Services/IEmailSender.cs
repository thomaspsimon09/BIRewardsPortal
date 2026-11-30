namespace BIRewardsPortal.Web.Services;

public interface IEmailSender
{
    Task SendAsync(string toAddress, string subject, string bodyHtml, CancellationToken ct = default);
}
