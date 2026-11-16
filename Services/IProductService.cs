using System.Collections.Generic;
using lab2_demo_191026.Models;

namespace lab2_demo_191026.Services
{
    public interface IProductService
    {
        IReadOnlyList<Product> GetProducts();

        void AddProduct(Product product);

        void UpdateProduct(string originalArticle, Product product);

        void DeleteProduct(string article);
    }
}
