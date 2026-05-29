using System;

namespace HospitalIS
{
    public static class UserSession
    {
        public static Guid UserId { get; set; }
        public static string Login { get; set; }
        public static string Role { get; set; }
        public static Guid? DoctorId { get; set; }

        public static void Clear()
        {
            UserId = Guid.Empty;
            Login = string.Empty;
            Role = string.Empty;
            DoctorId = null;
        }
    }
}