using Microsoft.AspNetCore.Http;
using System.Text.Json;

namespace SV22T1020219.Shop
{
    public static class SessionExtensions
    {
        // Hàm lưu Object phức tạp vào Session
        public static void Set<T>(this ISession session, string key, T value)
        {
            session.SetString(key, JsonSerializer.Serialize(value));
        }

        // Hàm lấy Object phức tạp từ Session ra
        public static T? Get<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default : JsonSerializer.Deserialize<T>(value);
        }
    }
}