using System.Linq;
using System.Web.Mvc;
using RAJERP_SOEE.Models;

public static class HtmlRoleExtensions
{
    public static bool UserHasRole(this HtmlHelper html, string roleName)
    {
        var user = html.ViewContext.HttpContext.User;
        if (user == null || !user.Identity.IsAuthenticated)
            return false;

        int userId;
        if (!int.TryParse(user.Identity.Name, out userId))
            return false;

        using (var db = new RAJERP_SOEE_DBEntities1())
        {
            return db.UserRoleMaps
                     .Any(r => r.UserID == userId &&
                               r.UserRole.RoleName == roleName);
        }
    }
}
