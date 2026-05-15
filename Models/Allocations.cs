namespace Models
{
    public class Allocations
    {
        public int Id { get; set; }
        public int TeacherId { get; set; }
        public int CourseId { get; set; }
        public int Year { get; set; }

        public Course Course { get; set; }
    }
}