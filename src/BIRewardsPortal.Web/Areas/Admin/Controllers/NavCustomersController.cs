using BIRewardsPortal.Web.Data;
using BIRewardsPortal.Web.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BIRewardsPortal.Web.Areas.Admin.Controllers;

// Reference-list maintenance only. There is deliberately no bulk Excel upload
// here - the initial ~50-60 row load was done once via SSMS before go-live, and
// this screen only needs to support adding ONE new NAV customer at a time, as and
// when a new reseller gets set up in NAV. See NavCustomer.cs for why this table
// isn't foreign-keyed to Resellers.
[Area("Admin")]
[Authorize]
public class NavCustomersController : Controller
{
    private readonly AppDbContext _db;

    public NavCustomersController(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var customers = await _db.NavCustomers.OrderBy(n => n.NavCustomerName).ToListAsync();
        return View(customers);
    }

    [HttpGet]
    public IActionResult Create() => View(new NavCustomer());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NavCustomer model)
    {
        model.NavCustomerCode = (model.NavCustomerCode ?? string.Empty).Trim().ToUpperInvariant();
        model.NavCustomerName = (model.NavCustomerName ?? string.Empty).Trim();
        model.Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim();

        if (model.NavCustomerCode.Length != 8)
            ModelState.AddModelError(nameof(model.NavCustomerCode), "NAV code must be exactly 8 characters.");

        if (string.IsNullOrWhiteSpace(model.NavCustomerName))
            ModelState.AddModelError(nameof(model.NavCustomerName), "Name is required.");

        if (ModelState.IsValid &&
            await _db.NavCustomers.AnyAsync(n => n.NavCustomerCode == model.NavCustomerCode))
        {
            ModelState.AddModelError(nameof(model.NavCustomerCode), "A NAV customer with this code already exists.");
        }

        if (!ModelState.IsValid)
            return View(model);

        _db.NavCustomers.Add(new NavCustomer
        {
            NavCustomerCode = model.NavCustomerCode,
            NavCustomerName = model.NavCustomerName,
            Address = model.Address
        });
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var customer = await _db.NavCustomers.FindAsync(id);
        if (customer is null) return NotFound();
        return View(customer);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, NavCustomer model)
    {
        var customer = await _db.NavCustomers.FindAsync(id);
        if (customer is null) return NotFound();

        var code = (model.NavCustomerCode ?? string.Empty).Trim().ToUpperInvariant();
        var name = (model.NavCustomerName ?? string.Empty).Trim();
        var address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim();

        if (code.Length != 8)
            ModelState.AddModelError(nameof(model.NavCustomerCode), "NAV code must be exactly 8 characters.");

        if (string.IsNullOrWhiteSpace(name))
            ModelState.AddModelError(nameof(model.NavCustomerName), "Name is required.");

        // Exclude this row itself from the duplicate check - otherwise saving with
        // no change to the code would always "collide" with its own existing value.
        if (ModelState.IsValid &&
            await _db.NavCustomers.AnyAsync(n => n.NavCustomerCode == code && n.NavCustomerId != id))
        {
            ModelState.AddModelError(nameof(model.NavCustomerCode), "A NAV customer with this code already exists.");
        }

        if (!ModelState.IsValid)
        {
            model.NavCustomerId = id;
            return View(model);
        }

        customer.NavCustomerCode = code;
        customer.NavCustomerName = name;
        customer.Address = address;
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _db.NavCustomers.FindAsync(id);
        if (customer is null) return NotFound();

        _db.NavCustomers.Remove(customer);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}
