namespace SV22T1020219.Shop.Models
{
    /// <summary>
    /// Biểu diễn 1 món hàng được nhặt vào giỏ
    /// </summary>
    public class CartItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";
        public string Photo { get; set; } = "";
        public int Quantity { get; set; }
        public decimal SalePrice { get; set; }

        // Thành tiền = Số lượng * Đơn giá
        public decimal TotalPrice => Quantity * SalePrice;
    }
}