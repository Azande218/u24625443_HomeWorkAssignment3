
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using u24625443_HW03.Models;
using u24625443_HW03.ViewModels;

namespace u24625443_HW03.Controllers
{
    public class MaintainController : Controller
    {
        private readonly BikeStoresEntities dbContext = new BikeStoresEntities();

        // GET: Maintain/Index
        public async Task<ActionResult> Index(int? staffPage, int? customerPage, int? productPage)
        {
            // Load reference data for dropdowns
            await PopulateViewBagDataAsync();

            // Configure pagination settings
            const int staffItemsPerPage = 5;
            const int customerItemsPerPage = 5;
            const int productItemsPerPage = 10;

            int staffPageNum = staffPage ?? 1;
            int customerPageNum = customerPage ?? 1;
            int productPageNum = productPage ?? 1;

            // Create main view model
            var mainViewModel = new HomeViewModel
            {
                Staff = await FetchStaffRecordsAsync(),
                Customers = await FetchCustomerRecordsAsync(),
                Products = await FetchProductRecordsAsync()
            };

            // Assign paginated collections to ViewBag
            ViewBag.StaffPage = mainViewModel.Staff.ToPagedList(staffPageNum, staffItemsPerPage);
            ViewBag.CustomerPage = mainViewModel.Customers.ToPagedList(customerPageNum, customerItemsPerPage);
            ViewBag.ProductPage = mainViewModel.Products.ToPagedList(productPageNum, productItemsPerPage);

            return View(mainViewModel);
        }

        // Helper: Populate dropdown reference data
        private async Task PopulateViewBagDataAsync()
        {
            ViewBag.Stores = await dbContext.stores.ToListAsync();
            ViewBag.Brands = await dbContext.brands.ToListAsync();
            ViewBag.Categories = await dbContext.categories.ToListAsync();

            var supervisorList = await dbContext.staffs
                .Select(emp => new ManagerViewModel
                {
                    StaffId = emp.staff_id,
                    Name = emp.first_name + " " + emp.last_name
                })
                .ToListAsync();

            ViewBag.Managers = supervisorList;
        }

        // ==================== STAFF OPERATIONS ====================

        // Fetch all staff records
        private async Task<List<StaffViewModel>> FetchStaffRecordsAsync()
        {
            var staffRecords = await dbContext.staffs
                .Include(emp => emp.store)
                .ToListAsync();

            var staffViewModels = new List<StaffViewModel>();

            foreach (var emp in staffRecords)
            {
                var managerFullName = "N/A";

                if (emp.manager_id.HasValue)
                {
                    var managerRecord = await dbContext.staffs
                        .Where(mgr => mgr.staff_id == emp.manager_id.Value)
                        .FirstOrDefaultAsync();

                    if (managerRecord != null)
                    {
                        managerFullName = $"{managerRecord.first_name} {managerRecord.last_name}";
                    }
                }

                staffViewModels.Add(new StaffViewModel
                {
                    StaffId = emp.staff_id,
                    FirstName = emp.first_name,
                    LastName = emp.last_name,
                    Email = emp.email,
                    Phone = emp.phone,
                    Active = emp.active,
                    StoreId = emp.store_id,
                    StoreName = emp.store?.store_name ?? "Unknown Store",
                    ManagerId = emp.manager_id,
                    ManagerName = managerFullName
                });
            }

            return staffViewModels;
        }

        // POST: Update staff member
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateStaff(StaffViewModel updatedStaff)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Validation failed. Please check all fields.";
                    return RedirectToAction("Index");
                }

                var existingStaff = await dbContext.staffs.FindAsync(updatedStaff.StaffId);

                if (existingStaff == null)
                {
                    TempData["Error"] = "Staff member not found in database.";
                    return RedirectToAction("Index");
                }

                // Update staff properties
                existingStaff.first_name = updatedStaff.FirstName;
                existingStaff.last_name = updatedStaff.LastName;
                existingStaff.email = updatedStaff.Email;
                existingStaff.phone = updatedStaff.Phone;
                existingStaff.active = updatedStaff.Active;
                existingStaff.store_id = updatedStaff.StoreId;
                existingStaff.manager_id = updatedStaff.ManagerId;

                await dbContext.SaveChangesAsync();

                TempData["Success"] = $"Staff '{updatedStaff.FirstName} {updatedStaff.LastName}' updated successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Update failed: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // POST: Delete staff member
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteStaff(int id)
        {
            try
            {
                var staffToDelete = await dbContext.staffs.FindAsync(id);

                if (staffToDelete == null)
                {
                    TempData["Error"] = "Staff member not found.";
                    return RedirectToAction("Index");
                }

                var staffName = $"{staffToDelete.first_name} {staffToDelete.last_name}";

                dbContext.staffs.Remove(staffToDelete);
                await dbContext.SaveChangesAsync();

                TempData["Success"] = $"Staff member '{staffName}' removed successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Deletion failed: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // ==================== CUSTOMER OPERATIONS ====================

        // Fetch all customer records
        private async Task<List<CustomerViewModel>> FetchCustomerRecordsAsync()
        {
            var customerRecords = await dbContext.customers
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

            return customerRecords;
        }

        // POST: Update customer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateCustomer(CustomerViewModel updatedCustomer)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Invalid customer data. Please verify all fields.";
                    return RedirectToAction("Index");
                }

                var existingCustomer = await dbContext.customers.FindAsync(updatedCustomer.CustomerId);

                if (existingCustomer == null)
                {
                    TempData["Error"] = "Customer record not found.";
                    return RedirectToAction("Index");
                }

                // Update customer properties
                existingCustomer.first_name = updatedCustomer.FirstName;
                existingCustomer.last_name = updatedCustomer.LastName;
                existingCustomer.phone = updatedCustomer.Phone;
                existingCustomer.email = updatedCustomer.Email;
                existingCustomer.street = updatedCustomer.Street;
                existingCustomer.city = updatedCustomer.City;
                existingCustomer.state = updatedCustomer.State;
                existingCustomer.zip_code = updatedCustomer.ZipCode;

                await dbContext.SaveChangesAsync();

                TempData["Success"] = $"Customer '{updatedCustomer.FirstName} {updatedCustomer.LastName}' updated successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Customer update failed: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // POST: Delete customer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteCustomer(int id)
        {
            try
            {
                var customerToDelete = await dbContext.customers.FindAsync(id);

                if (customerToDelete == null)
                {
                    TempData["Error"] = "Customer record not found.";
                    return RedirectToAction("Index");
                }

                var customerName = $"{customerToDelete.first_name} {customerToDelete.last_name}";

                dbContext.customers.Remove(customerToDelete);
                await dbContext.SaveChangesAsync();

                TempData["Success"] = $"Customer '{customerName}' deleted successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Customer deletion failed: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // ==================== PRODUCT OPERATIONS ====================

        // Fetch all product records
        private async Task<List<ProductViewModel>> FetchProductRecordsAsync()
        {
            var productRecords = await dbContext.products
                .Include(item => item.brand)
                .Include(item => item.category)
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

            // Assign image paths to products
            foreach (var item in productRecords)
            {
                item.ImagePath = MapBrandToImagePath(item.BrandName);
            }

            return productRecords;
        }

        // Helper: Map brand to image path
        private string MapBrandToImagePath(string brandName)
        {
            var brandImageMap = new Dictionary<string, string>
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

            return brandImageMap.ContainsKey(brandName)
                ? brandImageMap[brandName]
                : "~/Bikes_Images/Electra_Cruiser.jpeg";
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateProduct(ProductViewModel updatedProduct)
        {
            try
            {
                // --- Force correct decimal parsing if browser sent comma ---
                if (updatedProduct != null && updatedProduct.ListPrice == 0)
                {
                    var rawValue = Request.Form["ListPrice"];
                    if (!string.IsNullOrEmpty(rawValue))
                    {
                        rawValue = rawValue.Replace(',', '.');
                        decimal parsed;
                        if (decimal.TryParse(rawValue, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out parsed))
                        {
                            updatedProduct.ListPrice = parsed;
                        }
                    }
                }

                // --- Validation check ---
                if (!ModelState.IsValid)
                {
                    var firstError = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .FirstOrDefault()?.ErrorMessage;

                    TempData["Error"] = $"Product validation failed: {firstError ?? "Check all fields."}";
                    return RedirectToAction("Index");
                }

                var existingProduct = await dbContext.products.FindAsync(updatedProduct.ProductId);

                if (existingProduct == null)
                {
                    TempData["Error"] = "Product not found in inventory.";
                    return RedirectToAction("Index");
                }

                // --- Apply updates ---
                existingProduct.product_name = updatedProduct.ProductName;
                existingProduct.brand_id = updatedProduct.BrandId;
                existingProduct.category_id = updatedProduct.CategoryId;
                existingProduct.model_year = updatedProduct.ModelYear;
                existingProduct.list_price = updatedProduct.ListPrice;

                await dbContext.SaveChangesAsync();

                TempData["Success"] = $"Product '{updatedProduct.ProductName}' updated successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Product update failed: {ex.Message}";
                return RedirectToAction("Index");
            }
        }


        // POST: Delete product
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteProduct(int id)
        {
            try
            {
                var productToDelete = await dbContext.products.FindAsync(id);

                if (productToDelete == null)
                {
                    TempData["Error"] = "Product not found in inventory.";
                    return RedirectToAction("Index");
                }

                var productName = productToDelete.product_name;

                dbContext.products.Remove(productToDelete);
                await dbContext.SaveChangesAsync();

                TempData["Success"] = $"Product '{productName}' removed from inventory!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Product deletion failed: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // Dispose resources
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