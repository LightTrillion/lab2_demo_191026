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

        private bool _isEditorOpen;
        private bool _isNewProduct;
        private string _editorTitle;
        private string _editorErrorMessage;
        private string _originalArticle;
        private Product _editorProduct;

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

            AddProductCommand = new RelayCommand(parameter => OpenEditorForNew(), parameter => CanManageProducts);
            EditProductCommand = new RelayCommand(OpenEditorForEdit, parameter => CanManageProducts);
            DeleteProductCommand = new RelayCommand(DeleteProduct, parameter => CanManageProducts);
            SaveEditorCommand = new RelayCommand(parameter => SaveEditor(), parameter => CanManageProducts);
            CancelEditorCommand = new RelayCommand(parameter => CloseEditor());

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

        public RelayCommand AddProductCommand { get; private set; }

        public RelayCommand EditProductCommand { get; private set; }

        public RelayCommand DeleteProductCommand { get; private set; }

        public RelayCommand SaveEditorCommand { get; private set; }

        public RelayCommand CancelEditorCommand { get; private set; }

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

        public bool CanManageProducts
        {
            get
            {
                string role = (CurrentUser.RoleName ?? string.Empty).Trim();

                return role.IndexOf("Администратор", StringComparison.CurrentCultureIgnoreCase) >= 0
                    || role.IndexOf("Менеджер", StringComparison.CurrentCultureIgnoreCase) >= 0
                    || role.IndexOf("admin", StringComparison.CurrentCultureIgnoreCase) >= 0
                    || role.IndexOf("manager", StringComparison.CurrentCultureIgnoreCase) >= 0;
            }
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

        public bool IsEditorOpen
        {
            get { return _isEditorOpen; }
            set { SetProperty(ref _isEditorOpen, value); }
        }

        public bool IsNewProduct
        {
            get { return _isNewProduct; }
            set { SetProperty(ref _isNewProduct, value); }
        }

        public string EditorTitle
        {
            get { return _editorTitle; }
            set { SetProperty(ref _editorTitle, value); }
        }

        public string EditorErrorMessage
        {
            get { return _editorErrorMessage; }
            set
            {
                if (SetProperty(ref _editorErrorMessage, value))
                {
                    OnPropertyChanged("HasEditorError");
                }
            }
        }

        public bool HasEditorError
        {
            get { return !string.IsNullOrWhiteSpace(EditorErrorMessage); }
        }

        public Product EditorProduct
        {
            get { return _editorProduct; }
            set { SetProperty(ref _editorProduct, value); }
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

        private void OpenEditorForNew()
        {
            if (!CanManageProducts)
            {
                return;
            }

            _originalArticle = string.Empty;
            IsNewProduct = true;
            EditorTitle = "Добавление товара";
            EditorErrorMessage = string.Empty;
            EditorProduct = new Product();
            IsEditorOpen = true;
        }

        private void OpenEditorForEdit(object parameter)
        {
            if (!CanManageProducts)
            {
                return;
            }

            var product = parameter as Product ?? SelectedProduct;
            if (product == null)
            {
                return;
            }

            _originalArticle = product.Article;
            IsNewProduct = false;
            EditorTitle = "Редактирование товара";
            EditorErrorMessage = string.Empty;
            EditorProduct = CloneProduct(product);
            IsEditorOpen = true;
        }

        private void SaveEditor()
        {
            if (!CanManageProducts || EditorProduct == null)
            {
                return;
            }

            string article = (EditorProduct.Article ?? string.Empty).Trim();
            string name = (EditorProduct.Name ?? string.Empty).Trim();

            if (article.Length == 0)
            {
                EditorErrorMessage = "Укажите артикул товара.";
                return;
            }

            if (name.Length == 0)
            {
                EditorErrorMessage = "Укажите наименование товара.";
                return;
            }

            try
            {
                if (IsNewProduct)
                {
                    _productService.AddProduct(EditorProduct);
                }
                else
                {
                    _productService.UpdateProduct(_originalArticle, EditorProduct);
                }

                IsEditorOpen = false;
                IsDetailsOpen = false;
                EditorErrorMessage = string.Empty;

                LoadCommand.Execute(null);
            }
            catch (Exception ex)
            {
                EditorErrorMessage = "Не удалось сохранить товар. " + ex.Message;
            }
        }

        private void DeleteProduct(object parameter)
        {
            if (!CanManageProducts)
            {
                return;
            }

            var product = parameter as Product ?? SelectedProduct;
            if (product == null || string.IsNullOrWhiteSpace(product.Article))
            {
                return;
            }

            var result = System.Windows.MessageBox.Show(
                "Удалить выбранный товар?",
                "Подтверждение удаления",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);

            if (result != System.Windows.MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                _productService.DeleteProduct(product.Article);

                if (SelectedProduct != null &&
                    string.Equals(SelectedProduct.Article, product.Article, StringComparison.CurrentCultureIgnoreCase))
                {
                    SelectedProduct = null;
                    IsDetailsOpen = false;
                }

                LoadCommand.Execute(null);
            }
            catch (Exception ex)
            {
                ErrorMessage = "Не удалось удалить товар. " + ex.Message;
            }
        }

        private void CloseEditor()
        {
            IsEditorOpen = false;
            EditorErrorMessage = string.Empty;
        }

        private static Product CloneProduct(Product product)
        {
            return new Product
            {
                Article = product.Article,
                Name = product.Name,
                Unit = product.Unit,
                Price = product.Price,
                Supplier = product.Supplier,
                Manufacturer = product.Manufacturer,
                Category = product.Category,
                Discount = product.Discount,
                Stock = product.Stock,
                Description = product.Description,
                PhotoFileName = product.PhotoFileName
            };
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
