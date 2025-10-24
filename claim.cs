using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


public class Claim
{
    public string ClaimId { get; set; }
    public string Description { get; set; }
    public string Status { get; set; }
    public string DocumentName { get; set; }
    public string LecturerName { get; set; }
    public double HoursWorked { get; set; }
    public decimal HourlyRate { get; set; }
    public string AdditionalNotes { get; set; }
    public DateTime SubmissionDate { get; set; }
    public string FilePath { get; set; }

    // Calculated property for total amount
    public decimal TotalAmount => (decimal)HoursWorked * HourlyRate;
}
