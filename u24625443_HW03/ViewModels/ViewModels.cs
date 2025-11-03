using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace u24625443_HW03.ViewModels
{
    // Manager dropdown model
    public class ManagerViewModel
    {
        public int StaffId { get; set; }
        public string Name { get; set; }
    }

    // Customer view model
    public class CustomerViewModel
    {
        public int CustomerId { get; set; }

        [Required(ErrorMessage = "First name is required")]
        [Display(Name = "First Name")]
        [StringLength(255)]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        [Display(Name = "Last Name")]
        [StringLength(255)]
        public string LastName { get; set; }

        [Phone(ErrorMessage = "Invalid phone number format")]
        [StringLength(25)]
        public string Phone { get; set; }

        [Required(ErrorMessage = "Email address is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [StringLength(255)]
        public string Email { get; set; }

        [StringLength(255)]
        public string Street { get; set; }

        [StringLength(50)]
        public string City { get; set; }

        [StringLength(25)]
        public string State { get; set; }

        [Display(Name = "Zip Code")]
        [StringLength(5)]
        public string ZipCode { get; set; }
    }

    // Home page view model
    public class HomeViewModel
    {
        public List<StaffViewModel> Staff { get; set; }
        public List<CustomerViewModel> Customers { get; set; }
        public List<ProductViewModel> Products { get; set; }
    }

    // Product view model
    public class ProductViewModel
    {
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Product name is required")]
        [Display(Name = "Product Name")]
        [StringLength(255)]
        public string ProductName { get; set; }

        [Required(ErrorMessage = "Brand selection is required")]
        [Display(Name = "Brand")]
        public int BrandId { get; set; }

        public string BrandName { get; set; }

        [Required(ErrorMessage = "Category selection is required")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        public string CategoryName { get; set; }

        [Required(ErrorMessage = "Model year is required")]
        [Display(Name = "Model Year")]
        [Range(1900, 2100, ErrorMessage = "Enter a valid year")]
        public short ModelYear { get; set; }

        [Required(ErrorMessage = "Price is required")]
        [Display(Name = "List Price")]
        [DataType(DataType.Currency)]
        [Range(0.01, 999999.99, ErrorMessage = "Price must be greater than 0")]
        public decimal ListPrice { get; set; }

        public string ImagePath { get; set; }
    }

    // Report main view model
    public class ReportViewModel
    {
        public string ReportType { get; set; }
        public List<PopularProductReport> PopularProducts { get; set; }
        public List<SalesFrequencyReport> SalesFrequency { get; set; }
        public List<CustomerRankingReport> CustomerRanking { get; set; }
        public List<StaffRankingReport> StaffRanking { get; set; }
        public List<StoreRankingReport> StoreRanking { get; set; }
        public List<DurationAnalysisReport> DurationAnalysis { get; set; }
        public List<DocumentArchive> ArchivedDocuments { get; set; }
        public string ChartLabels { get; set; }
        public string ChartData { get; set; }
    }

    // Popular products report model
    public class PopularProductReport
    {
        public string ProductName { get; set; }
        public string BrandName { get; set; }
        public string CategoryName { get; set; }
        public int OrderCount { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    // Sales frequency report model
    public class SalesFrequencyReport
    {
        public DateTime OrderDate { get; set; }
        public int TotalOrders { get; set; }
        public int TotalQuantity { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    // Customer ranking report model
    public class CustomerRankingReport
    {
        public string CustomerName { get; set; }
        public string Email { get; set; }
        public int TotalOrders { get; set; }
        public int TotalQuantity { get; set; }
        public decimal TotalSpent { get; set; }
    }

    // Staff ranking report model
    public class StaffRankingReport
    {
        public string StaffName { get; set; }
        public string Email { get; set; }
        public int TotalSales { get; set; }
        public int TotalQuantity { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    // Store ranking report model
    public class StoreRankingReport
    {
        public string StoreName { get; set; }
        public string Location { get; set; }
        public int TotalOrders { get; set; }
        public int TotalQuantity { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    // Duration analysis report model
    public class DurationAnalysisReport
    {
        public string Category { get; set; }
        public int TotalOrders { get; set; }
        public int? AvgDaysToShip { get; set; }
    }

    // Document archive model
    public class DocumentArchive
    {
        public string FileName { get; set; }
        public string FileType { get; set; }
        public DateTime CreatedDate { get; set; }
        public string Description { get; set; }
    }

    // Staff view model
    public class StaffViewModel
    {
        public int StaffId { get; set; }

        [Required(ErrorMessage = "First name is required")]
        [Display(Name = "First Name")]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        [Display(Name = "Last Name")]
        [StringLength(50)]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [StringLength(255)]
        public string Email { get; set; }

        [Phone(ErrorMessage = "Invalid phone format")]
        [StringLength(25)]
        public string Phone { get; set; }

        [Display(Name = "Active Status")]
        [Required]
        public byte Active { get; set; }

        [Required(ErrorMessage = "Store selection is required")]
        [Display(Name = "Store")]
        public int StoreId { get; set; }

        public string StoreName { get; set; }

        [Display(Name = "Manager")]
        public int? ManagerId { get; set; }

        public string ManagerName { get; set; }
    }

}