using Dapper;
using SV22T1020219.DataLayers.Interfaces;
using SV22T1020219.Models.Common;
using SV22T1020219.Models.HR;

namespace SV22T1020219.DataLayers.SQLServer
{
    /// <summary>
    /// Triển khai các phép xử lý dữ liệu cho Entity Employee trên SQL Server sử dụng Dapper
    /// </summary>
    public class EmployeeRepository : BaseRepository, IEmployeeRepository
    {
        public EmployeeRepository(string connectionString) : base(connectionString)
        {
        }

        public async Task<int> AddAsync(Employee data)
        {
            using var connection = GetConnection();
            // CẬP NHẬT: Thêm RoleNames vào câu lệnh INSERT
            string sql = @"
                INSERT INTO Employees (FullName, BirthDate, Address, Phone, Email, Photo, IsWorking, RoleNames)
                VALUES (@FullName, @BirthDate, @Address, @Phone, @Email, @Photo, @IsWorking, @RoleNames);
                
                -- Lấy mã (ID) vừa được tự sinh (IDENTITY)
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = GetConnection();
            string sql = "DELETE FROM Employees WHERE EmployeeID = @EmployeeID";

            int rowsAffected = await connection.ExecuteAsync(sql, new { EmployeeID = id });
            return rowsAffected > 0;
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = GetConnection();
            string sql = "SELECT * FROM Employees WHERE EmployeeID = @EmployeeID";

            return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { EmployeeID = id });
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = GetConnection();

            string sql = @"
                IF EXISTS(SELECT 1 FROM Orders WHERE EmployeeID = @EmployeeID)
                    SELECT 1;
                ELSE 
                    SELECT 0;";

            return await connection.ExecuteScalarAsync<bool>(sql, new { EmployeeID = id });
        }

        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            var result = new PagedResult<Employee>
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string searchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%";

            using var connection = GetConnection();

            string countSql = @"
                SELECT COUNT(*)
                FROM Employees
                WHERE (@SearchValue = N'') 
                   OR (FullName LIKE @SearchValue) 
                   OR (Phone LIKE @SearchValue)
                   OR (Email LIKE @SearchValue)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, new { SearchValue = searchValue });

            if (result.RowCount > 0)
            {
                if (input.PageSize == 0)
                {
                    string queryAllSql = @"
                        SELECT *
                        FROM Employees
                        WHERE (@SearchValue = N'') 
                           OR (FullName LIKE @SearchValue) 
                           OR (Phone LIKE @SearchValue)
                           OR (Email LIKE @SearchValue)
                        ORDER BY FullName";

                    var data = await connection.QueryAsync<Employee>(queryAllSql, new { SearchValue = searchValue });
                    result.DataItems = data.ToList();
                }
                else
                {
                    string queryPagedSql = @"
                        SELECT *
                        FROM Employees
                        WHERE (@SearchValue = N'') 
                           OR (FullName LIKE @SearchValue) 
                           OR (Phone LIKE @SearchValue)
                           OR (Email LIKE @SearchValue)
                        ORDER BY FullName
                        OFFSET @Offset ROWS
                        FETCH NEXT @PageSize ROWS ONLY";

                    var data = await connection.QueryAsync<Employee>(queryPagedSql, new
                    {
                        SearchValue = searchValue,
                        Offset = input.Offset,
                        PageSize = input.PageSize
                    });

                    result.DataItems = data.ToList();
                }
            }

            return result;
        }

        public async Task<bool> UpdateAsync(Employee data)
        {
            using var connection = GetConnection();
            // CẬP NHẬT: Thêm RoleNames vào câu lệnh UPDATE
            string sql = @"
                UPDATE Employees
                SET FullName = @FullName,
                    BirthDate = @BirthDate,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email,
                    Photo = @Photo,
                    IsWorking = @IsWorking,
                    RoleNames = @RoleNames
                WHERE EmployeeID = @EmployeeID";

            int rowsAffected = await connection.ExecuteAsync(sql, data);
            return rowsAffected > 0;
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = GetConnection();

            string sql = @"
                IF EXISTS (
                    SELECT 1 
                    FROM Employees 
                    WHERE Email = @Email AND (@EmployeeID = 0 OR EmployeeID <> @EmployeeID)
                )
                    SELECT 1;
                ELSE
                    SELECT 0;";

            bool isExists = await connection.ExecuteScalarAsync<bool>(sql, new { Email = email, EmployeeID = id });

            return !isExists;
        }
    }
}