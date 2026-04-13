namespace CourseProject.Models.DB
{
    public class ApplicationForm
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Comment { get; set; }
        public string Status { get; set; } = "Новая";
    }
}
