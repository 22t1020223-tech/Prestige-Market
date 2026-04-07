using SV22T1020223.Models.Sales;

namespace SV22T1020223.Shop.AppCodes
{
    public static class ShoppingCartService
    {
        private const string CartKey = "ShopShoppingCart";

        public static List<OrderDetailViewInfo> GetShoppingCart()
        {
            var cart = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>(CartKey);
            if (cart == null)
            {
                cart = new List<OrderDetailViewInfo>();
                ApplicationContext.SetSessionData(CartKey, cart);
            }
            return cart;
        }

        public static OrderDetailViewInfo? GetCartItem(int productId)
        {
            return GetShoppingCart().Find(m => m.ProductID == productId);
        }

        public static void AddItemCart(OrderDetailViewInfo item)
        {
            var cart = GetShoppingCart();
            var exist = cart.Find(m => m.ProductID == item.ProductID);
            if (exist == null)
                cart.Add(item);
            else
                exist.Quantity += item.Quantity;

            ApplicationContext.SetSessionData(CartKey, cart);
        }

        public static void UpdateCartItem(int productId, int quantity, decimal salePrice)
        {
            var cart = GetShoppingCart();
            var exist = cart.Find(m => m.ProductID == productId);
            if (exist != null)
            {
                exist.Quantity = quantity;
                exist.SalePrice = salePrice;
                ApplicationContext.SetSessionData(CartKey, cart);
            }
        }

        public static void RemoveItemCart(int productId)
        {
            var cart = GetShoppingCart();
            int index = cart.FindIndex(m => m.ProductID == productId);
            if (index >= 0)
            {
                cart.RemoveAt(index);
                ApplicationContext.SetSessionData(CartKey, cart);
            }
        }

        public static void ClearCart()
        {
            ApplicationContext.SetSessionData(CartKey, new List<OrderDetailViewInfo>());
        }

        /// <summary>
        /// Thay thế toàn bộ giỏ (dùng sau khi lọc mặt hàng không còn hợp lệ).
        /// </summary>
        public static void SetShoppingCart(List<OrderDetailViewInfo> cart)
        {
            ApplicationContext.SetSessionData(CartKey, cart);
        }
    }
}
