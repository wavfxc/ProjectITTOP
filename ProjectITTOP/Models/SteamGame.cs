namespace ProjectITTOP.Models
{
    public class SteamGame
    {
        public string Title { get; set; }
        public string ImageUrl { get; set; }
        public string DiscountPercent { get; set; }
        public string OriginalPrice { get; set; }
        public string CurrentPrice { get; set; }
        public double PriceValue { get; set; }    // Численное значение цены для сортировки
        public int DiscountValue { get; set; }   // Численное значение скидки для сортировки
        public string StoreUrl { get; set; }
        public bool IsFreeToKeep => DiscountPercent == "-100%";
    }
}