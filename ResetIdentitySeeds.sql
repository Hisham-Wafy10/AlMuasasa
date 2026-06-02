-- Reset Identity Seeds for All Tables
-- Run this after clearing data to ensure IDs start from 1

DBCC CHECKIDENT ('dbo.Invoices', RESEED, 0);
DBCC CHECKIDENT ('dbo.InvoiceItems', RESEED, 0);
DBCC CHECKIDENT ('dbo.Payments', RESEED, 0);
DBCC CHECKIDENT ('dbo.Customers', RESEED, 0);
DBCC CHECKIDENT ('dbo.Suppliers', RESEED, 0);
DBCC CHECKIDENT ('dbo.Products', RESEED, 0);
DBCC CHECKIDENT ('dbo.Categories', RESEED, 0);
DBCC CHECKIDENT ('dbo.StockMovements', RESEED, 0);
DBCC CHECKIDENT ('dbo.Employees', RESEED, 0);
DBCC CHECKIDENT ('dbo.AttendanceRecords', RESEED, 0);
DBCC CHECKIDENT ('dbo.StoreSafes', RESEED, 0);
DBCC CHECKIDENT ('dbo.StoreSettings', RESEED, 0);
DBCC CHECKIDENT ('dbo.AccountTransactions', RESEED, 0);
