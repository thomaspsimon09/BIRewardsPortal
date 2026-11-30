namespace BIRewardsPortal.Web.Data.Entities;

// Reference list of valid NAV customers, used only to populate the dropdown on the
// Reseller Approve screen. Deliberately NOT linked to Reseller via a foreign key -
// once an admin picks an entry during approval, its code/name/address are copied
// onto the Reseller record as a one-time snapshot. This means removing or editing
// a row here later never breaks an already-approved reseller.
public class NavCustomer
{
    public int NavCustomerId { get; set; }
    public string NavCustomerCode { get; set; } = string.Empty; // 8-char alphanumeric NAV customer code
    public string NavCustomerName { get; set; } = string.Empty;
    public string? Address { get; set; }
}
