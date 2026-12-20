using System;

namespace HospitalManagementSystem.Models
{
    public class Invoice
    {
        public int InvoiceID { get; set; }
        public int PatientID { get; set; }
        public int? AppointmentID { get; set; }
        public string ServiceName { get; set; }
        public decimal Amount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal ChangeAmount { get; set; }
        public string PaymentStatus { get; set; }
        public DateTime InvoiceDate { get; set; }
        public string PatientName { get; set; }
    }
}
