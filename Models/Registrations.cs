using DAL;
using Newtonsoft.Json;

namespace Models
{
    public class Registration : Record
    {
        public int StudentId { get; set; }
        public int CourseId { get; set; }
        public int Year { get; set; }

        [JsonIgnore]
        public virtual Student Student { get; set; }

        [JsonIgnore]
        public virtual Course Course { get; set; }

        [JsonIgnore]
        public bool IsNextSession
        {
            get
            {
                return Year == NextSession.Year;
            }
        }
    }
}