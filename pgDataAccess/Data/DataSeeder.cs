using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using pgDataAccess.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace pgDataAccess.Data
{
    public static class DataSeeder
    {
        public static void SeedData(AppDbContext context, string csvFolderPath)
        {
            var originalAutoDetect = context.ChangeTracker.AutoDetectChangesEnabled;
            context.ChangeTracker.AutoDetectChangesEnabled = false;

            try
            {
                if (context.Roles.Any())
                {
                    Debug.WriteLine("Данные уже существуют в базе. Импорт пропущен.");
                    return;
                }

                Debug.WriteLine("=== Начинаем импорт данных ===");

                // 1. Roles
                var roles = ReadCsv<Role>(Path.Combine(csvFolderPath, "roles.csv"));
                context.Roles.AddRange(roles);
                context.SaveChanges();
                context.ChangeTracker.Clear();
                Debug.WriteLine($"Роли загружены: {roles.Count} шт.");

                // 2. Users
                var users = ReadCsv<User>(Path.Combine(csvFolderPath, "users.csv"));
                foreach (var user in users)
                    user.Role = null;
                context.Users.AddRange(users);
                context.SaveChanges();
                context.ChangeTracker.Clear();
                Debug.WriteLine($"Пользователи загружены: {users.Count} шт.");

                // 3. Categories
                var categories = ReadCsv<Category>(Path.Combine(csvFolderPath, "categories.csv"));
                context.Categories.AddRange(categories);
                context.SaveChanges();
                context.ChangeTracker.Clear();
                Debug.WriteLine($"Категории загружены: {categories.Count} шт.");

                // 4. Manufacturers
                var manufacturers = ReadCsv<Manufacturer>(Path.Combine(csvFolderPath, "manufacturers.csv"));
                context.Manufacturers.AddRange(manufacturers);
                context.SaveChanges();
                context.ChangeTracker.Clear();
                Debug.WriteLine($"Производители загружены: {manufacturers.Count} шт.");

                // 5. Suppliers
                var suppliers = ReadCsv<Supplier>(Path.Combine(csvFolderPath, "suppliers.csv"));
                context.Suppliers.AddRange(suppliers);
                context.SaveChanges();
                context.ChangeTracker.Clear();
                Debug.WriteLine($"Поставщики загружены: {suppliers.Count} шт.");

                // 6. PickupPoints
                var pickupPoints = ReadCsv<PickupPoint>(Path.Combine(csvFolderPath, "pickup_points.csv"));
                context.PickupPoints.AddRange(pickupPoints);
                context.SaveChanges();
                context.ChangeTracker.Clear();
                Debug.WriteLine($"Пункты выдачи загружены: {pickupPoints.Count} шт.");

                // 7. Products
                var products = ReadCsv<Product>(Path.Combine(csvFolderPath, "products.csv"));
                foreach (var product in products)
                {
                    product.Category = null;
                    product.Manufacturer = null;
                    product.Supplier = null;

                    if (string.IsNullOrEmpty(product.PhotoPath))
                    {
                        string imageName = DetermineImageByName(product.Name);
                        if (!string.IsNullOrEmpty(imageName))
                        {
                            product.PhotoPath = "images/" + imageName;
                        }
                    }
                }
                context.Products.AddRange(products);
                context.SaveChanges();
                context.ChangeTracker.Clear();
                Debug.WriteLine($"Товары загружены: {products.Count} шт.");

                // 8. Orders
                var orders = ReadCsv<Order>(Path.Combine(csvFolderPath, "orders.csv"));
                foreach (var order in orders)
                {
                    order.OrderDate = DateTime.SpecifyKind(order.OrderDate, DateTimeKind.Utc);
                    order.DeliveryDate = DateTime.SpecifyKind(order.DeliveryDate, DateTimeKind.Utc);
                    order.Client = null;
                    order.PickupPoint = null;
                }
                context.Orders.AddRange(orders);
                context.SaveChanges();
                context.ChangeTracker.Clear();
                Debug.WriteLine($"Заказы загружены: {orders.Count} шт.");

                // 9. OrderItems
                var orderItems = ReadCsv<OrderItem>(Path.Combine(csvFolderPath, "order_items.csv"));
                foreach (var item in orderItems)
                {
                    item.Order = null;
                    item.Product = null;
                }
                context.OrderItems.AddRange(orderItems);
                context.SaveChanges();
                Debug.WriteLine($"Элементы заказов загружены: {orderItems.Count} шт.");

                Debug.WriteLine("=== Импорт успешно завершён ===");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("!!! ОШИБКА в SeedData: " + ex.ToString());
                throw;
            }
            finally
            {
                context.ChangeTracker.AutoDetectChangesEnabled = originalAutoDetect;
            }
        }

        private static List<T> ReadCsv<T>(string filePath)
        {
            using var reader = new StreamReader(filePath, System.Text.Encoding.UTF8);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = ",",
                PrepareHeaderForMatch = args => args.Header.ToLower().Replace("_", ""),
                MissingFieldFound = null,
                HeaderValidated = null
            };
            using var csv = new CsvReader(reader, config);
            return csv.GetRecords<T>().ToList();
        }

        private static string DetermineImageByName(string productName)
        {
            if (string.IsNullOrEmpty(productName))
                return null;

            string lowerName = productName.ToLower();

            if (lowerName.Contains("кеды") || lowerName.Contains("кед"))
                return "9.jpg";
            if (lowerName.Contains("кроссовки") || lowerName.Contains("кроссовок"))
                return "3.jpg";
            if (lowerName.Contains("тапочки") || lowerName.Contains("тапки"))
                return "4.jpg";
            if (lowerName.Contains("ботинки") && lowerName.Contains("женские"))
                return "5.jpg";
            if (lowerName.Contains("ботинки") && lowerName.Contains("мужские"))
                return "7.jpg";
            if (lowerName.Contains("ботинки") && !lowerName.Contains("мужские") && !lowerName.Contains("женские"))
                return "10.jpg";
            if (lowerName.Contains("туфли") && lowerName.Contains("мужские"))
                return "2.jpg";
            if (lowerName.Contains("туфли") && !lowerName.Contains("мужские"))
                return "6.jpg";
            if (lowerName.Contains("полуботинки") && lowerName.Contains("мужские"))
                return "1.jpg";
            if (lowerName.Contains("полуботинки") && lowerName.Contains("женские"))
                return "8.jpg";

            return null;
        }
    }
}