using System.Diagnostics;
using LogiChain.Helpers;
using LogiChain.Models;
using Microsoft.AspNetCore.Mvc;

namespace LogiChain.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            // Signed-in users land on their own workspace
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Dispatcher))
                    return RedirectToAction("Index", "Dashboard");
                if (User.IsInRole(Roles.Driver))
                    return RedirectToAction("Index", "Driver");
            }
            return View();
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // Friendly pages for 404 / 403 / 429 ... (wired with UseStatusCodePagesWithReExecute)
        [Route("Home/Status/{code:int}")]
        public IActionResult Status(int code)
        {
            Response.StatusCode = code;
            return View(code);
        }
    }
}
