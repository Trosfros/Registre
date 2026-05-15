using DAL;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Models
{
    public class Course : Record
    {
        [Required(ErrorMessage = "Le sigle est obligatoire")]
        [RegularExpression(@"^\d{3}-[A-Z0-9]{3}(-[A-Z0-9]{2})?$", ErrorMessage = "Format invalide (ex: 420-KBA-LG)")]
        public string Code { get; set; }

        [Required(ErrorMessage = "Le titre est obligatoire")]
        [StringLength(100, ErrorMessage = "Le titre est trop long")]
        public string Title { get; set; }

        [Required(ErrorMessage = "La session est obligatoire")]
        [Range(1, 6, ErrorMessage = "La session doit être entre 1 et 6")]
        public int Session { get; set; }

        [JsonIgnore]
        public string Caption => $"[{Session}] {Code} {Title}";

        [JsonIgnore]
        public List<Registration> Registrations => DB.Registrations.ToList().Where(r => r.CourseId == Id).ToList();

        [JsonIgnore]
        public List<Student> Students
        {
            get
            {
                var students = new List<Student>();
                foreach (var registration in Registrations.OrderBy(r => r.Student.LastName).ThenBy(r => r.Student.FirstName))
                {
                    students.Add(registration.Student);
                }
                return students;
            }
        }
    }
}