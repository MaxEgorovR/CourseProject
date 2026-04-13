namespace CourseProject.Models.Requests
{
    public class CalcRequest
    {
        public double Num1 { get; set; }
        public double Num2 { get; set; }
        public string Operation { get; set; }
        public int UserId { get; set; }
    }
}
