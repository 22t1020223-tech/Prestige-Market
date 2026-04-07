-- Kiểm tra danh sách đơn hàng và trạng thái
SELECT TOP 20 
    OrderID,
    CustomerID,
    OrderTime,
    Status,
    EmployeeID,
    AcceptTime,
    DeliveryAddress
FROM Orders
ORDER BY OrderID DESC;

-- Kiểm tra trạng thái:
-- 1 = New (Vừa tạo, chưa duyệt)
-- 2 = Accepted (Đã duyệt)
-- 3 = Shipping (Đang giao)
-- 4 = Completed (Hoàn tất)
-- -1 = Cancelled (Hủy)
-- -2 = Rejected (Từ chối)

-- Lọc đơn hàng đã duyệt (Status = 2)
SELECT * 
FROM Orders
WHERE Status = 2
ORDER BY OrderID DESC;

-- Lọc đơn hàng vừa tạo (Status = 1)
SELECT * 
FROM Orders
WHERE Status = 1
ORDER BY OrderID DESC;
