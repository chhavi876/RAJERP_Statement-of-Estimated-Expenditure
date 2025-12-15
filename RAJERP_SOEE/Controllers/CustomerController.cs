using System;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using RAJERP_SOEE.Models;

namespace RAJERP_SOEE.Controllers
{
    public class CustomerController : Controller
    {
        private RAJERP_SOEE_DBEntities1 db = new RAJERP_SOEE_DBEntities1();

        // GET: Customer
        public ActionResult Index()
        {
            var list = db.Customers.OrderBy(c => c.CustomerName).ToList();
            return View(list);
        }

        // GET: Customer/Create
        public ActionResult Create()
        {
            if (!UserHasRole("OIC") && !UserHasRole("Admin"))
                return new HttpUnauthorizedResult("You are not allowed to add customers.");

            return View(new Customer { IsActive = true });
        }

        // POST: Customer/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Customer model)
        {
            if (!UserHasRole("OIC") && !UserHasRole("Admin"))
                return new HttpUnauthorizedResult("You are not allowed to manage customers.");

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.CreatedDate = DateTime.Now;
            db.Customers.Add(model);
            db.SaveChanges();

            TempData["Success"] = "Customer created.";
            return RedirectToAction("Index");
        }

        // GET: Customer/Edit/5
        public ActionResult Edit(int? id)
        {
            if (!UserHasRole("OIC") && !UserHasRole("Admin"))
                return new HttpUnauthorizedResult("You are not allowed to manage customers.");

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var c = db.Customers.Find(id);
            if (c == null) return HttpNotFound();
            return View(c);
        }

        // POST: Customer/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Customer model)
        {
            if (!UserHasRole("OIC") && !UserHasRole("Admin"))
                return new HttpUnauthorizedResult("You are not allowed to manage customers.");

            if (!ModelState.IsValid) return View(model);

            var c = db.Customers.Find(model.CustomerID);
            if (c == null) return HttpNotFound();

            c.CustomerName = model.CustomerName;
            c.ContactPerson = model.ContactPerson;
            c.Email = model.Email;
            c.Phone = model.Phone;
            c.Address = model.Address;
            c.IsActive = model.IsActive;

            db.SaveChanges();
            TempData["Success"] = "Customer updated.";
            return RedirectToAction("Index");
        }

        private bool UserHasRole(string roleName)
        {
            int userId;

            if (!int.TryParse(User.Identity.Name, out userId))
                return false;

            return db.UserRoleMaps
                     .Any(r => r.UserID == userId && r.UserRole.RoleName == roleName);
        }


        // GET: Customer/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var c = db.Customers.Find(id);
            if (c == null) return HttpNotFound();
            return View(c);
        }

        // GET: Customer/Delete/5 (soft delete or real delete - I recommend soft)
        public ActionResult Delete(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var c = db.Customers.Find(id);
            if (c == null) return HttpNotFound();
            return View(c);
        }

        // POST: Customer/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var c = db.Customers.Find(id);
            if (c == null) return HttpNotFound();

            // Soft delete
            c.IsActive = false;
            db.SaveChanges();

            TempData["Success"] = "Customer deactivated.";
            return RedirectToAction("Index");
        }
        [HttpPost]
        public JsonResult GetCustomerName(int id)
        {
            var c = db.Customers.Find(id);
            if (c == null) return Json(new { customerName = "" });
            return Json(new { customerName = c.CustomerName });
        }

        public JsonResult GetActiveCustomers()
        {
            var list = db.Customers
                         .Where(c => c.IsActive)
                         .OrderBy(c => c.CustomerName)
                         .Select(c => new {
                             c.CustomerID,
                             c.CustomerName
                         }).ToList();

            return Json(list, JsonRequestBehavior.AllowGet);
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
