using DAL;
using Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using static Controllers.AccessControl;

namespace Controllers
{
    [UserAccess(Access.View)]
    public class ProfsController : Controller
    {
        // Action pour ouvrir/fermer la barre de recherche
        public ActionResult ToggleSearch()
        {
            if (Session["Search"] == null) Session["Search"] = true;
            else Session["Search"] = !(bool)Session["Search"];

            return RedirectToAction("List");
        }

        // Action List modifiée pour filtrer
        public ActionResult List()
        {
            if (Request.UrlReferrer != null && !Request.UrlReferrer.ToString().ToLower().Contains("/profs"))
            {
                Session["SearchString"] = "";
            }

            string searchString = Session["SearchString"] as string ?? "";
            var query = DB.Teachers.ToList().OrderBy(t => t.LastName).AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.ToLower();
                query = query.Where(t =>
                    t.FirstName.ToLower().Contains(searchString) ||
                    t.LastName.ToLower().Contains(searchString) ||
                    t.Code.ToLower().Contains(searchString)
                ).AsQueryable();
            }

            return View(query.ToList());
        }

        public ActionResult GetTeacherList()
        {
            string searchString = Session["SearchString"] as string ?? "";
            var query = DB.Teachers.ToList().OrderBy(t => t.LastName).AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.ToLower();
                query = query.Where(t =>
                    t.FirstName.ToLower().Contains(searchString) ||
                    t.LastName.ToLower().Contains(searchString) ||
                    t.Code.ToLower().Contains(searchString)
                ).AsQueryable();
            }

            
            return PartialView("_TeacherList", query.ToList());
        }

        // DETAILS
        public ActionResult Details(string id)
        {
            
            var teacher = DB.Teachers.ToList().FirstOrDefault(t => t.Code == id);
            if (teacher == null) return HttpNotFound();

            var allocatedCourseIds = DB.Allocations.ToList()
                .Where(a => a.TeacherId == teacher.Id && a.Year == 2026)
                .Select(a => a.CourseId)
                .ToList();

            
            ViewBag.Courses = DB.Courses.ToList()
                .Where(c => allocatedCourseIds.Contains(c.Id))
                .OrderBy(c => c.Caption)
                .ToList();

            ViewBag.IsOwner = true;
            return View(teacher);
        }

        // CREATE (GET)
        [UserAccess(Access.Write)]
        public ActionResult Create()
        {
            return View(new Models.Teacher());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [UserAccess(Access.Write)]
        public ActionResult Create(Models.Teacher teacher, HttpPostedFileBase AvatarUpload)
        {
            if (ModelState.IsValid)
            {
             
                if (AvatarUpload != null && AvatarUpload.ContentLength > 0)
                {
                    var fileName = Path.GetFileName(AvatarUpload.FileName);
                    var path = Path.Combine(Server.MapPath("~/Content/UI-Images/"), fileName);
                    AvatarUpload.SaveAs(path);
                    teacher.Avatar = "~/Content/UI-Images/" + fileName;
                }
                else
                {
                   
                    teacher.Avatar = "~/Content/UI-Images/user.png";
                }

                DB.Teachers.Add(teacher);
                return RedirectToAction("List");
            }

            return View(teacher);
        }

        // GET
        [UserAccess(Access.Write)]
        public ActionResult Edit(int id)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            var teacher = DB.Teachers.Get(id);
            if (teacher == null) return HttpNotFound();

            
            var sessionName = Session["session"]?.ToString() ?? "Hiver";
            var rawYear = Session["year"];
            int selectedYear = 2026;

            if (rawYear != null)
            {
               
                if (rawYear is int) selectedYear = (int)rawYear;
                else int.TryParse(rawYear.ToString(), out selectedYear);
            }

            ViewBag.SessionComplete = sessionName + " " + selectedYear;
            bool isAutomne = sessionName.Contains("Automne");

            
            var allCourses = DB.Courses.ToList()
                .Where(c => isAutomne ? (c.Session % 2 != 0) : (c.Session % 2 == 0))
                .OrderBy(c => c.Code)
                .ToList();

            
            var currentIds = DB.Allocations.ToList()
                                .Where(a => a.TeacherId == id && a.Year == selectedYear)
                                .Select(a => a.CourseId)
                                .ToList();

            ViewBag.SelectedCourses = allCourses.Where(c => currentIds.Contains(c.Id)).ToList();
            ViewBag.AvailableCourses = allCourses.Where(c => !currentIds.Contains(c.Id)).ToList();

            return View(teacher);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [UserAccess(Access.Write)]
        public ActionResult Edit(Teacher teacher, string[] selectedCourses, HttpPostedFileBase AvatarUpload)
        {
            if (ModelState.IsValid)
            {
               
                if (AvatarUpload != null && AvatarUpload.ContentLength > 0)
                {
                    string fileName = Path.GetFileName(AvatarUpload.FileName);
                   
                    string path = Path.Combine(Server.MapPath("~/Content/UI-Images/"), fileName);
                    AvatarUpload.SaveAs(path);

                  
                    teacher.Avatar = "~/Content/UI-Images/" + fileName;
                }

             
                var sessionName = Session["session"]?.ToString() ?? "Hiver";
                var rawYear = Session["year"];
                int currentYear = 2026;

                
                if (rawYear != null)
                {
                    if (rawYear is int) currentYear = (int)rawYear;
                    else int.TryParse(rawYear.ToString(), out currentYear);
                }

                bool isAutomne = sessionName.Contains("Automne");

               
                var allocationsToDelete = DB.Allocations.ToList()
                    .Where(a => a.TeacherId == teacher.Id && a.Year == currentYear)
                    .Where(a => {
                        var course = DB.Courses.Get(a.CourseId);
                        if (course == null) return false; 
                        return isAutomne ? (course.Session % 2 != 0) : (course.Session % 2 == 0);
                    })
                    .ToList();

                foreach (var alloc in allocationsToDelete)
                {
                    DB.Allocations.Delete(alloc.Id);
                }

            
                if (selectedCourses != null)
                {
                    foreach (var courseId in selectedCourses)
                    {
                        DB.Allocations.Add(new Models.Allocations
                        {
                            TeacherId = teacher.Id,
                            CourseId = int.Parse(courseId),
                            Year = currentYear 
                        });
                    }
                }

                
                DB.Teachers.Update(teacher);

                return RedirectToAction("List");
            }

          
            var sName = Session["session"]?.ToString() ?? "Hiver";
            var rYear = Session["year"];
            int yearFail = 2026;
            if (rYear != null)
            {
                if (rYear is int) yearFail = (int)rYear;
                else int.TryParse(rYear.ToString(), out yearFail);
            }

            ViewBag.SessionComplete = sName + " " + yearFail;
            bool isAutomneFail = sName.Contains("Automne");

            var allCourses = DB.Courses.ToList()
                .Where(c => isAutomneFail ? (c.Session % 2 != 0) : (c.Session % 2 == 0))
                .OrderBy(c => c.Code).ToList();

            var currentIds = DB.Allocations.ToList()
                                .Where(a => a.TeacherId == teacher.Id && a.Year == yearFail)
                                .Select(a => a.CourseId).ToList();

            ViewBag.SelectedCourses = allCourses.Where(c => currentIds.Contains(c.Id)).ToList();
            ViewBag.AvailableCourses = allCourses.Where(c => !currentIds.Contains(c.Id)).ToList();

            return View(teacher);
        }

        public ActionResult GetProfProfile(int id)
        {
            var prof = DB.Teachers.Get(id);
            if (prof == null) return HttpNotFound();
            return PartialView("_ProfProfile", prof);
        }

        public ActionResult GetProfAllocations(int id)
        {
            var teacher = DB.Teachers.Get(id);
            if (teacher == null) return HttpNotFound();

            var allocations = DB.Allocations.ToList()
                                 .Where(a => a.TeacherId == id)
                                 .ToList();

            foreach (var alloc in allocations)
            {
                alloc.Course = DB.Courses.Get(alloc.CourseId);
            }

          
            return PartialView("_ProfAllocations", allocations);
        }

        // DELETE (POST) 
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [UserAccess(Access.Admin)]
        public ActionResult DeleteConfirmed(int id) 
        {
           
            var teacherAllocations = DB.Allocations.ToList().Where(a => a.TeacherId == id).ToList();
            foreach (var alloc in teacherAllocations)
            {
                DB.Allocations.Delete(alloc.Id);
            }

            // Supprimer le prof
            DB.Teachers.Delete(id);
            return RedirectToAction("List");
        }
    }
}