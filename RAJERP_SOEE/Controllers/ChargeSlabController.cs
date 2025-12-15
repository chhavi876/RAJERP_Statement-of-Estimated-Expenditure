using System;
using System.Linq;
using System.Web.Mvc;
using RAJERP_SOEE.Models;
using System.Data.Entity;

namespace RAJERP_SOEE.Controllers
{
    public class ChargeSlabController : BaseController
    {
        private RAJERP_SOEE_DBEntities1 db = new RAJERP_SOEE_DBEntities1();

        public ActionResult Index()
        {
            if (!UserHasRole("OIC"))
                return new HttpUnauthorizedResult();

            var slabs = db.ChargeSlabs
                          .Include(c => c.ServiceType)
                          .OrderByDescending(x => x.EffectiveFrom)
                          .ToList();

            return View(slabs);
        }

        public ActionResult Create()
        {
            if (!UserHasRole("OIC"))
                return new HttpUnauthorizedResult();

            PopulateServiceTypes();
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(ChargeSlab model)
        {
            if (!UserHasRole("OIC"))
                return new HttpUnauthorizedResult();

            //  Overlapping slab validation
            bool overlapExists = db.ChargeSlabs.Any(x =>
                x.ServiceTypeID == model.ServiceTypeID &&
                x.IsActive &&
                (
                    model.MinProjectCost <= x.MaxProjectCost &&
                    model.MaxProjectCost >= x.MinProjectCost
                )
            );

            if (overlapExists)
            {
                ModelState.AddModelError("",
                    "Charge slab range overlaps with an existing slab for this Service Type.");
                PopulateServiceTypes(); // if dropdown exists
                return View(model);
            }

            model.IsActive = true;
            db.ChargeSlabs.Add(model);
            db.SaveChanges();

            return RedirectToAction("Index");
        }


        // ================== EDIT (GET) ==================
        public ActionResult Edit(int id)
        {
            if (!User.IsInRole("OIC"))
                return new HttpStatusCodeResult(403);

            var slab = db.ChargeSlabs.Find(id);
            if (slab == null)
                return HttpNotFound();

            return View(slab);
        }

        // ================== EDIT (POST) ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(ChargeSlab model)
        {
            if (!User.IsInRole("OIC"))
                return new HttpStatusCodeResult(403);

            if (!ModelState.IsValid)
                return View(model);

            db.Entry(model).State = EntityState.Modified;
            db.SaveChanges();

            return RedirectToAction("Index");
        }

        private void PopulateServiceTypes()
        {
            ViewBag.ServiceTypes = new SelectList(
                db.ServiceTypes
                  .Where(s => s.IsActive)
                  .OrderBy(s => s.ServiceTypeName)
                  .ToList(),
                "ServiceTypeID",
                "ServiceTypeName"
            );
        }

    }
}
