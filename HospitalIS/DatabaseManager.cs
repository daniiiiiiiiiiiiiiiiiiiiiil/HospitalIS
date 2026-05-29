using System;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace HospitalIS
{
    public static class DatabaseManager
    {
        private const string ServerConnectionString = @"Server=(localdb)\MSSQLLocalDB;Integrated Security=True;";
        public const string DbConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=HospitalIS;Integrated Security=True;";

        public static void InitializeDatabase()
        {
            using (SqlConnection conn = new SqlConnection(ServerConnectionString))
            {
                conn.Open();
                string checkDbQuery = "SELECT database_id FROM sys.databases WHERE Name = 'HospitalIS'";
                bool dbExists = false;
                using (SqlCommand cmd = new SqlCommand(checkDbQuery, conn))
                {
                    object result = cmd.ExecuteScalar();
                    dbExists = (result != null);
                }

                if (!dbExists)
                {
                    using (SqlCommand cmd = new SqlCommand("CREATE DATABASE HospitalIS", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                    CreateTables();
                }
            }
        }

        private static void CreateTables()
        {
            using (SqlConnection conn = new SqlConnection(DbConnectionString))
            {
                conn.Open();

                string createTablesScript = @"
    -- Таблица Специальностей
    CREATE TABLE Specialties (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        Name NVARCHAR(100) UNIQUE NOT NULL
    );

    -- Таблица Врачей
    CREATE TABLE Doctors (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        FullName NVARCHAR(255) NOT NULL,
        SpecialtyId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Specialties(Id)
    );

    -- Таблица Услуг
    CREATE TABLE Services (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        Name NVARCHAR(200) NOT NULL,
        DurationMinutes INT NOT NULL CHECK (DurationMinutes > 0),
        SpecialtyId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Specialties(Id)
    );

    -- Таблица Смен
    CREATE TABLE Shifts (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        DoctorId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Doctors(Id),
        WorkDate DATE NOT NULL,
        StartTime TIME NOT NULL,
        EndTime TIME NOT NULL,
        CabinetNumber NVARCHAR(10) NOT NULL,
        CONSTRAINT CHK_Shifts_Time CHECK (EndTime > StartTime)
    );

    -- Таблица Пациентов
    CREATE TABLE Patients (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        FullName NVARCHAR(255) NOT NULL,
        BirthDate DATE NOT NULL,
        Phone NVARCHAR(20) NULL
    );

    -- Таблица Записей
    CREATE TABLE Appointments (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        PatientId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Patients(Id),
        DoctorId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Doctors(Id),
        ServiceId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Services(Id),
        StartTime DATETIME NOT NULL,
        EndTime DATETIME NOT NULL,
        Status INT NOT NULL DEFAULT 0,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT CHK_App_Time CHECK (EndTime > StartTime)
    );

    -- Таблица Клинических данных
    CREATE TABLE ClinicalData (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        AppointmentId UNIQUEIDENTIFIER NOT NULL UNIQUE FOREIGN KEY REFERENCES Appointments(Id),
        ClinicalDataText NVARCHAR(MAX) NULL
    );

    -- НОВАЯ: Таблица Электронных заявок от врачей на повторный прием
    CREATE TABLE DoctorRequests (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        AppointmentId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Appointments(Id),
        TargetDoctorId UNIQUEIDENTIFIER NOT NULL FOREIGN KEY REFERENCES Doctors(Id),
        RequestDate DATETIME NOT NULL,
        Status INT NOT NULL DEFAULT 0 -- 0 - ожидает, 1 - обработана
    );

    -- Таблица Пользователей системы
    CREATE TABLE Users (
        Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
        Login NVARCHAR(50) UNIQUE NOT NULL,
        PasswordHash NVARCHAR(256) NOT NULL,
        Role NVARCHAR(20) NOT NULL,
        DoctorId UNIQUEIDENTIFIER NULL FOREIGN KEY REFERENCES Doctors(Id)
    );
";

                using (SqlCommand cmd = new SqlCommand(createTablesScript, conn))
                {
                    cmd.ExecuteNonQuery();
                }

                // Вставка демонстрационных данных для удобства первого запуска и тестирования ролей
                Guid defaultSpecialtyId = Guid.NewGuid();
                Guid defaultDoctorId = Guid.NewGuid();

                // 1. Создание специальности по умолчанию
                string insertSpec = "INSERT INTO Specialties (Id, Name) VALUES (@id, @name)";
                using (SqlCommand cmd = new SqlCommand(insertSpec, conn))
                {
                    cmd.Parameters.AddWithValue("@id", defaultSpecialtyId);
                    cmd.Parameters.AddWithValue("@name", "Терапия");
                    cmd.ExecuteNonQuery();
                }

                // 2. Создание врача по умолчанию
                string insertDoc = "INSERT INTO Doctors (Id, FullName, SpecialtyId) VALUES (@id, @name, @specId)";
                using (SqlCommand cmd = new SqlCommand(insertDoc, conn))
                {
                    cmd.Parameters.AddWithValue("@id", defaultDoctorId);
                    cmd.Parameters.AddWithValue("@name", "Иванов Иван Иванович");
                    cmd.Parameters.AddWithValue("@specId", defaultSpecialtyId);
                    cmd.ExecuteNonQuery();
                }

                // 3. Создание учетных записей пользователей разных ролей
                string adminHash = HashPassword("admin");
                string registrarHash = HashPassword("registrar");
                string doctorHash = HashPassword("doctor");

                // Администратор (admin / admin)
                string insertAdmin = $"INSERT INTO Users (Login, PasswordHash, Role) VALUES ('admin', '{adminHash}', 'Admin')";
                using (SqlCommand cmd = new SqlCommand(insertAdmin, conn)) { cmd.ExecuteNonQuery(); }

                // Регистратор (registrar / registrar)
                string insertRegistrar = $"INSERT INTO Users (Login, PasswordHash, Role) VALUES ('registrar', '{registrarHash}', 'Registrar')";
                using (SqlCommand cmd = new SqlCommand(insertRegistrar, conn)) { cmd.ExecuteNonQuery(); }

                // Врач (doctor / doctor), привязанный к созданному врачу
                string insertDoctorUser = "INSERT INTO Users (Login, PasswordHash, Role, DoctorId) VALUES ('doctor', @hash, 'Doctor', @docId)";
                using (SqlCommand cmd = new SqlCommand(insertDoctorUser, conn))
                {
                    cmd.Parameters.AddWithValue("@hash", doctorHash);
                    cmd.Parameters.AddWithValue("@docId", defaultDoctorId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static string HashPassword(string rawPassword)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawPassword));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }
}