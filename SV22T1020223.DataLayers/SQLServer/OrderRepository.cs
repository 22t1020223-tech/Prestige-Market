using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020223.DataLayers.Interfaces;
using SV22T1020223.Models.Common;
using SV22T1020223.Models.Sales;

namespace SV22T1020223.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các chức năng xử lý dữ liệu cho bảng Orders
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối CSDL</param>
        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách đơn hàng có phân trang
        /// </summary>
        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string countSql = @"SELECT COUNT(* )
                                FROM Orders AS o
                                LEFT JOIN Customers AS c ON c.CustomerID = o.CustomerID
                                WHERE (@Status = 0 OR o.Status = @Status)
                                  AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
                                  AND (@DateTo IS NULL OR o.OrderTime < DATEADD(day, 1, @DateTo))
                                  AND (
                                      @SearchValue = ''
                                      OR ISNULL(c.CustomerName, '') LIKE @SearchValue
                                      OR ISNULL(c.ContactName, '') LIKE @SearchValue
                                  )";

            result.RowCount = await connection.ExecuteScalarAsync<int>(
                countSql,
                new
                {
                    Status = input.Status,
                    DateFrom = input.DateFrom,
                    DateTo = input.DateTo,
                    SearchValue = $"%{input.SearchValue}%"
                });

            if (result.RowCount == 0)
                return result;

            string dataSql = @"SELECT o.*, 
                                      ISNULL(c.CustomerName, '') AS CustomerName,
                                      ISNULL(c.ContactName, '') AS CustomerContactName,
                                      ISNULL(c.Email, '') AS CustomerEmail,
                                      ISNULL(c.Phone, '') AS CustomerPhone,
                                      ISNULL(c.Address, '') AS CustomerAddress
                               FROM Orders AS o
                               LEFT JOIN Customers AS c ON c.CustomerID = o.CustomerID
                               WHERE (@Status = 0 OR o.Status = @Status)
                                 AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
                                 AND (@DateTo IS NULL OR o.OrderTime < DATEADD(day, 1, @DateTo))
                                 AND (
                                     @SearchValue = ''
                                     OR ISNULL(c.CustomerName, '') LIKE @SearchValue
                                     OR ISNULL(c.ContactName, '') LIKE @SearchValue
                                 )
                               ORDER BY o.OrderTime DESC
                               OFFSET @Offset ROWS
                               FETCH NEXT @PageSize ROWS ONLY";

            var data = await connection.QueryAsync<OrderViewInfo>(
                dataSql,
                new
                {
                    Status = input.Status,
                    DateFrom = input.DateFrom,
                    DateTo = input.DateTo,
                    SearchValue = $"%{input.SearchValue}%",
                    Offset = input.Offset,
                    PageSize = input.PageSize
                });

            result.DataItems = data.ToList();
            return result;
        }

        /// <inheritdoc />
        public async Task<PagedResult<OrderViewInfo>> ListByCustomerAsync(int customerID, PaginationSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string countSql = @"SELECT COUNT(*)
                                FROM Orders
                                WHERE CustomerID = @customerID";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, new { customerID });

            if (result.RowCount == 0)
                return result;

            string dataSql = @"SELECT *
                               FROM Orders
                               WHERE CustomerID = @customerID
                               ORDER BY OrderTime DESC
                               OFFSET @Offset ROWS
                               FETCH NEXT @PageSize ROWS ONLY";

            var data = await connection.QueryAsync<OrderViewInfo>(
                dataSql,
                new
                {
                    customerID,
                    Offset = input.Offset,
                    PageSize = input.PageSize
                });

            result.DataItems = data.ToList();
            return result;
        }

        /// <summary>
        /// Lấy thông tin một đơn hàng theo ID
        /// </summary>
        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT o.*,
                                  ISNULL(c.CustomerName, N'') AS CustomerName,
                                  ISNULL(c.ContactName, N'') AS CustomerContactName,
                                  ISNULL(c.Email, N'') AS CustomerEmail,
                                  ISNULL(c.Phone, N'') AS CustomerPhone,
                                  ISNULL(c.Address, N'') AS CustomerAddress,
                                  ISNULL(e.FullName, N'') AS EmployeeName,
                                  ISNULL(s.ShipperName, N'') AS ShipperName,
                                  ISNULL(s.Phone, N'') AS ShipperPhone
                           FROM Orders AS o
                           LEFT JOIN Customers AS c ON c.CustomerID = o.CustomerID
                           LEFT JOIN Employees AS e ON e.EmployeeID = o.EmployeeID
                           LEFT JOIN Shippers AS s ON s.ShipperID = o.ShipperID
                           WHERE o.OrderID = @orderID";

            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID });
        }

        /// <summary>
        /// Thêm đơn hàng mới
        /// </summary>
        public async Task<int> AddAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Orders
                           (CustomerID, EmployeeID, OrderTime, Status, DeliveryProvince, DeliveryAddress)
                           VALUES
                           (@CustomerID, @EmployeeID, @OrderTime, @Status, @DeliveryProvince, @DeliveryAddress);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin đơn hàng
        /// </summary>
        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Orders
                           SET CustomerID = @CustomerID,
                               EmployeeID = @EmployeeID,
                               OrderTime = @OrderTime,
                               Status = @Status,
                               DeliveryProvince = @DeliveryProvince,
                               DeliveryAddress = @DeliveryAddress,
                               AcceptTime = @AcceptTime,
                               ShipperID = @ShipperID,
                               ShippedTime = @ShippedTime,
                               FinishedTime = @FinishedTime
                           WHERE OrderID = @OrderID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng
        /// </summary>
        public async Task<bool> UpdateStatusAsync(int orderID, OrderStatusEnum status, int? employeeID, DateTime? acceptTime, int? shipperID, DateTime? shippedTime, DateTime? finishedTime)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Orders
                           SET Status = @Status,
                               EmployeeID = @EmployeeID,
                               AcceptTime = @AcceptTime,
                               ShipperID = @ShipperID,
                               ShippedTime = @ShippedTime,
                               FinishedTime = @FinishedTime
                           WHERE OrderID = @OrderID";

            int rows = await connection.ExecuteAsync(sql, new {
                OrderID = orderID,
                Status = status,
                EmployeeID = employeeID,
                AcceptTime = acceptTime,
                ShipperID = shipperID,
                ShippedTime = shippedTime,
                FinishedTime = finishedTime
            });

            return rows > 0;
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Orders
                           WHERE OrderID = @orderID";

            int rows = await connection.ExecuteAsync(sql, new { orderID });
            return rows > 0;
        }

        /// <summary>
        /// Lấy danh sách mặt hàng trong đơn hàng
        /// </summary>
        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT od.OrderID, od.ProductID, od.Quantity, od.SalePrice,
                                  CAST(
                                    CASE
                                      WHEN p.ProductID IS NULL THEN N'—'
                                      WHEN NULLIF(LTRIM(RTRIM(ISNULL(p.ProductName, N''))), N'') IS NOT NULL
                                        THEN LTRIM(RTRIM(p.ProductName))
                                      WHEN NULLIF(LTRIM(RTRIM(ISNULL(p.ProductDescription, N''))), N'') IS NOT NULL
                                        THEN LEFT(LTRIM(RTRIM(p.ProductDescription)), 120)
                                      ELSE N'—'
                                    END AS NVARCHAR(500)) AS ProductName,
                                  ISNULL(p.Unit, N'') AS Unit,
                                  ISNULL(NULLIF(LTRIM(RTRIM(p.Photo)), N''), N'no-image.png') AS Photo
                           FROM OrderDetails AS od
                           LEFT JOIN Products AS p ON p.ProductID = od.ProductID
                           WHERE od.OrderID = @orderID";

            var data = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { orderID });
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin chi tiết một mặt hàng trong đơn hàng
        /// </summary>
        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT od.OrderID, od.ProductID, od.Quantity, od.SalePrice,
                                  CAST(
                                    CASE
                                      WHEN p.ProductID IS NULL THEN N'—'
                                      WHEN NULLIF(LTRIM(RTRIM(ISNULL(p.ProductName, N''))), N'') IS NOT NULL
                                        THEN LTRIM(RTRIM(p.ProductName))
                                      WHEN NULLIF(LTRIM(RTRIM(ISNULL(p.ProductDescription, N''))), N'') IS NOT NULL
                                        THEN LEFT(LTRIM(RTRIM(p.ProductDescription)), 120)
                                      ELSE N'—'
                                    END AS NVARCHAR(500)) AS ProductName,
                                  ISNULL(p.Unit, N'') AS Unit,
                                  ISNULL(NULLIF(LTRIM(RTRIM(p.Photo)), N''), N'no-image.png') AS Photo
                           FROM OrderDetails AS od
                           LEFT JOIN Products AS p ON p.ProductID = od.ProductID
                           WHERE od.OrderID = @orderID AND od.ProductID = @productID";

            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(
                sql,
                new { orderID, productID });
        }

        /// <summary>
        /// Thêm mặt hàng vào đơn hàng
        /// </summary>
        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO OrderDetails
                           (OrderID, ProductID, Quantity, SalePrice)
                           VALUES
                           (@OrderID, @ProductID, @Quantity, @SalePrice)";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Cập nhật số lượng và giá bán của mặt hàng trong đơn hàng
        /// </summary>
        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE OrderDetails
                           SET Quantity = @Quantity,
                               SalePrice = @SalePrice
                           WHERE OrderID = @OrderID AND ProductID = @ProductID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa một mặt hàng khỏi đơn hàng
        /// </summary>
        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM OrderDetails
                           WHERE OrderID = @orderID AND ProductID = @productID";

            int rows = await connection.ExecuteAsync(sql, new { orderID, productID });
            return rows > 0;
        }
    }
}