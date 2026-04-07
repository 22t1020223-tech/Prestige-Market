using SV22T1020223.DataLayers.Interfaces;
using SV22T1020223.DataLayers.SQLServer;
using SV22T1020223.Models.Security;

namespace SV22T1020223.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng xác thực tài khoản nhân viên.
    /// </summary>
    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository userDB;

        static SecurityDataService()
        {
            userDB = new UserAccountRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Lấy thông tin tài khoản dựa vào tên đăng nhập và mật khẩu đã băm.
        /// </summary>
        public static async Task<UserAccount?> AuthorizeEmployeeAsync(string userName, string hashedPassword)
        {
            return await userDB.AuthenticateAsync(userName, hashedPassword);
        }

        public static async Task<bool> ChangePasswordAsync(string userName, string hashedPassword)
        {
            return await userDB.ChangePasswordAsync(userName, hashedPassword);
        }
    }
}
