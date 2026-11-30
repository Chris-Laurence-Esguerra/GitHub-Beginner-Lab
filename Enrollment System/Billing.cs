using System;
using System.Collections.Generic;

namespace Enrollment_System
{
    public static class Billing
    {
        public const decimal TuitionFee = 16500m;
        public const decimal MiscFee = 3500m;
        public const decimal OtherFees = 1500m;
        public const decimal RegistrationFee = 1000m;

        public static decimal Total
        {
            get { return TuitionFee + MiscFee + OtherFees + RegistrationFee; }   // 22,500
        }

        public const string PlanFull = "Full payment";
        public const string PlanLowMonthlyDp = "Low Monthly-DP";   // malaki DP (8,000), maliit monthly
        public const string PlanLowDpMonthly = "Low DP-Monthly";   // maliit DP (5,000), malaki monthly

        public const int InstallmentCount = 10;   // Sept hanggang June
        public const int FirstDueMonth = 9;
        public const int DueDay = 15;

        public static decimal UponEnrollment(string plan)
        {
            if (plan == PlanLowMonthlyDp) return 8000m;
            if (plan == PlanLowDpMonthly) return 5000m;
            return Total;
        }

        public class Item
        {
            public int No;
            public string Description;
            public DateTime DueDate;
            public decimal Amount;
        }

        // Kapareho ng logic ng dbo.usp_BuildSchedule (para sa preview bago i-save)
        public static List<Item> Schedule(string plan, DateTime enrolled, DateTime syStart)
        {
            List<Item> list = new List<Item>();
            decimal upon = UponEnrollment(plan);
            list.Add(new Item { No = 0, Description = "Upon enrollment", DueDate = enrolled, Amount = upon });
            if (plan == PlanFull) return list;

            decimal rest = Total - upon;
            decimal monthly = Math.Round(rest / InstallmentCount, 2);
            DateTime first = new DateTime(syStart.Year, FirstDueMonth, DueDay);
            if (first <= enrolled)
                first = new DateTime(enrolled.Year, enrolled.Month, DueDay).AddMonths(1);

            for (int i = 1; i <= InstallmentCount; i++)
            {
                list.Add(new Item
                {
                    No = i,
                    Description = "Installment " + i,
                    DueDate = first.AddMonths(i - 1),
                    Amount = (i == InstallmentCount) ? rest - monthly * (InstallmentCount - 1) : monthly
                });
            }
            return list;
        }
    }
}
