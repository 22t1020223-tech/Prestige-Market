using SV22T1020223.Models.Sales;

namespace SV22T1020223.Admin
{ /// <summary>
/// Cung cap cac chu nang trong gio hang
/// Gio hang luu trong trong sesssion
/// </summary>
    public static class ShoppingCartService
    {
        /// <summary>
        /// ten bien dung de luu gio hang trong session
        /// </summary>
        private const string CART = "ShoppingCart";
        //Lay gio hang tu session(database neu gio hang)
        public static List<OrderDetailViewInfo> GetShoppingCart() 
        {
            var cart = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>(CART);
            if (cart == null) 
            {
                cart = new List<OrderDetailViewInfo>();
                ApplicationContext.SetSessionData(CART, cart);
                
            }
            return cart;
        }

        //Lay thong tin mot mat hang trong gio hang
        public static OrderDetailViewInfo GetCartItem(int productID) 
        {
            var cart = GetShoppingCart();
            var item = cart.Find(m=>m.ProductID == productID);
            return item;
        }

        //Them mat hang vao gio hang
        public static void AddItemCart(OrderDetailViewInfo item) 
        {
            var cart = GetShoppingCart();
            var existItem = cart.Find(m=>m.ProductID == item.ProductID);
            if (existItem == null)
            {
                cart.Add(item);
            }
            else {
                existItem.Quantity += item.Quantity;
            }

            ApplicationContext.SetSessionData(CART, cart);    
        }

        
        //Cap nhat so luong va gia ban mot mat hang trong gio

        public static void UpdateCartItem(int productID, int quantity, decimal salePrice) 
        {
            var cart = GetShoppingCart();
            var existItem = cart.Find(m=>m.ProductID == productID); 
            if (existItem != null) 
            {
            existItem.Quantity = quantity;
                existItem.SalePrice = salePrice;
               ApplicationContext.SetSessionData(CART, cart);
            }
        }
        /// <summary>
        /// Xoa mot mat hang ra khoi gio hang
        /// </summary>
        /// <param name="productID"></param>
        public static void RemoveItemCart(int productID) 
        {
            var cart = GetShoppingCart();
            int index = cart.FindIndex(m => m.ProductID == productID);
            if(index>=0)
            {
                cart.RemoveAt(index);
                ApplicationContext.SetSessionData(CART, cart);
            }
        }

        /// <summary>
        /// Xoa toan bo gio hang
        /// </summary>
        public static void ClearCart() 
        {
            var cart = new List<OrderDetailViewInfo>();
            ApplicationContext.SetSessionData(CART, cart);
        }

    }
}
