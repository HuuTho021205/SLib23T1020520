using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SLib23T1020520.WebApp.Controllers
{
    [Authorize]
    public class ReturnController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
