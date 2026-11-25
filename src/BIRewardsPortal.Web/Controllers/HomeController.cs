using Microsoft.AspNetCore.Mvc;

namespace BIRewardsPortal.Web.Controllers;

// Root placeholder. The reseller-facing portal (phase 2) will live here;
// for now this just points people at the admin area.
public class HomeController : Controller
{
    public IActionResult Index() => View();

    public IActionResult Error() => Content("Something went wrong. Please contact support.");
}
