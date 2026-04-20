using Microsoft.EntityFrameworkCore;
using pgDataAccess;
using pgDataAccess.Models;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;

namespace WpfApp
{
    public partial class MainWindow : Window
    {
        private readonly AppDbContext _db;
        private ICollectionView _productsView;

        public MainWindow(AppDbContext db)
        {
            InitializeComponent();
            _db = db;
            LoadData();
            LoadSuppliers();
        }

        private void LoadData()
        {
            var products = _db.Products
                .Include(p => p.Category)
                .Include(p => p.Manufacturer)
                .Include(p => p.Supplier)
                .ToList();

            _productsView = CollectionViewSource.GetDefaultView(products);
            _productsView.Filter = ProductFilter;
            ProductsGrid.ItemsSource = _productsView;

            ProductsGrid.LoadingRow += ProductsGrid_LoadingRow;
        }

        private void ProductsGrid_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            if (e.Row.DataContext is Product product)
            {
                if (product.StockQuantity == 0)
                {
                    e.Row.Background = new SolidColorBrush(Colors.LightBlue);
                }
                else if (product.DiscountPercent > 15)
                {
                    e.Row.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E8B57"));
                }
                else
                {
                    e.Row.Background = null;
                }
            }
        }

        private void LoadSuppliers()
        {
            var suppliers = _db.Suppliers.ToList();
            suppliers.Insert(0, new Supplier { Id = 0, Name = "Все поставщики" });
            SupplierFilter.ItemsSource = suppliers;
            SupplierFilter.SelectedIndex = 0;
        }

        private bool ProductFilter(object obj)
        {
            if (obj is not Product product) return false;

            if (!string.IsNullOrEmpty(SearchBox.Text))
            {
                var searchText = SearchBox.Text.ToLower();
                var matches = (product.Article?.ToLower().Contains(searchText) ?? false) ||
                              (product.Name?.ToLower().Contains(searchText) ?? false) ||
                              (product.Description?.ToLower().Contains(searchText) ?? false) ||
                              (product.Category?.Name?.ToLower().Contains(searchText) ?? false) ||
                              (product.Manufacturer?.Name?.ToLower().Contains(searchText) ?? false) ||
                              (product.Supplier?.Name?.ToLower().Contains(searchText) ?? false);

                if (!matches) return false;
            }

            if (SupplierFilter.SelectedValue is int supplierId && supplierId > 0)
            {
                if (product.SupplierId != supplierId) return false;
            }

            return true;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _productsView?.Refresh();
        }

        private void SupplierFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _productsView?.Refresh();
        }

        private void SortAscButton_Click(object sender, RoutedEventArgs e)
        {
            _productsView.SortDescriptions.Clear();
            _productsView.SortDescriptions.Add(new SortDescription("StockQuantity", ListSortDirection.Ascending));
        }

        private void SortDescButton_Click(object sender, RoutedEventArgs e)
        {
            _productsView.SortDescriptions.Clear();
            _productsView.SortDescriptions.Add(new SortDescription("StockQuantity", ListSortDirection.Descending));
        }

        private void ResetSortButton_Click(object sender, RoutedEventArgs e)
        {
            _productsView.SortDescriptions.Clear();
            _productsView.Refresh();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new ProductEditWindow(_db);
            window.Owner = this;
            if (window.ShowDialog() == true)
            {
                LoadData();
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Product product)
            {
                var window = new ProductEditWindow(_db, product);
                window.Owner = this;
                if (window.ShowDialog() == true)
                {
                    LoadData();
                }
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is Product product)
            {
                var usedInOrders = _db.OrderItems.Any(oi => oi.ProductArticle == product.Article);
                if (usedInOrders)
                {
                    MessageBox.Show("Этот товар присутствует в заказах и не может быть удалён.",
                                    "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var result = MessageBox.Show($"Вы уверены, что хотите удалить товар '{product.Name}'?",
                                             "Подтверждение удаления",
                                             MessageBoxButton.YesNo,
                                             MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    if (!string.IsNullOrEmpty(product.PhotoPath))
                    {
                        try
                        {
                            var fullPath = System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, product.PhotoPath);
                            if (System.IO.File.Exists(fullPath))
                                System.IO.File.Delete(fullPath);
                        }
                        catch { }
                    }

                    _db.Products.Remove(product);
                    _db.SaveChanges();
                    LoadData();
                }
            }
        }
    }
}