using SV22T1020219.DataLayers.SQLServer;
using SV22T1020219.Models.Security;
using System.Threading.Tasks;

namespace SV22T1020219.BusinessLayers
{
    public static class SecurityDataService
    {
        // 1. KHAI BÁO BIẾN CHO CẢ 2 BÊN
        private static UserAccountRepository employeeAccountDB = null!;
        private static CustomerAccountRepository customerAccountDB = null!; // Dòng mới thêm

        public static void Init(string connectionString)
        {
            // 2. KHỞI TẠO CHO CẢ 2 BÊN
            employeeAccountDB = new UserAccountRepository(connectionString);
            customerAccountDB = new CustomerAccountRepository(connectionString); // Dòng mới thêm
        }

        public static async Task<UserAccount?> EmployeeAuthorizeAsync(string userName, string password)
        {
            return await Task.Run(() =>
            {
                return employeeAccountDB.Authorize(userName, password);
            });
        }

        public static bool ChangePassword(string userName, string oldPassword, string newPassword)
        {
            return employeeAccountDB.ChangePassword(userName, oldPassword, newPassword);
        }

        public static bool ResetPassword(string employeeId, string newPassword)
        {
            return employeeAccountDB.ResetPassword(employeeId, newPassword);
        }


        public static async Task<UserAccount?> CustomerAuthorizeAsync(string userName, string password)
        {
            return await customerAccountDB.AuthorizeAsync(userName, password);
        }

        /// <summary>
        /// Admin đặt lại mật khẩu cho khách hàng
        /// Hàm này chính là hàm mà CustomerController đang gào thét đòi tìm!
        /// </summary>
        public static async Task<bool> ResetCustomerPasswordAsync(string email, string newPassword)
        {
            return await customerAccountDB.ChangePasswordAsync(email, newPassword);
        }
    }
}