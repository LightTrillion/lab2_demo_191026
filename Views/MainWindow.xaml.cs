using System.Windows;
using lab2_demo_191026.ViewModels;

namespace lab2_demo_191026.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow(ProductsViewModel viewModel)
        {
            InitializeComponent();

            DataContext = viewModel;

            var page = new ProductsPage { DataContext = viewModel };
            MainFrame.Navigate(page);
        }
    }
}
