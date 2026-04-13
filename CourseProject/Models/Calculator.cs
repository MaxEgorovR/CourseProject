using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Collections.Specialized.BitVector32;

namespace CourseProject.Models
{
    public class Calculator()
    {
        public double num = 0;
        public string[] newHistory = new string[3];
        public List<string[]> oldHistory = new List<string[]>();

        public double Reset()
        {
            num = 0;
            return num;
        }

        public double GetNum()
        {
            return num;
        }

        public void SetNewHistory(double num1, double num2, char action)
        {
            newHistory[0] = num1.ToString();
            newHistory[1] = action.ToString();
            newHistory[2] = num2.ToString();
        }

        public void SetAllHistory(double num1, double num2, char action)
        {
            SetNewHistory(num1, num2, action);
            oldHistory.Add(new string[] { newHistory[0], newHistory[1], newHistory[2] });
        }

        public void PrintNewHistory()
        {
            Console.WriteLine("Last action:\n" +
                $"{newHistory[0]} {newHistory[1]} {newHistory[2]} = " +
                $"{Calc(
                    double.Parse(newHistory[0]),
                    double.Parse(newHistory[2]),
                    char.Parse(newHistory[1]))}");
        }

        public void PrintOldHistory()
        {
            Console.WriteLine("All actions:");
            foreach (var history in oldHistory)
            {
                Console.WriteLine("" +
                    $"{history[0]} {history[1]} {history[2]} = " +
                    $"{CalcNH(
                        double.Parse(history[0]),
                        double.Parse(history[2]),
                        char.Parse(history[1]))}");
            }
        }

        public double Calc(double num1, double num2, char action)
        {
            SetAllHistory(num1, num2, action);
            double result = 0;
            switch (action)
            {
                case '+':
                    result = Sum(num1, num2);
                    break;
                case '-':
                    result = Minus(num1, num2);
                    break;
                case '*':
                    result = Multiply(num1, num2);
                    break;
                case '/':
                    result = Divide(num1, num2);
                    break;
                case '%':
                    result = Remainder(num1, num2);
                    break;
            }

            return result;
        }

        public double CalcNH(double num1, double num2, char action)
        {
            double result = 0;
            switch (action)
            {
                case '+':
                    result = Sum(num1, num2);
                    break;
                case '-':
                    result = Minus(num1, num2);
                    break;
                case '*':
                    result = Multiply(num1, num2);
                    break;
                case '/':
                    result = Divide(num1, num2);
                    break;
                case '%':
                    result = Remainder(num1, num2);
                    break;
            }

            return result;
        }

        public double Sum(double num1, double num2)
        {
            return num1 + num2;
        }

        public double Sum(double num1)
        {
            SetAllHistory(num, num1, '+');
            num += num1;

            return num;
        }

        public double Minus(double num1, double num2)
        {
            return num1 - num2;
        }

        public double Minus(double num1)
        {
            SetAllHistory(num, num1, '-');
            num -= num1;

            return num;
        }

        public double Multiply(double num1, double num2)
        {
            return num1 * num2;
        }

        public double Multiply(double num1)
        {
            SetAllHistory(num, num1, '*');
            num *= num1;

            return num;
        }

        public double Divide(double num1, double num2)
        {
            return num1 / num2;
        }

        public double Divide(double num1)
        {
            SetAllHistory(num, num1, '/');
            if (num1 == 0)
            {
                throw new ArgumentException("Devide by zero exception");
            }
            num /= num1;

            return num;
        }

        public double Remainder(double num1, double num2)
        {
            return num1 % num2;
        }

        public double Remainder(double num1)
        {
            SetAllHistory(num, num1, '%');
            if (num1 == 0)
            {
                throw new ArgumentException("Devide by zero exception");
            }
            num %= num1;

            return num;
        }
    }
}
