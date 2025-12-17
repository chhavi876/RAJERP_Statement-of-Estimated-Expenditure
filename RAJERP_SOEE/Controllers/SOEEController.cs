using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web.Mvc;
using RAJERP_SOEE.Models;
using RAJERP_SOEE.Models.ViewModels;
using RAJERP_SOEE.Models.DTO;
using System.Data.Entity;

namespace RAJERP_SOEE.Controllers
{
    public class SOEEController : Controller
    {
        private RAJERP_SOEE_DBEntities1 db = new RAJERP_SOEE_DBEntities1();
        // GET: SOEE/Create
        public ActionResult Create()
        {
            if (!UserHasRole("OIC"))
                return new HttpUnauthorizedResult("Only OIC can create SOEE.");

            var vm = new SOEEVM
            {
                Date = DateTime.Now,
                SOEEItems = new List<SOEEItemVM> { new SOEEItemVM() }
            };
            PopulateDropdowns();
            return View(vm);
        }

        // POST: SOEE/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(SOEEVM vm)
        {
            
            // Backend guard: only OIC can create
            if (!UserHasRole("OIC"))
                return new HttpUnauthorizedResult("Only OIC can create SOEE.");

            // Server-side validation: RefNo pattern
            if (string.IsNullOrWhiteSpace(vm.RefNo) || !System.Text.RegularExpressions.Regex.IsMatch(vm.RefNo, @"^[A-Za-z0-9\-\/]+$"))
            {
                ModelState.AddModelError("RefNo", "RefNo is required and may contain only letters, numbers, '-' and '/'");
            }

            // Date validation: reasonable minimum
            if (vm.Date < new DateTime(2000, 1, 1))
            {
                ModelState.AddModelError("Date", "Date is invalid. Please select a valid date.");
            }

            // Validate items
            if (vm.SOEEItems == null || !vm.SOEEItems.Any())
            {

                ModelState.AddModelError("", "At least one item is required.");
            }
            else
            {
                for (int i = 0; i < vm.SOEEItems.Count; i++)
                {
                    var it = vm.SOEEItems[i];
                    if (it == null) continue;

                    // Quantity must be integer and >= 1
                    if (it.Quantity <= 0 || it.Quantity != Math.Floor(it.Quantity))
                    {
                        ModelState.AddModelError($"SOEEItems[{i}].Quantity", "Quantity must be a whole number greater than zero.");
                    }

                    // UnitCost must be non-negative
                    if (it.UnitCost < 0)
                    {
                        ModelState.AddModelError($"SOEEItems[{i}].UnitCost", "Unit cost must be zero or positive.");
                    }
                }
            }
            if (vm.ProjectID <= 0)
            {
                ModelState.AddModelError("ProjectID", "Project is required.");
            }


            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value.Errors.Count > 0)
                    .Select(x => new
                    {
                        Field = x.Key,
                        Errors = x.Value.Errors.Select(e => e.ErrorMessage).ToList()
                    })
                    .ToList();

                
            }
            if (vm.SOEEItems == null || vm.SOEEItems.Count == 0)
            {
                throw new Exception("SOEEItems NOT POSTED");
            }


            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var customer = db.Customers.Find(vm.CustomerID);

                    var soee = new SOEE
                    {
                        RefNo = vm.RefNo,
                        Date = vm.Date,
                        ProjectID = vm.ProjectID,
                        CustomerID = vm.CustomerID,
                        CustomerName = customer != null ? customer.CustomerName : null,
                        MarkTo = vm.MarkTo,
                        Subject = vm.Subject,
                        ReferenceText = vm.ReferenceText,
                        Content = vm.Content,
                        Status = "Draft",
                        CreatedDate = DateTime.Now,
                        TotalAmount = 0
                    };

                    soee.Status = "Draft";
                    soee.TotalAmount = 0;

                    db.SOEEs.Add(soee);
                    bool refExists = db.SOEEs.Any(x => x.RefNo == vm.RefNo);

                    if (refExists)
                    {
                        ModelState.AddModelError("RefNo", "This Reference No already exists.");
                        PopulateDropdowns();
                        return View(vm);
                    }

                    db.SaveChanges(); // get SOEEID

                    decimal soeeTotal = 0m;

                    foreach (var itemVm in vm.SOEEItems.Where(x => x != null))
                    {
                        decimal qty = (decimal)Math.Floor(itemVm.Quantity);
                        decimal subTotal = qty * itemVm.UnitCost;

                        var project = db.Projects.Find(vm.ProjectID);
                        decimal projectCost = project?.ProjectCost ?? 0m;

                        var charge = GetChargeData(projectCost, itemVm.ServiceTypeID ?? 0);

                        decimal rislPercent = charge.RislPercent;
                        decimal cgstRate = charge.CgstPercent;
                        decimal sgstRate = charge.SgstPercent;

                        decimal rislAmount = subTotal * (rislPercent / 100m);
                        decimal netAmount = subTotal + rislAmount;

                        decimal cgstAmount = netAmount * (cgstRate / 100m);
                        decimal sgstAmount = netAmount * (sgstRate / 100m);

                        decimal grandTotal = netAmount + cgstAmount + sgstAmount;

                        var item = new SOEEItem
                        {
                            SOEEID = soee.SOEEID,
                            ServiceTypeID = itemVm.ServiceTypeID,
                            DescriptionOfWork = itemVm.DescriptionOfWork,
                            Quantity = qty,
                            //Unit = itemVm.Unit,              // ✅ STRING
                            UnitCost = itemVm.UnitCost,

                            TotalAmount = subTotal,
                            RislRate = rislPercent,
                            RislAmount = rislAmount,
                            CgstRate = cgstRate,
                            CgstAmount = cgstAmount,
                            SgstRate = sgstRate,
                            SgstAmount = sgstAmount,
                            GrandTotal = grandTotal
                        };

                        db.SOEEItems.Add(item);
                        soeeTotal += grandTotal;
                    }

                    soee.TotalAmount = soeeTotal;
                    db.SaveChanges();
                    transaction.Commit();

                    TempData["Success"] = "SOEE created successfully!";
                    return RedirectToAction("Details", new { id = soee.SOEEID });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    ModelState.AddModelError("", "Error creating SOEE: " + ex.Message);
                    PopulateDropdowns();
                    return View(vm);
                }
            }
        }

        // GET: SOEE/Details/5
        public ActionResult Details(int id)
        {
            var soee = db.SOEEs
    .Include(s => s.Customer)
    .Include(s => s.SOEEItems.Select(i => i.ServiceType))
    .FirstOrDefault(s => s.SOEEID == id);

            if (soee == null) return HttpNotFound();

            var vm = new SOEEVM
            {
                SOEE = soee,
                SOEEID = soee.SOEEID,
                RefNo = soee.RefNo,
                Date = soee.Date,
                ProjectID = soee.ProjectID ?? 0,
                CustomerID = soee.CustomerID,
                CustomerName = soee.Customer != null
    ? soee.Customer.CustomerName
    : soee.CustomerName, // fallback for old records

                MarkTo = soee.MarkTo,
                Subject = soee.Subject,
                ReferenceText = soee.ReferenceText,
                Content = soee.Content,
                TotalAmount = soee.TotalAmount,
                Status = soee.Status,
                ProjectName = soee.Project?.ProjectName,
                SOEEItems = soee.SOEEItems.Select(i => new SOEEItemVM
                {
                    ItemID = i.ItemID,
                    ServiceTypeID = i.ServiceTypeID,
                    ServiceTypeName = i.ServiceType != null
    ? i.ServiceType.ServiceTypeName
    : ""
,
                    DescriptionOfWork = i.DescriptionOfWork,
                    Quantity = i.Quantity ?? 0,
                    Unit = i.Unit,
                    UnitCost = i.UnitCost ?? 0,
                    TotalAmount = i.TotalAmount ?? 0,
                    RislRate = i.RislRate ?? 0,
                    RislAmount = i.RislAmount ?? 0,
                    CgstRate = i.CgstRate ?? 0,
                    CgstAmount = i.CgstAmount ?? 0,
                    SgstRate = i.SgstRate ?? 0,
                    SgstAmount = i.SgstAmount ?? 0,
                    GrandTotal = i.GrandTotal ?? 0
                }).ToList()
            };

            return View(vm);
        }

        


        private bool UserHasRole(string roleName)
        {
            int userId;

            // Validate UserID
            if (!int.TryParse(User.Identity.Name, out userId))
                return false;

            return db.UserRoleMaps
                     .Any(r => r.UserID == userId && r.UserRole.RoleName == roleName);
        }




        public ActionResult Index(string search = "", int? projectId = null, string status = "", string dateFrom = "", string dateTo = "", int page = 1, int pageSize = 10)
        {
            // Build base query (include Project for ProjectName)
            var q = db.SOEEs
          .Include(s => s.Project)
          .Include(s => s.Customer)   // IMPORTANT
          .AsQueryable();

            // Filters
            if (!string.IsNullOrWhiteSpace(search))
            {
                string stext = search.Trim();
                q = q.Where(x => x.RefNo.Contains(stext) ||
                                 x.CustomerName.Contains(stext) ||
                                 x.Subject.Contains(stext));
            }

            if (projectId.HasValue && projectId.Value > 0)
            {
                q = q.Where(x => x.ProjectID == projectId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                q = q.Where(x => x.Status == status);
            }

            DateTime dt;
            if (!string.IsNullOrWhiteSpace(dateFrom) && DateTime.TryParse(dateFrom, out dt))
            {
                q = q.Where(x => DbFunctions.TruncateTime(x.Date) >= dt.Date);
            }
            if (!string.IsNullOrWhiteSpace(dateTo) && DateTime.TryParse(dateTo, out dt))
            {
                q = q.Where(x => DbFunctions.TruncateTime(x.Date) <= dt.Date);
            }

            // Order default (most recent first)
            q = q.OrderByDescending(x => x.Date).ThenByDescending(x => x.SOEEID);

            // total count for pager
            int total = q.Count();

            // paging
            var items = q.Skip((page - 1) * pageSize)
                         .Take(pageSize)
                         .Select(x => new RAJERP_SOEE.Models.ViewModels.SOEEListItemVM
                         {
                             SOEEID = x.SOEEID,
                             RefNo = x.RefNo,
                             Date = x.Date,
                             ProjectName = x.Project != null ? x.Project.ProjectName : "",
                             CustomerName = x.Customer != null ? x.Customer.CustomerName : "",
                             MarkTo = x.MarkTo,
                             TotalAmount = x.TotalAmount,
                             Status = x.Status
                         })
                         .ToList();

            // Put filter values into ViewBag for the view
            PopulateDropdowns(); // ensures ViewBag.Projects etc are set
            ViewBag.Search = search;
            ViewBag.ProjectId = projectId;
            ViewBag.Status = status;
            ViewBag.DateFrom = dateFrom;
            ViewBag.DateTo = dateTo;

            // Paging info
            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.Total = total;
            ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);

            return View(items);
        }

        [HttpPost]
        public ActionResult Submit(int id)
        {
            if (!UserHasRole("OIC"))
                return new HttpUnauthorizedResult("Only OIC can submit.");

            var soee = db.SOEEs.Find(id);
            if (soee == null) return HttpNotFound();

            soee.Status = "Submitted";
            db.SaveChanges();

            db.SOEEApprovalHistories.Add(new SOEEApprovalHistory
            {
                SOEEID = id,
                Status = "Submitted",
                ActionBy = User.Identity.Name,
                ActionDate = DateTime.Now,
                Remarks = "Submitted by OIC"
            });

            db.SaveChanges();
            return RedirectToAction("Details", new { id });
        }


        [HttpPost]
        public ActionResult ApproveFM(int id)
        {
            if (!UserHasRole("FinanceManager"))
                return new HttpUnauthorizedResult("Only Finance Manager can approve.");

            var soee = db.SOEEs.Find(id);
            if (soee == null) return HttpNotFound();

            soee.Status = "ApprovedByFM";
            db.SaveChanges();

            db.SOEEApprovalHistories.Add(new SOEEApprovalHistory
            {
                SOEEID = id,
                Status = "ApprovedByFM",
                ActionBy = User.Identity.Name,
                ActionDate = DateTime.Now,
                Remarks = "Approved by FM"
            });

            db.SaveChanges();
            return RedirectToAction("Details", new { id });
        }


        [HttpPost]
        public ActionResult ApproveDirector(int id)
        {
            if (!UserHasRole("Director"))
                return new HttpUnauthorizedResult("Only Director can approve.");

            var soee = db.SOEEs.Find(id);
            if (soee == null) return HttpNotFound();

            soee.Status = "ApprovedByDirector";
            db.SaveChanges();

            db.SOEEApprovalHistories.Add(new SOEEApprovalHistory
            {
                SOEEID = id,
                Status = "ApprovedByDirector",
                ActionBy = User.Identity.Name,
                ActionDate = DateTime.Now,
                Remarks = "Final Approval by Director"
            });

            db.SaveChanges();
            return RedirectToAction("Details", new { id });
        }

        // safe parse of current logged-in user id (returns nullable int)
        private int? GetCurrentUserId()
        {
            if (User == null || User.Identity == null || !User.Identity.IsAuthenticated)
                return null;

            int id;
            if (int.TryParse(User.Identity.Name, out id))
                return id;

            return null;
        }





        // Load lookup dropdowns
        private void PopulateDropdowns()
        {
            ViewBag.Projects = new SelectList(db.Projects
                .Where(p => p.IsActive)
                .OrderBy(p => p.ProjectName)
                .ToList(), "ProjectID", "ProjectName");

            ViewBag.ServiceTypes = new SelectList(db.ServiceTypes
                .Where(s => s.IsActive)
                .OrderBy(s => s.ServiceTypeName)
                .ToList(), "ServiceTypeID", "ServiceTypeName");

            // Add customers dropdown
            ViewBag.Customers = new SelectList(db.Customers
                .Where(c => c.IsActive)        // if you have IsActive; otherwise remove filter
                .OrderBy(c => c.CustomerName)
                .ToList(), "CustomerID", "CustomerName");
        }


        [HttpPost]
        public ActionResult Approve(int id)
        {
            var soee = db.SOEEs.Find(id);
            if (soee == null) return HttpNotFound();

            // Finance Manager only
            if (!UserHasRole("FinanceManager"))
                return new HttpUnauthorizedResult("You are not authorized to approve.");

            soee.Status = "ApprovedByFinanceManager";
            db.SaveChanges();

            db.SOEEApprovalHistories.Add(new SOEEApprovalHistory
            {
                SOEEID = id,
                ActionBy = User.Identity.Name,
                ActionDate = DateTime.Now,
                Status = soee.Status,
                Remarks = "Approved"
            });
            db.SaveChanges();

            return RedirectToAction("Details", new { id = id });
        }



        // call stored proc mapped in EF to get percentage
        private ChargePercentDto GetChargeData(decimal projectCost, int serviceTypeId)
        {
            var p0 = new System.Data.SqlClient.SqlParameter("@ProjectCost", projectCost);
            var p1 = new System.Data.SqlClient.SqlParameter("@ServiceTypeID", serviceTypeId);
            var p2 = new System.Data.SqlClient.SqlParameter("@AsOfDate", DateTime.Now);

            var result = db.Database.SqlQuery<ChargePercentDto>(
                "EXEC dbo.sp_GetChargePercentage @ProjectCost, @ServiceTypeID, @AsOfDate",
                p0, p1, p2
            ).FirstOrDefault();

            return result ?? new ChargePercentDto();
        }



        // In SOEEController

        [HttpPost]

       
        public JsonResult GetChargePercent(int projectId, int serviceTypeId, decimal amount)
        {
            try
            {
                var project = db.Projects.Find(projectId);
                decimal projectCost = project?.ProjectCost ?? 0m;

                // Manual SQL Call
                var p0 = new System.Data.SqlClient.SqlParameter("@ProjectCost", projectCost);
                var p1 = new System.Data.SqlClient.SqlParameter("@ServiceTypeID", serviceTypeId);
                var p2 = new System.Data.SqlClient.SqlParameter("@AsOfDate", DateTime.Now);

                var result = db.Database.SqlQuery<ChargePercentDto>(
                    "EXEC dbo.sp_GetChargePercentage @ProjectCost, @ServiceTypeID, @AsOfDate",
                    p0, p1, p2
                ).FirstOrDefault();

                if (result == null)
                    return Json(new { percentage = 0m, cgst = 0m, sgst = 0m });

                return Json(new
                {
                    percentage = result.RislPercent,
                    cgst = result.CgstPercent,
                    sgst = result.SgstPercent
                });
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(SOEEVM vm)
        {
            var soee = db.SOEEs.Find(vm.SOEEID);
            if (soee == null) return HttpNotFound();

            // ---------------- ROLE RESTRICTIONS ----------------

            // Director cannot edit EVER
            if (UserHasRole("Director"))
                return new HttpUnauthorizedResult("Director cannot edit SOEE.");

            // OIC can edit only Draft
            if (UserHasRole("OIC") && soee.Status != "Draft")
                return new HttpUnauthorizedResult("OIC can edit only Draft SOEE.");

            // FM cannot modify values (only request changes)
            if (UserHasRole("FinanceManager"))
                return new HttpUnauthorizedResult("FM cannot edit SOEE, only request changes.");

            // Block after final approval ALWAYS
            // ALSO block after Director approval, extra safety
            if (soee.Status == "ApprovedByDirector")
            {
                TempData["Error"] = "Editing is not allowed after Director approval.";
                return RedirectToAction("Details", new { id = soee.SOEEID });
            }

            // ---------------- UPDATE MASTER FIELDS ----------------
            soee.RefNo = vm.RefNo;
            soee.Date = vm.Date;
            soee.ProjectID = vm.ProjectID;
            soee.CustomerID = vm.CustomerID;
            soee.MarkTo = vm.MarkTo;
            soee.Subject = vm.Subject;
            soee.ReferenceText = vm.ReferenceText;
            soee.Content = vm.Content;

            // ---------------- DELETE OLD ITEMS ----------------
            var oldItems = db.SOEEItems.Where(x => x.SOEEID == soee.SOEEID).ToList();
            db.SOEEItems.RemoveRange(oldItems);

            decimal newTotal = 0m;

            // ---------------- INSERT UPDATED ITEMS ----------------
            foreach (var item in vm.SOEEItems)
            {
                if (item == null) continue;

                var entity = new SOEEItem
                {
                    SOEEID = soee.SOEEID,
                    ServiceTypeID = item.ServiceTypeID,
                    DescriptionOfWork = item.DescriptionOfWork,
                    Quantity = item.Quantity,
                    
                    UnitCost = item.UnitCost,
                    TotalAmount = item.TotalAmount,
                    RislRate = item.RislRate,
                    RislAmount = item.RislAmount,
                    CgstRate = item.CgstRate,
                    CgstAmount = item.CgstAmount,
                    SgstRate = item.SgstRate,
                    SgstAmount = item.SgstAmount,
                    GrandTotal = item.GrandTotal
                };

                newTotal += item.GrandTotal;
                db.SOEEItems.Add(entity);
            }

            soee.TotalAmount = newTotal;

            db.SaveChanges();

            TempData["Success"] = "SOEE Updated Successfully!";
            return RedirectToAction("Details", new { id = soee.SOEEID });
        }



        public ActionResult Edit(int id)
        {
            var soee = db.SOEEs.Find(id);
            if (soee == null) return HttpNotFound();

            int? userId = GetCurrentUserId();

            //  Director CANNOT edit ever
            if (UserHasRole("Director"))
            {
                TempData["Error"] = "Director cannot edit.";
                return RedirectToAction("Details", new { id });
            }

            //  OIC can edit only Draft
            if (UserHasRole("OIC") && soee.Status != "Draft")
            {
                TempData["Error"] = "OIC can edit only Draft SOEE.";
                return RedirectToAction("Details", new { id });
            }

            //  FM can edit Draft or Submitted
            if (UserHasRole("FinanceManager"))
            {
                TempData["Error"] = "FM cannot edit SOEE. Only OIC can make changes.";
                return RedirectToAction("Details", new { id });
            }


            //  No editing after Director approval
            if (soee.Status == "ApprovedByDirector")
            {
                TempData["Error"] = "SOEE is locked after Director approval.";
                return RedirectToAction("Details", new { id });
            }

            // Build ViewModel
            var vm = new SOEEVM
            {
                SOEEID = soee.SOEEID,
                RefNo = soee.RefNo,
                Date = soee.Date,
                ProjectID = soee.ProjectID ?? 0,
                CustomerID = soee.CustomerID,
                CustomerName = soee.Customer != null ? soee.Customer.CustomerName : soee.CustomerName,
                MarkTo = soee.MarkTo,
                Subject = soee.Subject,
                ReferenceText = soee.ReferenceText,
                Content = soee.Content,
                Status = soee.Status,

                SOEEItems = soee.SOEEItems.Select(i => new SOEEItemVM
                {
                    ItemID = i.ItemID,
                    ServiceTypeID = i.ServiceTypeID,
                    DescriptionOfWork = i.DescriptionOfWork,
                    Quantity = i.Quantity ?? 0,
                    Unit = i.Unit,
                    UnitCost = i.UnitCost ?? 0,
                    TotalAmount = i.TotalAmount ?? 0,
                    RislRate = i.RislRate ?? 0,
                    RislAmount = i.RislAmount ?? 0,
                    CgstRate = i.CgstRate ?? 0,
                    CgstAmount = i.CgstAmount ?? 0,
                    SgstRate = i.SgstRate ?? 0,
                    SgstAmount = i.SgstAmount ?? 0,
                    GrandTotal = i.GrandTotal ?? 0
                }).ToList()
            };

            PopulateDropdowns();
            ViewBag.ServiceTypes = new SelectList(
    db.ServiceTypes.Where(s => s.IsActive)
                   .OrderBy(s => s.ServiceTypeName)
                   .ToList(),
    "ServiceTypeID",
    "ServiceTypeName"
);
            return View(vm);
        }

        // returns HTML for a single blank item row with correct index
        [HttpGet]
        public ActionResult GetBlankRow(int index)
        {
            // index for model binder
            ViewData["Index"] = index;

            // service types for dropdown
            ViewBag.ServiceTypes = new SelectList(
                db.ServiceTypes
                  .Where(s => s.IsActive)
                  .OrderBy(s => s.ServiceTypeName)
                  .ToList(),
                "ServiceTypeID",
                "ServiceTypeName"
            );

            var vm = new SOEEItemVM
            {
                Quantity = 0,
                Unit = "",
                UnitCost = 0,
                TotalAmount = 0,
                RislRate = 0,
                RislAmount = 0,
                CgstAmount = 0,
                SgstAmount = 0,
                GrandTotal = 0
            };

           
            return PartialView("_SOEEItemRow", vm);
        }


        // Read current active tax percent from TaxRate(s) table (your model uses TaxRate/TaxRates)
        private decimal GetActiveTaxPercent(string taxName)
        {
            var tr = db.TaxRates
                       .Where(t => t.TaxName == taxName && t.IsActive)
                       .OrderByDescending(t => t.EffectiveFrom)
                       .FirstOrDefault();

            return tr?.Percentage ?? 0m;
        }

        // AJAX: return project info (auto-fill customer/markto)
        [HttpPost]
        public JsonResult GetProjectInfo(int projectId)
        {
            try
            {
                var p = db.Projects.Find(projectId);
                if (p == null) return Json(new { error = "Project not found" });

                return Json(new
                {
                    projectName = p.ProjectName,
                    customerName = p.CustomerName,
                    markTo = p.MarkTo,
                    projectCost = p.ProjectCost ?? 0
                });
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }

        [HttpPost]
        public ActionResult RequestChanges(int id)
        {
            if (!UserHasRole("FinanceManager"))
                return new HttpUnauthorizedResult("Only FM can request changes.");

            var soee = db.SOEEs.Find(id);
            if (soee == null) return HttpNotFound();

            soee.Status = "Draft"; // back to OIC for editing

            db.SOEEApprovalHistories.Add(new SOEEApprovalHistory
            {
                SOEEID = id,
                Status = "ChangeRequested",
                ActionBy = User.Identity.Name,
                ActionDate = DateTime.Now,
                Remarks = "FM requested changes"
            });

            db.SaveChanges();

            TempData["Success"] = "Changes requested from OIC.";
            return RedirectToAction("Details", new { id });
        }



        [HttpGet]
        public JsonResult GetActiveProjects()
        {
            var data = db.Projects
                .Where(p => p.IsActive)
                .OrderBy(p => p.ProjectName)
                .Select(p => new {
                    p.ProjectID,
                    p.ProjectName
                })
                .ToList();

            return Json(data, JsonRequestBehavior.AllowGet);
        }



        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
