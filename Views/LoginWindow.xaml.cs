using System.Windows;
using lab2_demo_191026.ViewModels;

namespace lab2_demo_191026.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow(LoginViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
