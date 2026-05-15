using System;

namespace Models
{
    public static class NextSession
    {
        // On ajoute une variable privée pour stocker la date choisie
        private static DateTime? _currentDate;

        public static DateTime CurrentDate
        {
            get { return _currentDate ?? DateTime.Now; }
            set { _currentDate = value; }
        }

        public static int Year
        {
            get { return CurrentDate.Year; }
        }

        // Renvoie 1 pour Automne, 2 pour Hiver
        public static int[] ValidSessions
        {
            get { return new int[] { 1, 2 }; }
        }
    }
}