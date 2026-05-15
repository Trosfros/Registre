using DAL;
using Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using static Controllers.AccessControl;

namespace Controllers
{
    [UserAccess(Access.View)]
    public class StudentsController : Controller
    {
        public ActionResult List()
        {
           
            if (Request.UrlReferrer != null && !Request.UrlReferrer.ToString().ToLower().Contains("/students"))
            {
                Session["SearchString"] = "";
                Session["SearchYear"] = "";
            }

            string searchString = Session["SearchString"] as string ?? "";
            string searchYear = Session["SearchYear"] as string ?? ""; 

            var allStudents = DB.Students.ToList();

            
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.ToLower();
                allStudents = allStudents.Where(s =>
                    (s.FirstName != null && s.FirstName.ToLower().Contains(searchString)) ||
                    (s.LastName != null && s.LastName.ToLower().Contains(searchString)) ||
                    (s.Code != null && s.Code.ToLower().Contains(searchString))
                ).ToList();
            }

            
            if (!string.IsNullOrWhiteSpace(searchYear))
            {
                allStudents = allStudents.Where(s =>
                    s.Code != null && s.Code.StartsWith(searchYear)
                ).ToList();
            }

         
            var groupedModel = allStudents
                .GroupBy(s => !string.IsNullOrEmpty(s.Code) && s.Code.Length >= 4
                              ? s.Code.Substring(0, 4)
                              : "Inconnu")
                .OrderByDescending(g => g.Key);

            return View(groupedModel);
        }

        [UserAccess(Access.Write)]
        public ActionResult Create()
        {
           
            var student = new Student();

            ViewBag.GeneratedCode = Student.GenerateCode();

            
            return View(student);
        }

        [HttpPost]
        [UserAccess(Access.Write)]
        public ActionResult Create(Student student)
        {
            if (ModelState.IsValid)
            {
              
                student.Code = Student.GenerateCode();
                DB.Students.Add(student);
                return RedirectToAction("List");
            }

           
            if (string.IsNullOrEmpty(student.Code))
            {
                student.Code = Student.GenerateCode();
            }
            ViewBag.GeneratedCode = student.Code;

            return View(student);
        }

        public ActionResult Details(string id)
        {
            var student = DB.Students.ToList().FirstOrDefault(s => s.Code == id);
            if (student == null) return RedirectToAction("List");

            ViewBag.Title = "Étudiant - Détails";
            ViewBag.IsOwner = true;
            Session["currentMediaTitle"] = student.FirstName + " " + student.LastName;

            return View(student);
        }

        [UserAccess(Access.Write)]
        public ActionResult Edit(string id)
        {
            var student = DB.Students.ToList().FirstOrDefault(s => s.Code == id);
            if (student == null) return HttpNotFound();

            Session["CurrentMediaId"] = student.Code;
            ViewBag.Title = "Étudiant - Modification";
            ViewBag.IsOwner = true;

            string currentSession = Session["session"] as string ?? "Automne";

            var registeredCourseIds = DB.Registrations.ToList()
                .Where(r => r.StudentId == student.Id)
                .Select(r => r.CourseId)
                .ToList();

            var selectedCourses = DB.Courses.ToList()
                .Where(c => registeredCourseIds.Contains(c.Id))
                .ToList();

            var availableCourses = DB.Courses.ToList();
            if (currentSession == "Automne")
                availableCourses = availableCourses.Where(c => c.Session % 2 != 0).ToList();
            else
                availableCourses = availableCourses.Where(c => c.Session % 2 == 0).ToList();

            ViewBag.SelectedCourses = selectedCourses;
            ViewBag.AvailableCourses = availableCourses
                .Where(c => !selectedCourses.Any(sc => sc.Id == c.Id))
                .ToList();

            return View(student);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [UserAccess(Access.Write)]
        public ActionResult Edit(string id, Models.Student student, string[] selectedCourses)
        {
            var studentInDb = DB.Students.ToList().FirstOrDefault(s => s.Code == id);
            if (studentInDb == null) return HttpNotFound();

            if (ModelState.IsValid)
            {
                studentInDb.FirstName = student.FirstName;
                studentInDb.LastName = student.LastName;
                studentInDb.Email = student.Email;
                studentInDb.Phone = student.Phone;
                studentInDb.BirthDate = student.BirthDate;

              
                var oldRegistrations = DB.Registrations.ToList()
                                         .Where(r => r.StudentId == studentInDb.Id)
                                         .ToList();

                // 2. Nettoyage
                foreach (var reg in oldRegistrations)
                {
                    DB.Registrations.Delete(reg.Id);
                }

                // 3. Réinscription avec conservation de l'année
                if (selectedCourses != null)
                {
                    int sessionYear = (int?)Session["year"] ?? DateTime.Now.Year;

                    foreach (var courseStr in selectedCourses)
                    {
                        if (int.TryParse(courseStr, out int courseId))
                        {
                            var existingReg = oldRegistrations.FirstOrDefault(r => r.CourseId == courseId);

                            
                            int yearToSave = (existingReg != null) ? existingReg.Year : sessionYear;

                            DB.Registrations.Add(new Models.Registration
                            {
                                StudentId = studentInDb.Id,
                                CourseId = courseId,
                                Year = yearToSave
                            });
                        }
                    }
                }

                return RedirectToAction("Details", new { id = studentInDb.Code });
            }

            // Gestion de l'erreur de validation 
            string currentSess = Session["session"] as string ?? "Automne";
            var selectedIds = selectedCourses != null ? selectedCourses.Select(int.Parse).ToList() : new List<int>();
            var selectedList = DB.Courses.ToList().Where(c => selectedIds.Contains(c.Id)).ToList();
            var availableList = DB.Courses.ToList();

            if (currentSess == "Automne") availableList = availableList.Where(c => c.Session % 2 != 0).ToList();
            else availableList = availableList.Where(c => c.Session % 2 == 0).ToList();

            ViewBag.SelectedCourses = selectedList;
            ViewBag.AvailableCourses = availableList.Where(c => !selectedList.Any(sc => sc.Id == c.Id)).ToList();

            return View(student);
        }

        [UserAccess(Access.Write)]
        public ActionResult SetYear()
        {
            ViewBag.Year = NextSession.Year;
            ViewBag.Session = NextSession.ValidSessions.Contains(1) ? "Automne" : "Hiver";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetYear(int year, string session)
        {
            int month = (session == "Automne") ? 9 : 1;
            Models.NextSession.CurrentDate = new DateTime(year, month, 1);

            
            Session["year"] = year;
            Session["session"] = session;

            return RedirectToAction("List");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [UserAccess(Access.Write)]
        public ActionResult Delete(string id)
        {
            var student = DB.Students.ToList().FirstOrDefault(s => s.Code == id);

            if (student != null)
            {
                
                var registrations = DB.Registrations.ToList().Where(r => r.StudentId == student.Id).ToList();
                foreach (var reg in registrations)
                {
                    DB.Registrations.Delete(reg.Id);
                }

                // Supprimer l'étudiant
                DB.Students.Delete(student.Id);
            }

            return RedirectToAction("List");
        }

        public ActionResult GetStudentList(string searchString, string searchYear)
        {
         
            if (searchString != null) Session["SearchString"] = searchString;
            if (searchYear != null) Session["SearchYear"] = searchYear;

            string searchStr = Session["SearchString"] as string ?? "";
            string searchY = Session["SearchYear"] as string ?? "";

            var allStudents = DB.Students.ToList();

          
            if (!string.IsNullOrWhiteSpace(searchStr))
            {
                string lowerSearch = searchStr.ToLower();
                allStudents = allStudents.Where(s =>
                    (s.FirstName != null && s.FirstName.ToLower().Contains(lowerSearch)) ||
                    (s.LastName != null && s.LastName.ToLower().Contains(lowerSearch)) ||
                    (s.Code != null && s.Code.ToLower().Contains(lowerSearch))
                ).ToList();
            }

          
            if (!string.IsNullOrWhiteSpace(searchY))
            {
                allStudents = allStudents.Where(s =>
                    s.Code != null && s.Code.StartsWith(searchY)
                ).ToList();
            }

            var groupedModel = allStudents
                .GroupBy(s => !string.IsNullOrEmpty(s.Code) && s.Code.Length >= 4
                              ? s.Code.Substring(0, 4)
                              : "Inconnu")
                .OrderByDescending(g => g.Key);

            return PartialView("_StudentList", groupedModel);
        }


        public ActionResult ToggleSearch()
        {
            if (Session["Search"] == null) Session["Search"] = true;
            else Session["Search"] = !(bool)Session["Search"];

            return RedirectToAction("List");
        }

        [HttpPost]
        public ActionResult Search(string searchString, string searchYear)
        {
            Session["SearchString"] = searchString ?? "";
            Session["SearchYear"] = searchYear ?? "";

            if (Request.IsAjaxRequest())
            {
           
                return GetStudentList(searchString, searchYear);
            }

            return RedirectToAction("List");
        }

        
        public ActionResult GetStudentProfile(int id)
        {
            var student = DB.Students.Get(id);
            if (student == null) return HttpNotFound();
            return PartialView("_StudentProfile", student);
        }

     
        public ActionResult GetStudentCourses(int id)
        {
            var student = DB.Students.Get(id);
            if (student == null) return HttpNotFound();

          
            var studentInscriptions = DB.Registrations.ToList()
                                         .Where(r => r.StudentId == id)
                                         .ToList();

           
            foreach (var reg in studentInscriptions)
            {
                reg.Course = DB.Courses.Get(reg.CourseId);
            }

           
            ViewBag.Inscriptions = studentInscriptions;

            return PartialView("_StudentCourses", student);
        }
    }
}