using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Helpers
{
    public static class ReceiptPrinter
    {
        public static void Print(Invoice invoice)
        {
            using (PrintDocument document = new PrintDocument())
            {
                document.DocumentName = "Invoice #" + invoice.InvoiceID;
                document.PrintPage += delegate(object sender, PrintPageEventArgs e)
                {
                    DrawInvoice(e.Graphics, invoice);
                    e.HasMorePages = false;
                };

                using (PrintDialog dialog = new PrintDialog())
                {
                    dialog.Document = document;
                    dialog.UseEXDialog = true;
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        document.Print();
                    }
                }
            }
        }

        private static void DrawInvoice(Graphics graphics, Invoice invoice)
        {
            float y = 20;
            float left = 20;
            using (Font titleFont = new Font("Segoe UI", 12F, FontStyle.Bold))
            using (Font normalFont = new Font("Segoe UI", 9F))
            using (Font boldFont = new Font("Segoe UI", 9F, FontStyle.Bold))
            {
                graphics.DrawString("Hospital Management System", titleFont, Brushes.Black, left, y);
                y += 30;
                graphics.DrawString("Invoice: #" + invoice.InvoiceID, normalFont, Brushes.Black, left, y);
                y += 18;
                graphics.DrawString("Patient: " + invoice.PatientName, normalFont, Brushes.Black, left, y);
                y += 18;
                graphics.DrawString("Service: " + invoice.ServiceName, normalFont, Brushes.Black, left, y);
                y += 18;
                graphics.DrawString("Date: " + invoice.InvoiceDate.ToString("dd.MM.yyyy HH:mm"), normalFont, Brushes.Black, left, y);
                y += 24;
                graphics.DrawString("Amount: " + MoneyFormatter.Format(invoice.Amount), boldFont, Brushes.Black, left, y);
                y += 18;
                graphics.DrawString("Paid: " + MoneyFormatter.Format(invoice.PaidAmount), normalFont, Brushes.Black, left, y);
                y += 18;
                graphics.DrawString("Change: " + MoneyFormatter.Format(invoice.ChangeAmount), normalFont, Brushes.Black, left, y);
                y += 18;
                graphics.DrawString("Status: " + invoice.PaymentStatus, normalFont, Brushes.Black, left, y);
            }
        }
    }
}
