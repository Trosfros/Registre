using DAL;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Models 
{
    public class Student : Record
    {
        public string Code { get; set; }

        [Required(ErrorMessage = "Le prénom est obligatoire")]
        [RegularExpression(@"^[a-zA-ZÀ-ÿ\s\-]+$", ErrorMessage = "Le prénom ne doit pas contenir de chiffres")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Le nom est obligatoire")]
        [RegularExpression(@"^[a-zA-ZÀ-ÿ\s\-]+$", ErrorMessage = "Le nom ne doit pas contenir de chiffres")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "La date de naissance est obligatoire")]
        [DataType(DataType.Date)]

        [Range(typeof(DateTime), "1940-01-01", "2010-12-31", ErrorMessage = "La date doit être entre 1940 et 2010")]
        public DateTime BirthDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Le courriel est obligatoire")]
        [EmailAddress(ErrorMessage = "Format de courriel invalide")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Le téléphone est obligatoire")]
        [RegularExpression(@"^\(\d{3}\) \d{3}-\d{4}$", ErrorMessage = "Format requis : (000) 000-0000")]
        public string Phone { get; set; }

        
        public static string GenerateCode()
        {
            string year = DateTime.Now.Year.ToString(); 
            Random rand = new Random();
            string newCode;
            bool isUnique;

            do
            {
               
                string digits = rand.Next(10000, 99999).ToString();
                newCode = year + digits; 
                isUnique = DB.Students.ToList().All(s => s.Code != newCode);
            } while (!isUnique);

            return newCode;
        }
    }
}