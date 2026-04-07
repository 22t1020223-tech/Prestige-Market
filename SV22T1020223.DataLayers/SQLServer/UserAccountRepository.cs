using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020223.DataLayers.Interfaces;
using SV22T1020223.Models.Security;

namespace SV22T1020223.DataLayers.SQLServer
{
    /// <summary>
    /// Xử lý dữ liệu tài khoản nhân viên từ bảng Employees.
    /// </summary>
    public class UserAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public UserAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthenticateAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            const string sql = @"
SELECT
    CAST(e.EmployeeID AS NVARCHAR(50)) AS UserId,
    e.Email AS UserName,
    e.FullName AS DisplayName,
    e.Email,
    ISNULL(NULLIF(LTRIM(RTRIM(e.Photo)), N''), N'nophoto.png') AS Photo,
    ISNULL(NULLIF(LTRIM(RTRIM(e.RoleNames)), N''), N'sales') AS RoleNames
FROM Employees AS e
WHERE e.IsWorking = 1
  AND e.Email = @userName
  AND e.[Password] = @password;";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
        }

        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            const string sql = @"
UPDATE Employees
SET [Password] = @password
WHERE Email = @userName
  AND IsWorking = 1;";

            int rows = await connection.ExecuteAsync(sql, new { userName, password });
            return rows > 0;
        }
    }
}
