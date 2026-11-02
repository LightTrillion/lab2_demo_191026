using System;

namespace lab2_demo_191026.Models
{
    /// <summary>
    /// Товар из таблицы dbo.Tovar.
    /// </summary>
    public class Product
    {
        public string Article { get; set; }

        public string Name { get; set; }

        public string Unit { get; set; }

        public decimal Price { get; set; }

        public string Supplier { get; set; }

        public string Manufacturer { get; set; }

        public string Category { get; set; }

        public decimal Discount { get; set; }

        public int Stock { get; set; }

        public string Description { get; set; }

        public string PhotoFileName { get; set; }

        public Product()
        {
            Article = string.Empty;
            Name = string.Empty;
            Unit = string.Empty;
            Supplier = string.Empty;
            Manufacturer = string.Empty;
            Category = string.Empty;
            Description = string.Empty;
            PhotoFileName = string.Empty;
        }

        /// <summary>
        /// Цена с учётом действующей скидки.
        /// </summary>
        public decimal FinalPrice
        {
            get
            {
                decimal multiplier = (100m - Discount) / 100m;
                return Math.Round(Price * multiplier, 0, MidpointRounding.AwayFromZero);
            }
        }

        public bool HasDiscount
        {
            get { return Discount > 0m; }
        }

        public bool InStock
        {
            get { return Stock > 0; }
        }

        public string StockDisplay
        {
            get
            {
                if (Stock <= 0)
                {
                    return "Нет в наличии";
                }

                return string.Format("В наличии: {0} {1}", Stock, Unit);
            }
        }
    }
}
