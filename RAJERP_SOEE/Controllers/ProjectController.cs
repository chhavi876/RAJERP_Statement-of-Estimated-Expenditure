using System;
using System.Linq;
using System.Web.Mvc;
using RAJERP_SOEE.Models;
using RAJERP_SOEE.Models.ViewModels;

namespace RAJERP_SOEE.Controllers
{
    public class ProjectController : BaseController
    {
        private RAJERP_SOEE_DBEntities1 db = new RAJERP_SOEE_DBEntities1();

        // GET: Project/Create
        public ActionResult Create()
        {
            if (!UserHasRole("OIC"))
                return new HttpUnauthorizedResult("Only OIC can add Project");

            PopulateCustomers();
            return View(new ProjectVM());
        }

        // POST: Project/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Project model)
        {
            if (!UserHasRole("OIC"))
                return new HttpUnauthorizedResult();

            bool exists = db.Projects.Any(p =>
                p.ProjectName == model.ProjectName &&
                p.CustomerName == model.CustomerName &&
                p.IsActive
            );

            if (exists)
            {
                ModelState.AddModelError("",
                    "A project with the same name already exists for this customer.");
                return View(model);
            }

            model.IsActive = true;
            model.CreatedDate = DateTime.Now;

            db.Projects.Add(model);
            db.SaveChanges();

            return RedirectToAction("Index", "SOEE");
        }

        private void PopulateCustomers()
        {
            ViewBag.Customers = new SelectList(
                db.Customers.Where(c => c.IsActive)
                            .OrderBy(c => c.CustomerName),
                "CustomerID",
                "CustomerName"
            );
        }
    }
}
