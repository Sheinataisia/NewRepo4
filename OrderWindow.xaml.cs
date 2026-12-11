using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Sheina41
{
    /// <summary>
    /// Логика взаимодействия для OrderWindow.xaml
    /// </summary>
    public partial class OrderWindow : Window
    {
        List<OrderProduct> selectedOrderProducts = new List<OrderProduct>();
        List<Product> selectedProducts = new List<Product>();
        private Order currentOrder = new Order();
        private int _userId;
        public OrderWindow(List<OrderProduct> selectedOrderProducts, List<Product> selectedProducts, string FIO, int userId)
        {
            InitializeComponent();
            _userId = userId;
            var currentPickups = шеина41Entities1.GetContext().PickupPoint.ToList();
            PickupCombo.ItemsSource = currentPickups;
            ClientTB.Text = FIO;
            TBOrderID.Text = selectedOrderProducts.First().OrderID.ToString();
            ProductListView.ItemsSource = selectedOrderProducts;

            this.selectedOrderProducts = selectedOrderProducts;
            this.selectedProducts = selectedProducts;
            OrderDP.Text = DateTime.Now.ToString();
            ClientTB.Text = FIO;
            SetDeliveryDate();
            UpdateOrderTotals();
        }
        private void SetDeliveryDate()
        {
            bool isAllInStock = true;

            foreach (var product in selectedProducts)
            {
                if (product.ProductQuantityInStock < 3)
                {
                    isAllInStock = false;
                }
            }
            if (isAllInStock == true)
                DeliveryDP.SelectedDate = DateTime.Now.AddDays(3);
            else
                DeliveryDP.SelectedDate = DateTime.Now.AddDays(6);
        }

        private void BtnMinus_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            var product = (OrderProduct)button.DataContext;
            if (product != null)
            {
                product.Amount--;
                if (product.Amount <= 0)
                {
                    selectedOrderProducts.Remove(product);
                    selectedProducts.Remove(selectedProducts.FirstOrDefault(p => p.ProductArticleNumber == product.ProductArticleNumber));
                    ProductListView.ItemsSource = null;
                    ProductListView.ItemsSource = selectedOrderProducts;
                }
                else
                {
                    ProductListView.Items.Refresh();
                }
                UpdateOrderTotals();
            }
        }

        private void BtnPlus_Click(object sender, RoutedEventArgs e)
        {
            ///СЮДА!!! все в размере 1 шт идет не могу добавить ниче
            var button = (Button)sender;
            var product = (OrderProduct)button.DataContext;
            if (product != null)
            {
                var context = шеина41Entities1.GetContext();
                var productInDb = context.Product.FirstOrDefault(p => p.ProductArticleNumber == product.ProductArticleNumber);
                if (productInDb != null)
                {
                    if (product.Amount < productInDb.ProductQuantityInStock)
                    {
                        product.Amount++;
                        ProductListView.Items.Refresh();
                        UpdateOrderTotals();
                    }
                    else
                    {
                        MessageBox.Show($"На складе больше нет товара! Доступно: {productInDb.ProductQuantityInStock} шт.", "Ограничение");
                    }
                }
            }
        }
        private void UpdateOrderTotals()
        {
            decimal totalSum = 0;
            decimal totalDiscount = 0;
            foreach (var item in selectedOrderProducts)
            {
                var productInfo = selectedProducts.FirstOrDefault(p => p.ProductArticleNumber == item.ProductArticleNumber);

                if (productInfo != null)
                {
                    decimal price = productInfo.ProductCost;
                    decimal discountPercent = productInfo.ProductDiscountAmount;
                    int amount = item.Amount;
                    decimal itemTotal = price * amount;
                    decimal itemDiscount = itemTotal * (discountPercent / 100m);

                    totalSum += itemTotal;
                    totalDiscount += itemDiscount;
                }
            }
            decimal finalAmount = totalSum - totalDiscount;

            TotalAmountTextBlock.Text = $"Итого к оплате: {finalAmount:F2} руб.";
            TotalDiscountTextBlock.Text = $"Ваша скидка: {totalDiscount:F2} руб.";
        }

        private void PickupCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (selectedOrderProducts.Count == 0)
            {
                MessageBox.Show("Нельзя сохранить пустой заказ!");
                return;
            }
            var db = шеина41Entities1.GetContext();
            var allOrders = db.Order.ToList();
            int maxCode = 0;
            if(allOrders.Count>0)
            {
                maxCode = allOrders.Max(o => o.OrderCode);
            }
            currentOrder.OrderDate = DateTime.Now;

            if (DeliveryDP.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату доставки!");
                return;
            }
            currentOrder.OrderDeliveryDate = DeliveryDP.SelectedDate.Value;
            currentOrder.OrderStatus = "Новый";
            currentOrder.OrderCode = maxCode + 1;

            if (PickupCombo.SelectedItem is PickupPoint selectedPickup)
            {
                currentOrder.OrderPickupPoint = selectedPickup.PickupPointID;
            }
            else
            {
                MessageBox.Show("Выберите пункт выдачи!");
                return;
            }
            if (_userId > 0)
            {
                currentOrder.OrderClientID = _userId;
            }
            else
            {
                currentOrder.OrderClientID = null;
            }

            try
            {
                var context = шеина41Entities1.GetContext(); 
                context.Order.Add(currentOrder);
                context.SaveChanges();

                foreach (var op in selectedOrderProducts)
                {
                    op.OrderID = currentOrder.OrderID;
                    context.OrderProduct.Add(op);
                }

                context.SaveChanges();

                MessageBox.Show("Заказ успешно сохранен!");
                DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message + "\n" + (ex.InnerException != null ? ex.InnerException.Message : ""));
            }
        }
    }
}