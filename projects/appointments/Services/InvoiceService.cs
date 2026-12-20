using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using HospitalManagementSystem.DataAccess;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services
{
    public class InvoiceService
    {
        public IList<Invoice> GetAll()
        {
            List<Invoice> items = new List<Invoice>();
            const string sql = @"
SELECT i.InvoiceID, i.PatientID, i.AppointmentID, i.ServiceName, i.Amount, i.PaidAmount, i.ChangeAmount, i.PaymentStatus, i.InvoiceDate,
       p.FirstName + N' ' + p.LastName AS PatientName
FROM dbo.Invoices i
INNER JOIN dbo.Patients p ON p.PatientID = i.PatientID
ORDER BY i.InvoiceDate DESC";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(new Invoice
                    {
                        InvoiceID = reader.GetInt32Value("InvoiceID"),
                        PatientID = reader.GetInt32Value("PatientID"),
                        AppointmentID = reader.GetNullableInt32("AppointmentID"),
                        ServiceName = reader.GetStringValue("ServiceName"),
                        Amount = reader.GetDecimalValue("Amount"),
                        PaidAmount = reader.GetDecimalValue("PaidAmount"),
                        ChangeAmount = reader.GetDecimalValue("ChangeAmount"),
                        PaymentStatus = reader.GetStringValue("PaymentStatus"),
                        InvoiceDate = reader.GetDateTimeValue("InvoiceDate"),
                        PatientName = reader.GetStringValue("PatientName")
                    });
                }
            }

            return items;
        }

        public void Save(Invoice invoice)
        {
            invoice.ChangeAmount = invoice.PaidAmount > invoice.Amount ? invoice.PaidAmount - invoice.Amount : 0;
            invoice.PaymentStatus = invoice.PaidAmount <= 0 ? "Unpaid" : (invoice.PaidAmount < invoice.Amount ? "Partially Paid" : "Paid");

            if (invoice.InvoiceID == 0)
            {
                Database.ExecuteNonQuery(@"
INSERT INTO dbo.Invoices (PatientID, AppointmentID, ServiceName, Amount, PaidAmount, ChangeAmount, PaymentStatus)
VALUES (@PatientID, @AppointmentID, @ServiceName, @Amount, @PaidAmount, @ChangeAmount, @PaymentStatus)",
                    Database.Parameter("@PatientID", invoice.PatientID),
                    Database.Parameter("@AppointmentID", invoice.AppointmentID),
                    Database.Parameter("@ServiceName", invoice.ServiceName),
                    Database.Parameter("@Amount", invoice.Amount),
                    Database.Parameter("@PaidAmount", invoice.PaidAmount),
                    Database.Parameter("@ChangeAmount", invoice.ChangeAmount),
                    Database.Parameter("@PaymentStatus", invoice.PaymentStatus));
            }
            else
            {
                Database.ExecuteNonQuery(@"
UPDATE dbo.Invoices
SET PatientID=@PatientID, AppointmentID=@AppointmentID, ServiceName=@ServiceName, Amount=@Amount, PaidAmount=@PaidAmount, ChangeAmount=@ChangeAmount, PaymentStatus=@PaymentStatus
WHERE InvoiceID=@InvoiceID",
                    Database.Parameter("@InvoiceID", invoice.InvoiceID),
                    Database.Parameter("@PatientID", invoice.PatientID),
                    Database.Parameter("@AppointmentID", invoice.AppointmentID),
                    Database.Parameter("@ServiceName", invoice.ServiceName),
                    Database.Parameter("@Amount", invoice.Amount),
                    Database.Parameter("@PaidAmount", invoice.PaidAmount),
                    Database.Parameter("@ChangeAmount", invoice.ChangeAmount),
                    Database.Parameter("@PaymentStatus", invoice.PaymentStatus));
            }
        }
    }
}
