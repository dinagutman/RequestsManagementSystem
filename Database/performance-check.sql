-- =====================================================================
-- Performance check on the 100,000-row test data (see docs/PERFORMANCE.md)
-- Run:  sqlcmd -S "(localdb)\MSSQLLocalDB" -d RequestsManagement -i Database\performance-check.sql
-- The queries are the same shape EF Core generates (parameterized, OFFSET/FETCH paging).
-- =====================================================================
SET NOCOUNT ON;
SELECT COUNT(*) AS TotalRows FROM Requests;
GO

-- Plans (estimated). Shows which index each query uses.
SET SHOWPLAN_TEXT ON;
GO
-- A1. Default list view: page 1, ORDER BY CreatedAt DESC
EXEC sp_executesql N'SELECT * FROM Requests ORDER BY CreatedAt DESC, Id DESC OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY', N'@skip int, @take int', @skip = 0, @take = 20;
-- A2. Filter by status + default sort
EXEC sp_executesql N'SELECT * FROM Requests WHERE Status = @s ORDER BY CreatedAt DESC, Id DESC OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY', N'@s int, @skip int, @take int', @s = 1, @skip = 0, @take = 20;
EXEC sp_executesql N'SELECT COUNT(*) FROM Requests WHERE Status = @s', N'@s int', @s = 1;
-- A3. Filter by organization + date range + default sort
EXEC sp_executesql N'SELECT * FROM Requests WHERE OrganizationName = @o AND CreatedAt >= @f AND CreatedAt < @t ORDER BY CreatedAt DESC, Id DESC OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY', N'@o nvarchar(200), @f datetime2, @t datetime2', @o = N'הראל', @f = '2026-01-01', @t = '2026-07-01';
-- A4. Free-text search (contains)
EXEC sp_executesql N'SELECT COUNT(*) FROM Requests WHERE Title LIKE @q OR OrganizationName LIKE @q', N'@q nvarchar(102)', @q = N'%ביטוח%';
-- B. Aggregations
SELECT Status, COUNT(*) FROM Requests GROUP BY Status;
SELECT Priority, COUNT(*) FROM Requests GROUP BY Priority;
SELECT COUNT(*) FROM Requests WHERE AssignedTo IS NULL AND Status <> 3;
GO
SET SHOWPLAN_TEXT OFF;
GO

-- Actual cost: logical reads + CPU/elapsed time
SET STATISTICS IO ON;
SET STATISTICS TIME ON;
GO
PRINT '=== A1 default list, page 1';
EXEC sp_executesql N'SELECT * FROM Requests ORDER BY CreatedAt DESC, Id DESC OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY', N'@skip int, @take int', @skip = 0, @take = 20;
PRINT '=== A1b default list, deep page (page 2500)';
EXEC sp_executesql N'SELECT * FROM Requests ORDER BY CreatedAt DESC, Id DESC OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY', N'@skip int, @take int', @skip = 49980, @take = 20;
PRINT '=== A2 status filter: page + count';
EXEC sp_executesql N'SELECT * FROM Requests WHERE Status = @s ORDER BY CreatedAt DESC, Id DESC OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY', N'@s int, @skip int, @take int', @s = 1, @skip = 0, @take = 20;
EXEC sp_executesql N'SELECT COUNT(*) FROM Requests WHERE Status = @s', N'@s int', @s = 1;
PRINT '=== A3 organization + date range';
EXEC sp_executesql N'SELECT * FROM Requests WHERE OrganizationName = @o AND CreatedAt >= @f AND CreatedAt < @t ORDER BY CreatedAt DESC, Id DESC OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY', N'@o nvarchar(200), @f datetime2, @t datetime2', @o = N'הראל', @f = '2026-01-01', @t = '2026-07-01';
PRINT '=== A4 text search (LIKE %x%)';
EXEC sp_executesql N'SELECT COUNT(*) FROM Requests WHERE Title LIKE @q OR OrganizationName LIKE @q', N'@q nvarchar(102)', @q = N'%ביטוח%';
PRINT '=== B aggregations';
SELECT Status, COUNT(*) FROM Requests GROUP BY Status;
SELECT Priority, COUNT(*) FROM Requests GROUP BY Priority;
SELECT COUNT(*) FROM Requests WHERE AssignedTo IS NULL AND Status <> 3;
GO
