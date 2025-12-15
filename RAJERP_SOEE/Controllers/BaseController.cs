using System.Linq;
using System.Web.Mvc;
using RAJERP_SOEE.Models;

namespace RAJERP_SOEE.Controllers
{
    public class BaseController : Controller
    {
        protected RAJERP_SOEE_DBEntities1 db = new RAJERP_SOEE_DBEntities1();

        protected bool UserHasRole(string roleName)
        {
            int userId;

            if (!int.TryParse(User.Identity.Name, out userId))
                return false;

            return db.UserRoleMaps
                     .Any(r => r.UserID == userId &&
                               r.UserRole.RoleName == roleName);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
