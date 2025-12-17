using System.Linq;
using System.Web.Mvc;
using RAJERP_SOEE.Models;
using RAJERP_SOEE.Models.ViewModels;

namespace RAJERP_SOEE.Controllers
{
    public class ProfileController : Controller
    {
        private RAJERP_SOEE_DBEntities1 db = new RAJERP_SOEE_DBEntities1();

        public ActionResult Index()
        {
            int userId;
            if (!int.TryParse(User.Identity.Name, out userId))
                return RedirectToAction("Login", "Account");

            var vm = db.Users
                .Where(u => u.UserID == userId)
                .Select(u => new ProfileVM
                {
                    Username = u.Username,
                    FullName = u.FullName,
                    IsActive = u.IsActive
                })
                .FirstOrDefault();

            if (vm == null)
                return HttpNotFound();

            return View(vm);
        }
    }
}
