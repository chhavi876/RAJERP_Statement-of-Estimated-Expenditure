using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using RAJERP_SOEE.Models;

namespace RAJERP_SOEE.Controllers
{
    public class LoginController : Controller
    {
        private RAJERP_SOEE_DBEntities1 db = new RAJERP_SOEE_DBEntities1();

        [HttpGet]
        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
       
        public ActionResult Index(string username, string password)
        {
            var user = db.Users
                         .FirstOrDefault(u => u.Username == username
                                           && u.PasswordHash == password
                                           && u.IsActive);

            if (user == null)
            {
                ViewBag.Error = "Invalid login!";
                return View();
            }

            // STORE the REAL UserID inside authentication cookie
            System.Web.Security.FormsAuthentication.SetAuthCookie(user.UserID.ToString(), false);

            // Debug (optional)
            System.Diagnostics.Debug.WriteLine("LOGIN USER ID: " + user.UserID);

            return RedirectToAction("Index", "SOEE");
        }


        public ActionResult Logout()
        {
            System.Web.Security.FormsAuthentication.SignOut();
            return RedirectToAction("Index");
        }
    }

}