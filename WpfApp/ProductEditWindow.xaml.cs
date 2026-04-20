using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using pgDataAccess;
using pgDataAccess.Models;
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace WpfApp
{
    public partial class ProductEditWindow : Window
    {
        private readonly AppDbContext _db;
        private Product? _product;
        private string? _tempPhotoPath; 

        public Product? Product
        {
            get => _product;
            set
            {
                _product = value;
                if (_product != null)
                    LoadProductData();
                else
                    ClearForm();
            }
        }

        public bool IsEditMode => Product != null;

        public ProductEditWindow(AppDbContext db) : this(db, null)
        {
        }

        public ProductEditWindow(AppDbContext db, Product? product)
        {
            InitializeComponent();
            _db = db;
            _product = product;
            LoadComboBoxes();

            if (_product != null)
                LoadProductData();
            else
                ClearForm();
        }

        private void LoadComboBoxes()
        {
            CategoryCombo.ItemsSource = _db.Categories.ToList();
            ManufacturerCombo.ItemsSource = _db.Manufacturers.ToList();
            SupplierCombo.ItemsSource = _db.Suppliers.ToList();
        }

        private void LoadProductData()
        {
            if (Product == null) return;

            ArticleBox.Text = Product.Article;
            NameBox.Text = Product.Name;
            CategoryCombo.SelectedValue = Product.CategoryId;
            ManufacturerCombo.SelectedValue = Product.ManufacturerId;
            SupplierCombo.SelectedValue = Product.SupplierId;
            PriceBox.Text = Product.Price.ToString("F2");
            UnitBox.Text = Product.Unit;
            QuantityBox.Text = Product.StockQuantity.ToString();
            DiscountBox.Text = Product.DiscountPercent.ToString();
            DescriptionBox.Text = Product.Description ?? "";

            if (!string.IsNullOrEmpty(Product.PhotoPath))
            {
                string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Product.PhotoPath);
                if (File.Exists(fullPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(fullPath);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    PhotoPreview.Source = bitmap;
                }
                else
                {
                    PhotoPreview.Source = new BitmapImage(new Uri("images/picture.png", UriKind.Relative));
                }
            }
            else
            {
                PhotoPreview.Source = new BitmapImage(new Uri("images/picture.png", UriKind.Relative));
            }
        }

        private void ClearForm()
        {
            ArticleBox.Text = "";
            NameBox.Text = "";
            CategoryCombo.SelectedIndex = -1;
            ManufacturerCombo.SelectedIndex = -1;
            SupplierCombo.SelectedIndex = -1;
            PriceBox.Text = "";
            UnitBox.Text = "шт.";
            QuantityBox.Text = "0";
            DiscountBox.Text = "0";
            DescriptionBox.Text = "";
            PhotoPreview.Source = new BitmapImage(new Uri("images/picture.png", UriKind.Relative));
            _tempPhotoPath = null;
        }

        private void LoadPhotoButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp|Все файлы|*.*",
                Title = "Выберите фото товара"
            };
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    string tempFile = Path.GetTempFileName();
                    ResizeAndSaveImage(dialog.FileName, tempFile, 300, 200);
                    _tempPhotoPath = tempFile;

                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(tempFile);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    PhotoPreview.Source = bitmap;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки изображения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ClearPhotoButton_Click(object sender, RoutedEventArgs e)
        {
            _tempPhotoPath = null;
            PhotoPreview.Source = new BitmapImage(new Uri("images/picture.png", UriKind.Relative));
            if (Product != null)
            {
                Product.PhotoPath = null;
            }
        }

        private void ResizeAndSaveImage(string sourcePath, string destPath, int maxWidth, int maxHeight)
        {
            using (var image = Image.FromFile(sourcePath))
            {
                int newWidth = image.Width;
                int newHeight = image.Height;
                double ratio = (double)image.Width / image.Height;

                if (newWidth > maxWidth)
                {
                    newWidth = maxWidth;
                    newHeight = (int)(newWidth / ratio);
                }
                if (newHeight > maxHeight)
                {
                    newHeight = maxHeight;
                    newWidth = (int)(newHeight * ratio);
                }

                using (var resized = new Bitmap(image, newWidth, newHeight))
                {
                    resized.Save(destPath, System.Drawing.Imaging.ImageFormat.Jpeg);
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            if (!ValidateInput())
                return;

            try
            {
                if (IsEditMode)
                {
                    UpdateProduct();
                }
                else
                {
                    AddProduct();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                ErrorText.Text = $"Ошибка сохранения: {ex.Message}";
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(ArticleBox.Text))
            {
                ErrorText.Text = "Артикул обязателен.";
                return false;
            }
            if (!IsEditMode && _db.Products.Any(p => p.Article == ArticleBox.Text))
            {
                ErrorText.Text = "Товар с таким артикулом уже существует.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                ErrorText.Text = "Наименование обязательно.";
                return false;
            }
            if (CategoryCombo.SelectedValue == null)
            {
                ErrorText.Text = "Выберите категорию.";
                return false;
            }
            if (ManufacturerCombo.SelectedValue == null)
            {
                ErrorText.Text = "Выберите производителя.";
                return false;
            }
            if (SupplierCombo.SelectedValue == null)
            {
                ErrorText.Text = "Выберите поставщика.";
                return false;
            }
            if (!decimal.TryParse(PriceBox.Text, out decimal price) || price < 0)
            {
                ErrorText.Text = "Цена должна быть положительным числом.";
                return false;
            }
            if (!int.TryParse(QuantityBox.Text, out int qty) || qty < 0)
            {
                ErrorText.Text = "Количество должно быть целым неотрицательным числом.";
                return false;
            }
            if (!int.TryParse(DiscountBox.Text, out int discount) || discount < 0 || discount > 100)
            {
                ErrorText.Text = "Скидка должна быть от 0 до 100.";
                return false;
            }
            return true;
        }

        private void AddProduct()
        {
            var product = new Product
            {
                Article = ArticleBox.Text.Trim(),
                Name = NameBox.Text.Trim(),
                CategoryId = (int)CategoryCombo.SelectedValue,
                ManufacturerId = (int)ManufacturerCombo.SelectedValue,
                SupplierId = (int)SupplierCombo.SelectedValue,
                Price = decimal.Parse(PriceBox.Text),
                Unit = UnitBox.Text.Trim(),
                StockQuantity = int.Parse(QuantityBox.Text),
                DiscountPercent = int.Parse(DiscountBox.Text),
                Description = DescriptionBox.Text?.Trim()
            };

            if (!string.IsNullOrEmpty(_tempPhotoPath))
            {
                string fileName = $"product_{Guid.NewGuid()}.jpg";
                string destFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                if (!Directory.Exists(destFolder))
                    Directory.CreateDirectory(destFolder);
                string destPath = Path.Combine(destFolder, fileName);
                File.Copy(_tempPhotoPath, destPath, true);
                product.PhotoPath = $"images/{fileName}";
            }

            _db.Products.Add(product);
            _db.SaveChanges();
        }

        private void UpdateProduct()
        {
            if (Product == null) return;

            var tracked = _db.Products.Find(Product.Article);
            if (tracked == null)
            {
                ErrorText.Text = "Товар не найден в базе.";
                return;
            }

            tracked.Name = NameBox.Text.Trim();
            tracked.CategoryId = (int)CategoryCombo.SelectedValue;
            tracked.ManufacturerId = (int)ManufacturerCombo.SelectedValue;
            tracked.SupplierId = (int)SupplierCombo.SelectedValue;
            tracked.Price = decimal.Parse(PriceBox.Text);
            tracked.Unit = UnitBox.Text.Trim();
            tracked.StockQuantity = int.Parse(QuantityBox.Text);
            tracked.DiscountPercent = int.Parse(DiscountBox.Text);
            tracked.Description = DescriptionBox.Text?.Trim();

            if (!string.IsNullOrEmpty(_tempPhotoPath))
            {
                if (!string.IsNullOrEmpty(tracked.PhotoPath))
                {
                    string oldPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, tracked.PhotoPath);
                    if (File.Exists(oldPath))
                        File.Delete(oldPath);
                }

                string fileName = $"product_{Guid.NewGuid()}.jpg";
                string destFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");
                if (!Directory.Exists(destFolder))
                    Directory.CreateDirectory(destFolder);
                string destPath = Path.Combine(destFolder, fileName);
                File.Copy(_tempPhotoPath, destPath, true);
                tracked.PhotoPath = $"images/{fileName}";
            }

            _db.SaveChanges();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}