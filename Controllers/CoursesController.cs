using DAL;
using Models;
using System;
using System.Linq;
using System.Web.Mvc;
using static Controllers.AccessControl;

namespace Controllers
{
    [UserAccess(Access.View)]
    public class CoursesController : Controller
    {
        public ActionResult List()
        {
            var allCourses = DB.Courses.ToList();

            if (Request.UrlReferrer != null && !Request.UrlReferrer.ToString().ToLower().Contains("/courses"))
            {
                Session["SearchString"] = "";
            }

            string searchString = Session["SearchString"] as string ?? "";
            if (!string.IsNullOrEmpty(searchString))
            {
                allCourses = allCourses.Where(c =>
                    c.Code.ToLower().Contains(searchString.ToLower()) ||
                    c.Title.ToLower().Contains(searchString.ToLower())
                ).ToList();
            }

            
            var groupedModel = allCourses
                .OrderBy(c => c.Session)
                .ThenBy(c => c.Code)
                .GroupBy(c => "Session " + c.Session)
                .ToList();

            return View(groupedModel);
        }

        public ActionResult GetRegistrations(int id)
        {
            var course = DB.Courses.Get(id);
            if (course == null) return HttpNotFound();

            
            foreach (var reg in course.Registrations)
            {
                reg.Student = DB.Students.Get(reg.StudentId);
            }

           
            var allocation = DB.Allocations.ToList().FirstOrDefault(a => a.CourseId == id);
            if (allocation != null)
            {
                var prof = DB.Teachers.Get(allocation.TeacherId);
                if (prof != null)
                {
                    ViewBag.ProfessorName = prof.LastName + " " + prof.FirstName;
                    ViewBag.ProfessorCode = prof.Code;
                }
            }

            return PartialView("_CourseRegistrations", course);
        }

        public ActionResult GetCourseList()
        {
            string searchString = Session["SearchString"] as string ?? "";
            var allCourses = DB.Courses.ToList();

            if (!string.IsNullOrEmpty(searchString))
            {
                allCourses = allCourses.Where(c =>
                    c.Code.ToLower().Contains(searchString.ToLower()) ||
                    c.Title.ToLower().Contains(searchString.ToLower())
                ).ToList();
            }

            var groupedModel = allCourses
                .OrderBy(c => c.Session)
                .ThenBy(c => c.Code)
                .GroupBy(c => "Session " + c.Session)
                .ToList();

            return PartialView("_CourseList", groupedModel);
        }

        public ActionResult Details(int id)
        {
            var course = DB.Courses.Get(id);
            if (course == null) return HttpNotFound();

            
            foreach (var reg in course.Registrations)
            {
                reg.Student = DB.Students.Get(reg.StudentId);
            }

           
            var allocation = DB.Allocations.ToList().FirstOrDefault(a => a.CourseId == id);

            if (allocation != null)
            {
                var prof = DB.Teachers.Get(allocation.TeacherId);
                if (prof != null)
                {
                    ViewBag.ProfessorName = prof.LastName + " " + prof.FirstName;
                   
                    ViewBag.ProfessorCode = prof.Code;
                }
            }
            else
            {
                ViewBag.ProfessorName = "Aucun professeur assigné";
                ViewBag.ProfessorCode = null;
            }

            ViewBag.IsOwner = true;
            return View(course);
        }

        public ActionResult ToggleSearch()
        {
            
            if (Session["Search"] == null)
                Session["Search"] = true;
            else
                Session["Search"] = !(bool)Session["Search"];

            return RedirectToAction("List");
        }

        // GET
        [UserAccess(Models.Access.Write)]
        public ActionResult Edit(int id)
        {
            var course = DB.Courses.Get(id);
            if (course == null) return HttpNotFound();

            return View(course);
        }

        // POST
        [HttpPost]
        [UserAccess(Models.Access.Write)]
        public ActionResult Edit(Models.Course course)
        {
            if (ModelState.IsValid)
            {
                DB.Courses.Update(course);
                return RedirectToAction("Details", new { id = course.Id });
            }
            return View(course);
        }

        // GET: Courses/Create
        [UserAccess(Models.Access.Write)]
        
        public ActionResult Create()
        {
            
            var defaultCourse = new Models.Course
            {
                Session = 1,             
                Code = "420-KBA-LG",     
                Title = "Nouveau cours"   
            };

            return View(defaultCourse); 
        }

        // POST: Courses/Create
        [HttpPost]
        [UserAccess(Models.Access.Write)]
        public ActionResult Create(Models.Course course)
        {
            if (ModelState.IsValid)
            {
                DB.Courses.Add(course);
                return RedirectToAction("List");
            }
            return View(course);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [UserAccess(Models.Access.Write)]
        public ActionResult DeleteConfirmed(int id)
        {
            var course = DB.Courses.Get(id);
            if (course != null)
            {
               
                var registrations = DB.Registrations.ToList().Where(r => r.CourseId == id).ToList();
                foreach (var reg in registrations)
                {
                    DB.Registrations.Delete(reg.Id);
                }

                
                var allocations = DB.Allocations.ToList().Where(a => a.CourseId == id).ToList();
                foreach (var alloc in allocations)
                {
                    DB.Allocations.Delete(alloc.Id);
                }

               
                DB.Courses.Delete(id);
            }
            return RedirectToAction("List");
        }

    }
}