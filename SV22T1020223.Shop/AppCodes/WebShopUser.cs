using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace SV22T1020223.Shop.AppCodes
{
    public class WebShopUser
    {
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? DisplayName { get; set; }
        public string? Email { get; set; }

        private List<Claim> Claims =>
            new()
            {
                new Claim(nameof(UserId), UserId ?? ""),
                new Claim(nameof(UserName), UserName ?? ""),
                new Claim(nameof(DisplayName), DisplayName ?? ""),
                new Claim(nameof(Email), Email ?? ""),
                new Claim(ClaimTypes.Role, ShopRoles.Customer)
            };

        public ClaimsPrincipal CreatePrincipal()
        {
            var identity = new ClaimsIdentity(Claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }
    }

    public static class ShopRoles
    {
        public const string Customer = "customer";
    }

    public static class WebShopUserExtensions
    {
        public static WebShopUser? GetShopUser(this ClaimsPrincipal? principal)
        {
            if (principal?.Identity == null || !principal.Identity.IsAuthenticated)
                return null;
            return new WebShopUser
            {
                UserId = principal.FindFirstValue(nameof(WebShopUser.UserId)),
                UserName = principal.FindFirstValue(nameof(WebShopUser.UserName)),
                DisplayName = principal.FindFirstValue(nameof(WebShopUser.DisplayName)),
                Email = principal.FindFirstValue(nameof(WebShopUser.Email))
            };
        }

        public static int? GetCustomerId(this ClaimsPrincipal? principal)
        {
            var id = principal?.FindFirstValue(nameof(WebShopUser.UserId));
            return int.TryParse(id, out var n) ? n : null;
        }
    }
}
