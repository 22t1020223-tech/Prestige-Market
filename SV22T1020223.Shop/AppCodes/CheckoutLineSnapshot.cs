namespace SV22T1020223.Shop.AppCodes
{
    /// <summary>
    /// Một dòng đặt hàng gửi kèm form xác nhận (hidden fields) — khớp đúng bảng trên màn hình, không phụ thuộc session.
    /// </summary>
    public class CheckoutLineSnapshot
    {
        public int ProductID { get; set; }
        public int Quantity { get; set; }
    }
}
