using Microsoft.AspNetCore.Mvc;

namespace AlMuasasa.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
