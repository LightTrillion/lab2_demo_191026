using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using lab2_demo_191026.Commands;
using lab2_demo_191026.Models;
using lab2_demo_191026.Services;

namespace lab2_demo_191026.ViewModels
{
    public class ProductsViewModel : ViewModelBase
    {
        private const string AllCategories = "Все категории";
        private const string SortByName = "По названию (А–Я)";
        private const string SortByPriceAsc = "Цена: по возрастанию";
        private const string SortByPriceDesc = "Цена: по убыванию";
        private const string SortByDiscount = "Скидка: по убыванию";

        private readonly IProductService _productService;
        private List<Product> _allProducts;

        private string _searchText;
        private string _selectedCategory;
        private string _selectedSort;
        private bool _isLoading;
        private string _errorMessage;
        private Product _selectedProduct;
        private bool _isDetailsOpen;

        public ProductsViewModel(IProductService productService, User currentUser)
        {
            if (productService == null)
            {
                throw new ArgumentNullException("productService");
            }

            if (currentUser == null)
            {
                throw new ArgumentNullException("currentUser");
            }

            _productService = productService;
            _allProducts = new List<Product>();

            CurrentUser = currentUser;
            Products = new ObservableCollection<Product>();
            Categories = new ObservableCollection<string>();
            SortOptions = new ObservableCollection<string>
            {
                SortByName,
                SortByPriceAsc,
                SortByPriceDesc,
                SortByDiscount
            };

            _searchText = string.Empty;
            _selectedCategory = AllCategories;
            _selectedSort = SortByName;
            _errorMessage = string.Empty;

            LoadCommand = new AsyncRelayCommand(parameter => LoadAsync());
            ClearFiltersCommand = new RelayCommand(parameter => ClearFilters());
            OpenDetailsCommand = new RelayCommand(OpenDetails);
            CloseDetailsCommand = new RelayCommand(parameter => IsDetailsOpen = false);
            LogoutCommand = new RelayCommand(parameter => RaiseLogoutRequested());

            LoadCommand.Execute(null);
        }

        public event EventHandler LogoutRequested;

        public User CurrentUser { get; private set; }

        public ObservableCollection<Product> Products { get; private set; }

        public ObservableCollection<string> Categories { get; private set; }

        public ObservableCollection<string> SortOptions { get; private set; }

        public AsyncRelayCommand LoadCommand { get; private set; }

        public RelayCommand ClearFiltersCommand { get; private set; }

        public RelayCommand OpenDetailsCommand { get; private set; }

        public RelayCommand CloseDetailsCommand { get; private set; }

        public RelayCommand LogoutCommand { get; private set; }

        public string UserName
        {
            get
            {
                return string.IsNullOrWhiteSpace(CurrentUser.FullName)
                    ? CurrentUser.Login
                    : CurrentUser.FullName;
            }
        }

        public string RoleName
        {
            get { return CurrentUser.RoleName; }
        }

        public string Initials
        {
            get
            {
                string source = string.IsNullOrWhiteSpace(CurrentUser.FullName)
                    ? CurrentUser.Login
                    : CurrentUser.FullName;

                string[] parts = (source ?? string.Empty)
                    .Split(new[] { ' ', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 0)
                {
                    return "?";
                }

                string result = parts[0].Substring(0, 1);

                if (parts.Length > 1)
                {
                    result += parts[1].Substring(0, 1);
                }

                return result.ToUpperInvariant();
            }
        }

        public string SearchText
        {
            get { return _searchText; }
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ApplyFilters();
                }
            }
        }

        public string SelectedCategory
        {
            get { return _selectedCategory; }
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    ApplyFilters();
                }
            }
        }

        public string SelectedSort
        {
            get { return _selectedSort; }
            set
            {
                if (SetProperty(ref _selectedSort, value))
                {
                    ApplyFilters();
                }
            }
        }

        public bool IsLoading
        {
            get { return _isLoading; }
            set
            {
                if (SetProperty(ref _isLoading, value))
                {
                    OnPropertyChanged("IsEmpty");
                }
            }
        }

        public string ErrorMessage
        {
            get { return _errorMessage; }
            set
            {
                if (SetProperty(ref _errorMessage, value))
                {
                    OnPropertyChanged("HasError");
                }
            }
        }

        public bool HasError
        {
            get { return !string.IsNullOrWhiteSpace(ErrorMessage); }
        }

        public Product SelectedProduct
        {
            get { return _selectedProduct; }
            set { SetProperty(ref _selectedProduct, value); }
        }

        public bool IsDetailsOpen
        {
            get { return _isDetailsOpen; }
            set { SetProperty(ref _isDetailsOpen, value); }
        }

        public int TotalCount
        {
            get { return _allProducts.Count; }
        }

        public string DisplayedCountText
        {
            get { return string.Format("Показано {0} из {1}", Products.Count, _allProducts.Count); }
        }

        public bool IsEmpty
        {
            get { return !IsLoading && Products.Count == 0; }
        }

        private async Task LoadAsync()
        {
            IsLoading = true;
            ErrorMessage = string.Empty;

            try
            {
                List<Product> loaded = await Task.Run(
                    () => _productService.GetProducts().ToList());

                _allProducts = loaded;
                BuildCategories();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                ErrorMessage = "Не удалось загрузить товары. Проверьте подключение к БД. " + ex.Message;
                Products.Clear();
                OnPropertyChanged("DisplayedCountText");
                OnPropertyChanged("IsEmpty");
            }
            finally
            {
                IsLoading = false;
                OnPropertyChanged("TotalCount");
                OnPropertyChanged("DisplayedCountText");
                OnPropertyChanged("IsEmpty");
            }
        }

        private void BuildCategories()
        {
            string previous = SelectedCategory;

            Categories.Clear();
            Categories.Add(AllCategories);

            foreach (string category in _allProducts
                .Select(product => product.Category)
                .Where(category => !string.IsNullOrWhiteSpace(category))
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .OrderBy(category => category, StringComparer.CurrentCultureIgnoreCase))
            {
                Categories.Add(category);
            }

            _selectedCategory = Categories.Contains(previous) ? previous : AllCategories;
            OnPropertyChanged("SelectedCategory");
        }

        private void ApplyFilters()
        {
            IEnumerable<Product> query = _allProducts;

            string search = (SearchText ?? string.Empty).Trim();

            if (search.Length > 0)
            {
                query = query.Where(product =>
                    Contains(product.Article, search) ||
                    Contains(product.Name, search) ||
                    Contains(product.Category, search) ||
                    Contains(product.Manufacturer, search) ||
                    Contains(product.Supplier, search) ||
                    Contains(product.Description, search));
            }

            if (!string.IsNullOrWhiteSpace(SelectedCategory) &&
                !string.Equals(SelectedCategory, AllCategories, StringComparison.CurrentCultureIgnoreCase))
            {
                query = query.Where(product =>
                    string.Equals(product.Category, SelectedCategory, StringComparison.CurrentCultureIgnoreCase));
            }

            switch (SelectedSort)
            {
                case SortByPriceAsc:
                    query = query.OrderBy(product => product.FinalPrice);
                    break;
                case SortByPriceDesc:
                    query = query.OrderByDescending(product => product.FinalPrice);
                    break;
                case SortByDiscount:
                    query = query.OrderByDescending(product => product.Discount)
                                 .ThenBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase);
                    break;
                default:
                    query = query.OrderBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase);
                    break;
            }

            Products.Clear();

            foreach (Product product in query)
            {
                Products.Add(product);
            }

            OnPropertyChanged("DisplayedCountText");
            OnPropertyChanged("IsEmpty");
        }

        private static bool Contains(string source, string search)
        {
            return !string.IsNullOrEmpty(source)
                   && source.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void ClearFilters()
        {
            SearchText = string.Empty;
            SelectedCategory = AllCategories;
            SelectedSort = SortByName;
        }

        private void OpenDetails(object parameter)
        {
            var product = parameter as Product;

            if (product == null)
            {
                return;
            }

            SelectedProduct = product;
            IsDetailsOpen = true;
        }

        private void RaiseLogoutRequested()
        {
            EventHandler handler = LogoutRequested;

            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
