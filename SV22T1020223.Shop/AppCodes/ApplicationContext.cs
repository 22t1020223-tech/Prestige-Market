using System.Text.Json;

namespace SV22T1020223.Shop.AppCodes
{
    public static class ApplicationContext
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
        private static IHttpContextAccessor? _httpContextAccessor;
        private static IWebHostEnvironment? _webHostEnvironment;
        private static IConfiguration? _configuration;

        public static void Configure(
            IHttpContextAccessor httpContextAccessor,
            IWebHostEnvironment webHostEnvironment,
            IConfiguration configuration)
        {
            _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
            _webHostEnvironment = webHostEnvironment ?? throw new ArgumentNullException(nameof(webHostEnvironment));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        }

        public static HttpContext? HttpContext => _httpContextAccessor?.HttpContext;
        public static IWebHostEnvironment? WebHostEnvironment => _webHostEnvironment;
        public static IConfiguration? Configuration => _configuration;

        public static void SetSessionData(string key, object value)
        {
            try
            {
                string sValue = JsonSerializer.Serialize(value, JsonOptions);
                if (!string.IsNullOrEmpty(sValue))
                    _httpContextAccessor?.HttpContext?.Session.SetString(key, sValue);
            }
            catch
            {
                // ignore
            }
        }

        public static T? GetSessionData<T>(string key) where T : class
        {
            try
            {
                string sValue = _httpContextAccessor?.HttpContext?.Session.GetString(key) ?? "";
                if (!string.IsNullOrEmpty(sValue))
                    return JsonSerializer.Deserialize<T>(sValue, JsonOptions);
            }
            catch
            {
                // ignore
            }
            return null;
        }

        public static void RemoveSessionData(string key)
        {
            try
            {
                _httpContextAccessor?.HttpContext?.Session.Remove(key);
            }
            catch
            {
                // ignore
            }
        }

        public static string GetConfigValue(string name) => _configuration?[name] ?? "";

        public static int PageSize => int.TryParse(GetConfigValue("PageSize"), out var n) ? n : 12;
    }
}
