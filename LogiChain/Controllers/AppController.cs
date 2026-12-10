using LogiChain.Helpers;
using LogiChain.Models;
using Microsoft.AspNetCore.Mvc;

namespace LogiChain.Controllers
{
    public abstract class AppController : Controller
    {
        protected string BaseUrl => $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

        protected string Actor => User.GetDisplayName();

        protected int? CompanyScope => User.GetCompanyScope();

        protected bool CanAccessCompany(int companyId) => CompanyScope is null || CompanyScope == companyId;

        protected bool CanAccess(Shipment shipment) => CanAccessCompany(shipment.CompanyId);

        // Flash messages rendered by Views/Shared/_Alerts.cshtml
        protected void NotifySuccess(string message) => TempData["Success"] = message;
        protected void NotifyError(string message) => TempData["Error"] = message;
    }
}
