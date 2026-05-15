using DAL;
using System;
using System.ComponentModel.DataAnnotations;

namespace Models
{
    public class Teacher : Record
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le prénom est obligatoire")]
        [Display(Name = "Prénom")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Le nom est obligatoire")]
        [Display(Name = "Nom")]
        public string LastName { get; set; }
        public string Code { get; set; }
        public string StartDate { get; set; }

        [Required(ErrorMessage = "L'adresse courriel est obligatoire")]
        [EmailAddress(ErrorMessage = "Format de courriel invalide")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Le numéro de téléphone est obligatoire")]
        public string Phone { get; set; }
        public string Avatar { get; set; }

        
        public string Title => FirstName + " " + LastName;
    }
}