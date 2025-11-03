using ClosedXML.Excel;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using u24625443_HW03.Models;
using u24625443_HW03.ViewModels;

namespace u24625443_HW03.Controllers
{
    public class ReportController : Controller
    {
        private readonly BikeStoresEntities dbContext = new BikeStoresEntities();
        private readonly string reportArchivePath = "~/Reports/Archive/";

        public ReportController()
        {
            try
            {
                var physicalArchivePath = System.Web.Hosting.HostingEnvironment.MapPath(reportArchivePath);
                if (!Directory.Exists(physicalArchivePath))
                {
                    Directory.CreateDirectory(physicalArchivePath);
                }
            }
            catch (Exception)
            {

            }
        }

        // ==================== INDEX ====================
        public async Task<ActionResult> Index(string reportType = "popular")
        {
            var reportViewModel = new ReportViewModel
            {
                ReportType = reportType,
                ArchivedDocuments = LoadArchivedReports()
            };

            switch (reportType)
            {
                case "popular":
                    reportViewModel.PopularProducts = await GeneratePopularProductsReportAsync();
                    break;
                case "sales":
                    reportViewModel.SalesFrequency = await GenerateSalesFrequencyReportAsync();
                    break;
                case "customer":
                    reportViewModel.CustomerRanking = await GenerateCustomerRankingReportAsync();
                    break;
                case "staff":
                    reportViewModel.StaffRanking = await GenerateStaffRankingReportAsync();
                    break;
                case "store":
                    reportViewModel.StoreRanking = await GenerateStoreRankingReportAsync();
                    break;
                case "duration":
                    reportViewModel.DurationAnalysis = await GenerateDurationAnalysisReportAsync();
                    break;
            }

            return View(reportViewModel);
        }

        // ==================== REPORT GENERATION ====================
        private async Task<List<PopularProductReport>> GeneratePopularProductsReportAsync()
        {
            var data = await (
                from orderItem in dbContext.order_items
                join product in dbContext.products on orderItem.product_id equals product.product_id
                join brand in dbContext.brands on product.brand_id equals brand.brand_id
                join category in dbContext.categories on product.category_id equals category.category_id
                group orderItem by new
                {
                    product.product_name,
                    brand.brand_name,
                    category.category_name
                } into productGroup
                orderby productGroup.Count() descending
                select new PopularProductReport
                {
                    ProductName = productGroup.Key.product_name,
                    BrandName = productGroup.Key.brand_name,
                    CategoryName = productGroup.Key.category_name,
                    OrderCount = productGroup.Count(),
                    TotalRevenue = productGroup.Sum(item => item.quantity * item.list_price * (1 - item.discount))
                }
            ).Take(10).ToListAsync();

            return data;
        }

        private async Task<List<SalesFrequencyReport>> GenerateSalesFrequencyReportAsync()
        {
            var data = await (
                from order in dbContext.orders
                join orderItem in dbContext.order_items on order.order_id equals orderItem.order_id
                group orderItem by DbFunctions.TruncateTime(order.order_date) into dateGroup
                orderby dateGroup.Key descending
                select new SalesFrequencyReport
                {
                    OrderDate = dateGroup.Key.Value,
                    TotalOrders = dateGroup.Select(item => item.order_id).Distinct().Count(),
                    TotalQuantity = dateGroup.Sum(item => item.quantity),
                    TotalRevenue = dateGroup.Sum(item => item.quantity * item.list_price * (1 - item.discount))
                }
            ).Take(30).ToListAsync();

            return data;
        }

        private async Task<List<CustomerRankingReport>> GenerateCustomerRankingReportAsync()
        {
            var data = await (
                from order in dbContext.orders
                join customer in dbContext.customers on order.customer_id equals customer.customer_id
                join orderItem in dbContext.order_items on order.order_id equals orderItem.order_id
                group orderItem by new
                {
                    customer.customer_id,
                    customer.first_name,
                    customer.last_name,
                    customer.email
                } into customerGroup
                orderby customerGroup.Count() descending
                select new CustomerRankingReport
                {
                    CustomerName = customerGroup.Key.first_name + " " + customerGroup.Key.last_name,
                    Email = customerGroup.Key.email,
                    TotalOrders = customerGroup.Select(item => item.order_id).Distinct().Count(),
                    TotalQuantity = customerGroup.Sum(item => item.quantity),
                    TotalSpent = customerGroup.Sum(item => item.quantity * item.list_price * (1 - item.discount))
                }
            ).Take(15).ToListAsync();

            return data;
        }

        private async Task<List<StaffRankingReport>> GenerateStaffRankingReportAsync()
        {
            var data = await (
                from order in dbContext.orders
                join staff in dbContext.staffs on order.staff_id equals staff.staff_id
                join orderItem in dbContext.order_items on order.order_id equals orderItem.order_id
                group orderItem by new
                {
                    staff.staff_id,
                    staff.first_name,
                    staff.last_name,
                    staff.email
                } into staffGroup
                orderby staffGroup.Count() descending
                select new StaffRankingReport
                {
                    StaffName = staffGroup.Key.first_name + " " + staffGroup.Key.last_name,
                    Email = staffGroup.Key.email,
                    TotalSales = staffGroup.Select(item => item.order_id).Distinct().Count(),
                    TotalQuantity = staffGroup.Sum(item => item.quantity),
                    TotalRevenue = staffGroup.Sum(item => item.quantity * item.list_price * (1 - item.discount))
                }
            ).ToListAsync();

            return data;
        }

        private async Task<List<StoreRankingReport>> GenerateStoreRankingReportAsync()
        {
            var data = await (
                from order in dbContext.orders
                join store in dbContext.stores on order.store_id equals store.store_id
                join orderItem in dbContext.order_items on order.order_id equals orderItem.order_id
                group orderItem by new
                {
                    store.store_id,
                    store.store_name,
                    store.city,
                    store.state
                } into storeGroup
                orderby storeGroup.Sum(item => item.quantity * item.list_price * (1 - item.discount)) descending
                select new StoreRankingReport
                {
                    StoreName = storeGroup.Key.store_name,
                    Location = storeGroup.Key.city + ", " + storeGroup.Key.state,
                    TotalOrders = storeGroup.Select(item => item.order_id).Distinct().Count(),
                    TotalQuantity = storeGroup.Sum(item => item.quantity),
                    TotalRevenue = storeGroup.Sum(item => item.quantity * item.list_price * (1 - item.discount))
                }
            ).ToListAsync();

            return data;
        }

        private async Task<List<DurationAnalysisReport>> GenerateDurationAnalysisReportAsync()
        {
            var data = await (
                from order in dbContext.orders
                where order.shipped_date.HasValue
                join orderItem in dbContext.order_items on order.order_id equals orderItem.order_id
                join product in dbContext.products on orderItem.product_id equals product.product_id
                join category in dbContext.categories on product.category_id equals category.category_id
                group order by category.category_name into categoryGroup
                select new DurationAnalysisReport
                {
                    Category = categoryGroup.Key,
                    TotalOrders = categoryGroup.Count(),
                    AvgDaysToShip = (int?)categoryGroup.Average(o => (double?)DbFunctions.DiffDays(o.order_date, o.shipped_date))
                }
            ).ToListAsync();

            return data;
        }

        // ==================== HELPER METHODS ====================
        private List<DocumentArchive> LoadArchivedReports()
        {
            var physicalPath = System.Web.Hosting.HostingEnvironment.MapPath(reportArchivePath);
            var archives = new List<DocumentArchive>();

            if (!Directory.Exists(physicalPath))
                return archives;

            var files = Directory.GetFiles(physicalPath);

            foreach (var filePath in files)
            {
                var fileInfo = new FileInfo(filePath);

                archives.Add(new DocumentArchive
                {
                    FileName = fileInfo.Name,
                    FileType = fileInfo.Extension.ToLower(),
                    CreatedDate = fileInfo.CreationTime,
                    Description = $"Report generated on {fileInfo.CreationTime:dd MMM yyyy HH:mm}"
                });
            }

            return archives.OrderByDescending(a => a.CreatedDate).ToList();
        }

        // ==================== EXPORT AND FILE MANAGEMENT ====================

        [HttpPost]
        public async Task<JsonResult> SaveReport(string reportType, string fileType, string fileName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(reportType) || string.IsNullOrWhiteSpace(fileType) || string.IsNullOrWhiteSpace(fileName))
                    return Json(new { success = false, message = "Missing report parameters." });

                fileName = Path.GetFileNameWithoutExtension(fileName);
                var extension = fileType.ToLower();
                if (!extension.StartsWith(".")) extension = "." + extension;

                var physicalPath = System.Web.Hosting.HostingEnvironment.MapPath(reportArchivePath);
                var fullPath = Path.Combine(physicalPath, fileName + extension);

                switch (reportType)
                {
                    case "popular":
                        var popularData = await GeneratePopularProductsReportAsync();
                        if (extension == ".pdf") ExportPopularProductsToPdf(popularData, fullPath);
                        else ExportPopularProductsToExcel(popularData, fullPath);
                        break;

                    case "sales":
                        var salesData = await GenerateSalesFrequencyReportAsync();
                        if (extension == ".pdf") ExportSalesToPdf(salesData, fullPath);
                        else ExportSalesToExcel(salesData, fullPath);
                        break;

                    case "customer":
                        var customerData = await GenerateCustomerRankingReportAsync();
                        if (extension == ".pdf") ExportCustomersToPdf(customerData, fullPath);
                        else ExportCustomersToExcel(customerData, fullPath);
                        break;

                    case "staff":
                        var staffData = await GenerateStaffRankingReportAsync();
                        if (extension == ".pdf") ExportStaffToPdf(staffData, fullPath);
                        else ExportStaffToExcel(staffData, fullPath);
                        break;
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public ActionResult DownloadReport(string fileName)
        {
            try
            {
                var fullPath = System.Web.Hosting.HostingEnvironment.MapPath(reportArchivePath + fileName);
                if (!System.IO.File.Exists(fullPath))
                    return HttpNotFound();

                var fileBytes = System.IO.File.ReadAllBytes(fullPath);
                var contentType = fileName.EndsWith(".pdf") ? "application/pdf" :
                                  fileName.EndsWith(".xlsx") ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" :
                                  "application/octet-stream";

                return File(fileBytes, contentType, fileName);
            }
            catch (Exception ex)
            {
                return new HttpStatusCodeResult(500, "Download failed: " + ex.Message);
            }
        }

        [HttpPost]
        public JsonResult DeleteReport(string fileName)
        {
            try
            {
                var fullPath = System.Web.Hosting.HostingEnvironment.MapPath(reportArchivePath + fileName);
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                    return Json(new { success = true });
                }
                return Json(new { success = false, message = "File not found." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult UpdateDescription(string fileName, string description)
        {
            try
            {
                var descPath = System.Web.Hosting.HostingEnvironment.MapPath(reportArchivePath + fileName + ".desc.txt");
                System.IO.File.WriteAllText(descPath, description ?? "");
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ==================== EXPORT HELPERS ====================

        private void ExportPopularProductsToPdf(List<PopularProductReport> data, string path)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var doc = new Document(PageSize.A4))
            {
                PdfWriter.GetInstance(doc, fs);
                doc.Open();
                var fontTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16);
                var fontCell = FontFactory.GetFont(FontFactory.HELVETICA, 11);

                doc.Add(new Paragraph("Popular Products Report", fontTitle));
                doc.Add(new Paragraph($"Generated on {DateTime.Now:dd MMM yyyy HH:mm}\n\n", fontCell));

                var table = new PdfPTable(5) { WidthPercentage = 100 };
                table.AddCell("Product");
                table.AddCell("Brand");
                table.AddCell("Category");
                table.AddCell("Orders");
                table.AddCell("Revenue");

                foreach (var p in data)
                {
                    table.AddCell(p.ProductName);
                    table.AddCell(p.BrandName);
                    table.AddCell(p.CategoryName);
                    table.AddCell(p.OrderCount.ToString());
                    table.AddCell(p.TotalRevenue.ToString("C"));
                }

                doc.Add(table);
                doc.Close();
            }
        }

        private void ExportPopularProductsToExcel(List<PopularProductReport> data, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Popular Products");
                ws.Cell(1, 1).Value = "Product";
                ws.Cell(1, 2).Value = "Brand";
                ws.Cell(1, 3).Value = "Category";
                ws.Cell(1, 4).Value = "Orders";
                ws.Cell(1, 5).Value = "Revenue";

                int row = 2;
                foreach (var p in data)
                {
                    ws.Cell(row, 1).Value = p.ProductName;
                    ws.Cell(row, 2).Value = p.BrandName;
                    ws.Cell(row, 3).Value = p.CategoryName;
                    ws.Cell(row, 4).Value = p.OrderCount;
                    ws.Cell(row, 5).Value = p.TotalRevenue;
                    row++;
                }

                ws.Columns().AdjustToContents();
                wb.SaveAs(path);
            }
        }

        // ========== DUPLICATE SIMPLE EXPORTERS FOR OTHER REPORTS ==========

        private void ExportSalesToPdf(List<SalesFrequencyReport> data, string path)
        {
            using (var fs = new FileStream(path, FileMode.Create))
            using (var doc = new Document(PageSize.A4))
            {
                PdfWriter.GetInstance(doc, fs);
                doc.Open();
                doc.Add(new Paragraph("Sales Frequency Report"));
                var table = new PdfPTable(4) { WidthPercentage = 100 };
                table.AddCell("Date");
                table.AddCell("Orders");
                table.AddCell("Quantity");
                table.AddCell("Revenue");

                foreach (var s in data)
                {
                    table.AddCell(s.OrderDate.ToString("dd MMM yyyy"));
                    table.AddCell(s.TotalOrders.ToString());
                    table.AddCell(s.TotalQuantity.ToString());
                    table.AddCell(s.TotalRevenue.ToString("C"));
                }

                doc.Add(table);
                doc.Close();
            }
        }

        private void ExportSalesToExcel(List<SalesFrequencyReport> data, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Sales Frequency");
                ws.Cell(1, 1).Value = "Date";
                ws.Cell(1, 2).Value = "Orders";
                ws.Cell(1, 3).Value = "Quantity";
                ws.Cell(1, 4).Value = "Revenue";

                int row = 2;
                foreach (var s in data)
                {
                    ws.Cell(row, 1).Value = s.OrderDate;
                    ws.Cell(row, 2).Value = s.TotalOrders;
                    ws.Cell(row, 3).Value = s.TotalQuantity;
                    ws.Cell(row, 4).Value = s.TotalRevenue;
                    row++;
                }
                ws.Columns().AdjustToContents();
                wb.SaveAs(path);
            }
        }

        private void ExportCustomersToPdf(List<CustomerRankingReport> data, string path)
        {
            using (var fs = new FileStream(path, FileMode.Create))
            using (var doc = new Document(PageSize.A4))
            {
                PdfWriter.GetInstance(doc, fs);
                doc.Open();
                doc.Add(new Paragraph("Customer Ranking Report"));
                var table = new PdfPTable(5) { WidthPercentage = 100 };
                table.AddCell("Customer");
                table.AddCell("Email");
                table.AddCell("Orders");
                table.AddCell("Items");
                table.AddCell("Total Spent");

                foreach (var c in data)
                {
                    table.AddCell(c.CustomerName);
                    table.AddCell(c.Email);
                    table.AddCell(c.TotalOrders.ToString());
                    table.AddCell(c.TotalQuantity.ToString());
                    table.AddCell(c.TotalSpent.ToString("C"));
                }

                doc.Add(table);
                doc.Close();
            }
        }

        private void ExportCustomersToExcel(List<CustomerRankingReport> data, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Customers");
                ws.Cell(1, 1).Value = "Customer";
                ws.Cell(1, 2).Value = "Email";
                ws.Cell(1, 3).Value = "Orders";
                ws.Cell(1, 4).Value = "Items";
                ws.Cell(1, 5).Value = "Total Spent";

                int row = 2;
                foreach (var c in data)
                {
                    ws.Cell(row, 1).Value = c.CustomerName;
                    ws.Cell(row, 2).Value = c.Email;
                    ws.Cell(row, 3).Value = c.TotalOrders;
                    ws.Cell(row, 4).Value = c.TotalQuantity;
                    ws.Cell(row, 5).Value = c.TotalSpent;
                    row++;
                }

                ws.Columns().AdjustToContents();
                wb.SaveAs(path);
            }
        }

        private void ExportStaffToPdf(List<StaffRankingReport> data, string path)
        {
            using (var fs = new FileStream(path, FileMode.Create))
            using (var doc = new Document(PageSize.A4))
            {
                PdfWriter.GetInstance(doc, fs);
                doc.Open();

                doc.Add(new Paragraph("Staff Performance Report"));
                var table = new PdfPTable(5) { WidthPercentage = 100 };
                table.AddCell("Staff");
                table.AddCell("Email");
                table.AddCell("Total Sales");
                table.AddCell("Quantity");
                table.AddCell("Revenue");

                foreach (var s in data)
                {
                    table.AddCell(s.StaffName);
                    table.AddCell(s.Email);
                    table.AddCell(s.TotalSales.ToString());
                    table.AddCell(s.TotalQuantity.ToString());
                    table.AddCell(s.TotalRevenue.ToString("C"));
                }

                doc.Add(table);
                doc.Close();
            }
        }

        private void ExportStaffToExcel(List<StaffRankingReport> data, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Staff Performance");
                ws.Cell(1, 1).Value = "Staff";
                ws.Cell(1, 2).Value = "Email";
                ws.Cell(1, 3).Value = "Total Sales";
                ws.Cell(1, 4).Value = "Quantity";
                ws.Cell(1, 5).Value = "Revenue";

                int row = 2;
                foreach (var s in data)
                {
                    ws.Cell(row, 1).Value = s.StaffName;
                    ws.Cell(row, 2).Value = s.Email;
                    ws.Cell(row, 3).Value = s.TotalSales;
                    ws.Cell(row, 4).Value = s.TotalQuantity;
                    ws.Cell(row, 5).Value = s.TotalRevenue;
                    row++;
                }

                ws.Columns().AdjustToContents();
                wb.SaveAs(path);
            }
        }

        // ==================== DISPOSE ====================
        protected override void Dispose(bool disposing)
        {
            if (disposing && dbContext != null)
            {
                dbContext.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
