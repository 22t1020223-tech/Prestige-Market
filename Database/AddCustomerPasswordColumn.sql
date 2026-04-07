-- Chạy trên LiteCommerceDB nếu bảng Customers chưa có cột Password (đăng nhập cửa hàng Shop).
IF COL_LENGTH('dbo.Customers', 'Password') IS NULL
BEGIN
    ALTER TABLE dbo.Customers ADD Password NVARCHAR(32) NULL;
END
GO
