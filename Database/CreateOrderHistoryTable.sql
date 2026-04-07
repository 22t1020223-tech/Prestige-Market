-- Tạo bảng lịch sử duyệt đơn hàng
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'OrderHistory')
BEGIN
    CREATE TABLE OrderHistory (
        HistoryID INT PRIMARY KEY IDENTITY(1,1),
        OrderID INT NOT NULL,
        OldStatus INT,
        NewStatus INT NOT NULL,
        EmployeeID INT,
        ChangedTime DATETIME2 DEFAULT GETUTCDATE(),
        Notes NVARCHAR(MAX),
        CONSTRAINT FK_OrderHistory_Order FOREIGN KEY (OrderID) REFERENCES Orders(OrderID)
    );
    
    CREATE INDEX IX_OrderHistory_OrderID ON OrderHistory(OrderID);
    CREATE INDEX IX_OrderHistory_ChangedTime ON OrderHistory(ChangedTime);
END
GO
