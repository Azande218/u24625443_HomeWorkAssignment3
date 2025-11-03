using PagedList;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using u24625443_HW03.Models;
using u24625443_HW03.ViewModels;

namespace u24625443_HW03.Controllers
{
    public class HomeController : Controller
    {
        private readonly BikeStoresEntities dbContext = new BikeStoresEntities();

        // GET: Home/Index
        public async Task<ActionResult> Index(int? brandFilter, int? categoryFilter,
            int? staffPage, int? customerPage, int? productPage)
        {
            // Load dropdown data for filters and forms
            await LoadDropdownDataAsync();

            // Store filter values for view
            ViewBag.SelectedBrand = brandFilter;
            ViewBag.SelectedCategory = categoryFilter;

            // Define page sizes
            const int staffPageSize = 5;
            const int customerPageSize = 5;
            const int productPageSize = 10;

            // Get current page numbers (default to 1)
            int currentStaffPage = staffPage ?? 1;
            int currentCustomerPage = customerPage ?? 1;
            int currentProductPage = productPage ?? 1;

            // Store current pages for pagination links
            ViewBag.CurrentStaffPage = currentStaffPage;
            ViewBag.CurrentCustomerPage = currentCustomerPage;
            ViewBag.CurrentProductPage = currentProductPage;

            // Build view model with paginated data
            var viewModel = new HomeViewModel
            {
                Staff = await RetrieveStaffDataAsync(),
                Customers = await RetrieveCustomerDataAsync(),
                Products = await RetrieveProductDataAsync(brandFilter, categoryFilter)
            };

            // Create paged lists for each section
            ViewBag.StaffPage = viewModel.Staff.ToPagedList(currentStaffPage, staffPageSize);
            ViewBag.CustomerPage = viewModel.Customers.ToPagedList(currentCustomerPage, customerPageSize);
            ViewBag.ProductPage = viewModel.Products.ToPagedList(currentProductPage, productPageSize);

            return View(viewModel);
        }

        // Helper: Load dropdown data
        private async Task LoadDropdownDataAsync()
        {
            ViewBag.Brands = await dbContext.brands.ToListAsync();
            ViewBag.Categories = await dbContext.categories.ToListAsync();
            ViewBag.Stores = await dbContext.stores.ToListAsync();

            var managerList = await dbContext.staffs
                .Select(emp => new ManagerViewModel
                {
                    StaffId = emp.staff_id,
                    Name = emp.first_name + " " + emp.last_name
                })
                .ToListAsync();

            ViewBag.Managers = managerList;
        }

        // Helper: Retrieve staff data
        private async Task<List<StaffViewModel>> RetrieveStaffDataAsync()
        {
            var staffData = await dbContext.staffs
                .Include(emp => emp.store)
                .ToListAsync();

            var staffViewList = new List<StaffViewModel>();

            foreach (var emp in staffData)
            {
                var supervisorName = "N/A";

                if (emp.manager_id.HasValue)
                {
                    var supervisor = await dbContext.staffs
                        .FirstOrDefaultAsync(mgr => mgr.staff_id == emp.manager_id.Value);

                    if (supervisor != null)
                    {
                        supervisorName = $"{supervisor.first_name} {supervisor.last_name}";
                    }
                }

                staffViewList.Add(new StaffViewModel
                {
                    StaffId = emp.staff_id,
                    FirstName = emp.first_name,
                    LastName = emp.last_name,
                    Email = emp.email,
                    Phone = emp.phone,
                    Active = emp.active,
                    StoreId = emp.store_id,
                    StoreName = emp.store?.store_name ?? "Unknown",
                    ManagerId = emp.manager_id,
                    ManagerName = supervisorName
                });
            }

            return staffViewList;
        }

        // Helper: Retrieve customer data
        private async Task<List<CustomerViewModel>> RetrieveCustomerDataAsync()
        {
            var customerData = await dbContext.customers
                .Select(client => new CustomerViewModel
                {
                    CustomerId = client.customer_id,
                    FirstName = client.first_name,
                    LastName = client.last_name,
                    Phone = client.phone,
                    Email = client.email,
                    Street = client.street,
                    City = client.city,
                    State = client.state,
                    ZipCode = client.zip_code
                })
                .ToListAsync();

            return customerData;
        }

        // Helper: Retrieve product data with filters
        private async Task<List<ProductViewModel>> RetrieveProductDataAsync(int? brandFilter, int? categoryFilter)
        {
            var productQuery = dbContext.products
                .Include(item => item.brand)
                .Include(item => item.category)
                .AsQueryable();

            // Apply brand filter
            if (brandFilter.HasValue && brandFilter.Value > 0)
            {
                productQuery = productQuery.Where(item => item.brand_id == brandFilter.Value);
            }

            // Apply category filter
            if (categoryFilter.HasValue && categoryFilter.Value > 0)
            {
                productQuery = productQuery.Where(item => item.category_id == categoryFilter.Value);
            }

            var productData = await productQuery
                .Select(item => new ProductViewModel
                {
                    ProductId = item.product_id,
                    ProductName = item.product_name,
                    BrandId = item.brand_id,
                    BrandName = item.brand.brand_name,
                    CategoryId = item.category_id,
                    CategoryName = item.category.category_name,
                    ModelYear = item.model_year,
                    ListPrice = item.list_price
                })
                .ToListAsync();

            // Assign image paths after retrieval
            foreach (var item in productData)
            {
                item.ImagePath = ResolveProductImagePath(item.BrandName);
            }

            return productData;
        }

        // Helper: Brand image path
        private string ResolveProductImagePath(string brandName)
        {
            var brandImageMapping = new Dictionary<string, string>
            {
                { "Electra", "~/Bikes_Images/Electra_Cruiser.jpeg" },
                { "Haro", "~/Bikes_Images/Haro_Bikes1.jpeg" },
                { "Heller", "~/Bikes_Images/Heller_bike1.jpeg" },
                { "Pure Cycles", "~/Bikes_Images/Pure_Cycles1.jpeg" },
                { "Ritchey", "~/Bikes_Images/Ritchey_bike2.jpeg" },
                { "Strider", "~/Bikes_Images/Strider_balance_bike1.jpeg" },
                { "Sun Bicycles", "~/Bikes_Images/Sun_bicycles_retro.jpeg" },
                { "Surly", "~/Bikes_Images/Surly_bike.jpeg" },
                { "Trek", "~/Bikes_Images/Trek_Marlin_bike.jpeg" }
            };

            return brandImageMapping.ContainsKey(brandName)
                ? brandImageMapping[brandName]
                : "~/Bikes_Images/Electra_Cruiser.jpeg";
        }

        // POST: Create new staff member
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateStaff(StaffViewModel staffModel)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["ErrorMessage"] = "Please fill in all required fields correctly.";
                    return RedirectToAction("Index");
                }

                var newStaff = new staff
                {
                    first_name = staffModel.FirstName,
                    last_name = staffModel.LastName,
                    email = staffModel.Email,
                    phone = staffModel.Phone,
                    active = staffModel.Active,
                    store_id = staffModel.StoreId,
                    manager_id = staffModel.ManagerId
                };

                dbContext.staffs.Add(newStaff);
                await dbContext.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Staff member '{staffModel.FirstName} {staffModel.LastName}' added successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Failed to create staff member: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // POST: Create new customer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateCustomer(CustomerViewModel customerModel)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["ErrorMessage"] = "Please provide valid customer information.";
                    return RedirectToAction("Index");
                }

                var newCustomer = new customer
                {
                    first_name = customerModel.FirstName,
                    last_name = customerModel.LastName,
                    phone = customerModel.Phone,
                    email = customerModel.Email,
                    street = customerModel.Street,
                    city = customerModel.City,
                    state = customerModel.State,
                    zip_code = customerModel.ZipCode
                };

                dbContext.customers.Add(newCustomer);
                await dbContext.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Customer '{customerModel.FirstName} {customerModel.LastName}' registered successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Failed to register customer: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // Dispose database context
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