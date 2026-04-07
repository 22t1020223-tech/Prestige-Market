namespace SV22T1020223.Shop.AppCodes
{
    /// <summary>
    /// Lưu danh sách dòng đặt hàng theo token một lần dùng — tránh lệch/lỗi khi POST nhiều field (model binder).
    /// </summary>
    public static class CheckoutSession
    {
        private const string KeyPrefix = "ShopCheckoutOrder:";

        public static string StorePayload(IReadOnlyList<CheckoutLineSnapshot> lines)
        {
            var token = Guid.NewGuid().ToString("N");
            ApplicationContext.SetSessionData(KeyPrefix + token, lines.ToList());
            return token;
        }

        public static List<CheckoutLineSnapshot>? GetPayload(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return null;
            return ApplicationContext.GetSessionData<List<CheckoutLineSnapshot>>(KeyPrefix + token.Trim());
        }

        public static void ClearPayload(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return;
            ApplicationContext.RemoveSessionData(KeyPrefix + token.Trim());
        }
    }
}
