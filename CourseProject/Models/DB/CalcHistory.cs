namespace CourseProject.Models.DB
{
    public class CalcHistory
    {
        public int Id { get; set; }
        public int UserId { get; set; }

        public string Expression { get; set; }

        public double Result { get; set; }
    }
}
