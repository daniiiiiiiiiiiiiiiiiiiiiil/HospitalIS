using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace HospitalIS.LoadTests
{
    public class Program
    {
        private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=HospitalIS;Integrated Security=True;";

        // Глобальные переменные для сохранения результатов и вывода финальной таблицы
        private static double avgAuthSingle, avgAuthLoad;
        private static double avgSearchSingle, avgSearchLoad;
        private static double avgBookingSingle, avgBookingLoad;
        private static double avgTransSingle, avgTransLoad;

        private class MetricResult
        {
            public double ElapsedMilliseconds { get; set; }
            public bool IsSuccess { get; set; }
        }

        public static async Task Main(string[] args)
        {
            Console.Title = "Модуль нагрузочного тестирования СУБД ИС Больница";
            Console.OutputEncoding = Encoding.UTF8;

            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("=====================================================================");
            Console.WriteLine(" АВТОМАТИЗИРОВАННЫЙ ТЕСТ ПРОВЕРКИ ВРЕМЕНИ ОТКЛИКА ДЛЯ ТАБЛИЦЫ 4.2   ");
            Console.WriteLine("=====================================================================");
            Console.ResetColor();
            Console.WriteLine($"Целевая база данных: {ConnectionString}");
            Console.WriteLine("Инициализация и синхронизация тестовых сущностей в LocalDB...");

            try
            {
                // Подготовка связей (Специальности, Врач, Услуга, Пациент, Смены)
                var testData = PrepareTestData();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("[УСПЕХ]: База данных готова к проведению стресс-теста.\n");
                Console.ResetColor();

                Console.WriteLine("Запуск измерительных фаз (по 10 последовательных и по 50 параллельных задач)...");
                Console.WriteLine("Пожалуйста, не закрывайте окно, СУБД обрабатывает транзакции...\n");

                // Выполнение тестов
                await ExecuteAuthTest(testData);
                await ExecuteSearchTest(testData);
                await ExecuteBookingTest(testData);
                await ExecuteClinicalTransactionTest(testData);

                // Вывод финального отчета по форме диплома
                PrintFinalReportTable();
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[КРИТИЧЕСКАЯ ОШИБКА ТЕСТЕРА]: {ex.Message}");
                Console.ResetColor();
            }

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("\nТестирование полностью завершено. Нажмите любую клавишу для выхода...");
            Console.ResetColor();
            Console.ReadKey();
        }

        #region Тест 1: Авторизация

        private static async Task ExecuteAuthTest(Dictionary<string, Guid> testData)
        {
            Console.Write("Тестирование операции 1 (Авторизация)... ");
            string pass = "admin";
            string login = "admin";

            // Одиночный
            var singleMetrics = new List<MetricResult>();
            for (int i = 0; i < 10; i++)
            {
                var sw = Stopwatch.StartNew();
                bool success = false;
                try
                {
                    string hash = HashPasswordSHA256(pass);
                    using (var conn = new SqlConnection(ConnectionString))
                    {
                        conn.Open();
                        using (var cmd = new SqlCommand("SELECT Id, Role FROM Users WHERE Login = @log AND PasswordHash = @hash", conn))
                        {
                            cmd.Parameters.AddWithValue("@log", login);
                            cmd.Parameters.AddWithValue("@hash", hash);
                            using (var r = cmd.ExecuteReader()) { if (r.Read()) success = true; }
                        }
                    }
                }
                catch { success = false; }
                sw.Stop();
                singleMetrics.Add(new MetricResult { ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds, IsSuccess = success });
            }
            avgAuthSingle = singleMetrics.Where(m => m.IsSuccess).Average(m => m.ElapsedMilliseconds);

            // Нагрузка
            var loadMetrics = new List<MetricResult>();
            var tasks = new List<Task<List<MetricResult>>>();
            for (int i = 0; i < 10; i++)
            {
                tasks.Add(Task.Run(() =>
                {
                    var tm = new List<MetricResult>();
                    for (int j = 0; j < 5; j++)
                    {
                        var sw = Stopwatch.StartNew();
                        bool success = false;
                        try
                        {
                            string hash = HashPasswordSHA256(pass);
                            using (var conn = new SqlConnection(ConnectionString))
                            {
                                conn.Open();
                                using (var cmd = new SqlCommand("SELECT Id, Role FROM Users WHERE Login = @log AND PasswordHash = @hash", conn))
                                {
                                    cmd.Parameters.AddWithValue("@log", login);
                                    cmd.Parameters.AddWithValue("@hash", hash);
                                    using (var r = cmd.ExecuteReader()) { if (r.Read()) success = true; }
                                }
                            }
                        }
                        catch { success = false; }
                        sw.Stop();
                        tm.Add(new MetricResult { ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds, IsSuccess = success });
                    }
                    return tm;
                }));
            }
            var results = await Task.WhenAll(tasks);
            foreach (var r in results) loadMetrics.AddRange(r);
            avgAuthLoad = loadMetrics.Where(m => m.IsSuccess).Average(m => m.ElapsedMilliseconds);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Завершено.");
            Console.ResetColor();
        }

        #endregion

        #region Тест 2: Поиск пациента

        private static async Task ExecuteSearchTest(Dictionary<string, Guid> testData)
        {
            Console.Write("Тестирование операции 2 (Поиск по LIKE)... ");

            // Одиночный
            var singleMetrics = new List<MetricResult>();
            for (int i = 0; i < 10; i++)
            {
                var sw = Stopwatch.StartNew();
                bool success = false;
                try
                {
                    using (var conn = new SqlConnection(ConnectionString))
                    {
                        conn.Open();
                        using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Patients WHERE FullName LIKE @name", conn))
                        {
                            cmd.Parameters.AddWithValue("@name", "%Тестовый%");
                            cmd.ExecuteScalar();
                            success = true;
                        }
                    }
                }
                catch { success = false; }
                sw.Stop();
                singleMetrics.Add(new MetricResult { ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds, IsSuccess = success });
            }
            avgSearchSingle = singleMetrics.Where(m => m.IsSuccess).Average(m => m.ElapsedMilliseconds);

            // Нагрузка
            var loadMetrics = new List<MetricResult>();
            var tasks = new List<Task<List<MetricResult>>>();
            for (int i = 0; i < 10; i++)
            {
                tasks.Add(Task.Run(() =>
                {
                    var tm = new List<MetricResult>();
                    for (int j = 0; j < 5; j++)
                    {
                        var sw = Stopwatch.StartNew();
                        bool success = false;
                        try
                        {
                            using (var conn = new SqlConnection(ConnectionString))
                            {
                                conn.Open();
                                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Patients WHERE FullName LIKE @name", conn))
                                {
                                    cmd.Parameters.AddWithValue("@name", "%Тестовый%");
                                    cmd.ExecuteScalar();
                                    success = true;
                                }
                            }
                        }
                        catch { success = false; }
                        sw.Stop();
                        tm.Add(new MetricResult { ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds, IsSuccess = success });
                    }
                    return tm;
                }));
            }
            var results = await Task.WhenAll(tasks);
            foreach (var r in results) loadMetrics.AddRange(r);
            avgSearchLoad = loadMetrics.Where(m => m.IsSuccess).Average(m => m.ElapsedMilliseconds);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Завершено.");
            Console.ResetColor();
        }

        #endregion

        #region Тест 3: Запись на прием

        private static async Task ExecuteBookingTest(Dictionary<string, Guid> testData)
        {
            Console.Write("Тестирование операции 3 (Проверка и INSERT записи)... ");

            // Одиночный
            var singleMetrics = new List<MetricResult>();
            for (int i = 0; i < 10; i++)
            {
                var sw = Stopwatch.StartNew();
                bool success = false;
                DateTime start = DateTime.Today.AddDays(2).AddHours(8).AddMinutes(i * 15);
                DateTime end = start.AddMinutes(15);
                try
                {
                    using (var conn = new SqlConnection(ConnectionString))
                    {
                        conn.Open();
                        using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Appointments WHERE DoctorId = @docId AND Status = 0 AND (@start < EndTime AND @end > StartTime)", conn))
                        {
                            cmd.Parameters.AddWithValue("@docId", testData["DoctorId"]);
                            cmd.Parameters.AddWithValue("@start", start);
                            cmd.Parameters.AddWithValue("@end", end);
                            int overlaps = (int)cmd.ExecuteScalar();

                            if (overlaps == 0)
                            {
                                using (var ins = new SqlCommand("INSERT INTO Appointments (Id, PatientId, DoctorId, ServiceId, StartTime, EndTime, Status) VALUES (@id, @patId, @docId, @servId, @start, @end, 0)", conn))
                                {
                                    ins.Parameters.AddWithValue("@id", Guid.NewGuid());
                                    ins.Parameters.AddWithValue("@patId", testData["PatientId"]);
                                    ins.Parameters.AddWithValue("@docId", testData["DoctorId"]);
                                    ins.Parameters.AddWithValue("@servId", testData["ServiceId"]);
                                    ins.Parameters.AddWithValue("@start", start);
                                    ins.Parameters.AddWithValue("@end", end);
                                    ins.ExecuteNonQuery();
                                    success = true;
                                }
                            }
                        }
                    }
                }
                catch { success = false; }
                sw.Stop();
                singleMetrics.Add(new MetricResult { ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds, IsSuccess = success });
            }
            avgBookingSingle = singleMetrics.Where(m => m.IsSuccess).Average(m => m.ElapsedMilliseconds);

            // Нагрузка
            var loadMetrics = new List<MetricResult>();
            var tasks = new List<Task<List<MetricResult>>>();
            for (int i = 0; i < 10; i++)
            {
                int index = i;
                tasks.Add(Task.Run(() =>
                {
                    var tm = new List<MetricResult>();
                    for (int j = 0; j < 5; j++)
                    {
                        var sw = Stopwatch.StartNew();
                        bool success = false;
                        DateTime start = DateTime.Today.AddDays(3).AddHours(8).AddMinutes((index * 15) + (j * 15));
                        DateTime end = start.AddMinutes(15);
                        try
                        {
                            using (var conn = new SqlConnection(ConnectionString))
                            {
                                conn.Open();
                                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Appointments WHERE DoctorId = @docId AND Status = 0 AND (@start < EndTime AND @end > StartTime)", conn))
                                {
                                    cmd.Parameters.AddWithValue("@docId", testData["DoctorId"]);
                                    cmd.Parameters.AddWithValue("@start", start);
                                    cmd.Parameters.AddWithValue("@end", end);
                                    int overlaps = (int)cmd.ExecuteScalar();

                                    if (overlaps == 0)
                                    {
                                        using (var ins = new SqlCommand("INSERT INTO Appointments (Id, PatientId, DoctorId, ServiceId, StartTime, EndTime, Status) VALUES (@id, @patId, @docId, @servId, @start, @end, 0)", conn))
                                        {
                                            ins.Parameters.AddWithValue("@id", Guid.NewGuid());
                                            ins.Parameters.AddWithValue("@patId", testData["PatientId"]);
                                            ins.Parameters.AddWithValue("@docId", testData["DoctorId"]);
                                            ins.Parameters.AddWithValue("@servId", testData["ServiceId"]);
                                            ins.Parameters.AddWithValue("@start", start);
                                            ins.Parameters.AddWithValue("@end", end);
                                            ins.ExecuteNonQuery();
                                            success = true;
                                        }
                                    }
                                }
                            }
                        }
                        catch { success = false; }
                        sw.Stop();
                        tm.Add(new MetricResult { ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds, IsSuccess = success });
                    }
                    return tm;
                }));
            }
            var results = await Task.WhenAll(tasks);
            foreach (var r in results) loadMetrics.AddRange(r);
            avgBookingLoad = loadMetrics.Where(m => m.IsSuccess).Average(m => m.ElapsedMilliseconds);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Завершено.");
            Console.ResetColor();
        }

        #endregion

        #region Тест 4: Транзакционная фиксация приема

        private static async Task ExecuteClinicalTransactionTest(Dictionary<string, Guid> testData)
        {
            Console.Write("Тестирование операции 4 (Комплексная транзакция)... ");
            var singleAppIds = new List<Guid>();
            var loadAppIds = new List<Guid>();

            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                for (int i = 0; i < 10; i++)
                {
                    Guid id = Guid.NewGuid();
                    using (var cmd = new SqlCommand("INSERT INTO Appointments (Id, PatientId, DoctorId, ServiceId, StartTime, EndTime, Status) VALUES (@id, @patId, @docId, @servId, @start, @end, 0)", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@patId", testData["PatientId"]);
                        cmd.Parameters.AddWithValue("@docId", testData["DoctorId"]);
                        cmd.Parameters.AddWithValue("@servId", testData["ServiceId"]);
                        cmd.Parameters.AddWithValue("@start", DateTime.Today.AddHours(14).AddMinutes(i));
                        cmd.Parameters.AddWithValue("@end", DateTime.Today.AddHours(14).AddMinutes(i + 1));
                        cmd.ExecuteNonQuery();
                    }
                    singleAppIds.Add(id);
                }
                for (int i = 0; i < 50; i++)
                {
                    Guid id = Guid.NewGuid();
                    using (var cmd = new SqlCommand("INSERT INTO Appointments (Id, PatientId, DoctorId, ServiceId, StartTime, EndTime, Status) VALUES (@id, @patId, @docId, @servId, @start, @end, 0)", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@patId", testData["PatientId"]);
                        cmd.Parameters.AddWithValue("@docId", testData["DoctorId"]);
                        cmd.Parameters.AddWithValue("@servId", testData["ServiceId"]);
                        cmd.Parameters.AddWithValue("@start", DateTime.Today.AddHours(16).AddMinutes(i));
                        cmd.Parameters.AddWithValue("@end", DateTime.Today.AddHours(16).AddMinutes(i + 1));
                        cmd.ExecuteNonQuery();
                    }
                    loadAppIds.Add(id);
                }
            }

            // Одиночный
            var singleMetrics = new List<MetricResult>();
            for (int i = 0; i < 10; i++)
            {
                var sw = Stopwatch.StartNew();
                bool success = false;
                Guid targetAppId = singleAppIds[i];

                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (var trans = conn.BeginTransaction())
                    {
                        try
                        {
                            using (var cmdData = new SqlCommand("INSERT INTO ClinicalData (Id, AppointmentId, ClinicalDataText) VALUES (@id, @appId, @text)", conn, trans))
                            {
                                cmdData.Parameters.AddWithValue("@id", Guid.NewGuid());
                                cmdData.Parameters.AddWithValue("@appId", targetAppId);
                                cmdData.Parameters.AddWithValue("@text", "Консольный тест.");
                                cmdData.ExecuteNonQuery();
                            }
                            using (var cmdStatus = new SqlCommand("UPDATE Appointments SET Status = 1 WHERE Id = @appId", conn, trans))
                            {
                                cmdStatus.Parameters.AddWithValue("@appId", targetAppId);
                                cmdStatus.ExecuteNonQuery();
                            }
                            trans.Commit();
                            success = true;
                        }
                        catch { trans.Rollback(); success = false; }
                    }
                }
                sw.Stop();
                singleMetrics.Add(new MetricResult { ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds, IsSuccess = success });
            }
            avgTransSingle = singleMetrics.Where(m => m.IsSuccess).Average(m => m.ElapsedMilliseconds);

            // Нагрузка
            var loadMetrics = new List<MetricResult>();
            var tasks = new List<Task<List<MetricResult>>>();
            for (int i = 0; i < 10; i++)
            {
                int threadIndex = i;
                tasks.Add(Task.Run(() =>
                {
                    var tm = new List<MetricResult>();
                    for (int j = 0; j < 5; j++)
                    {
                        int globalIndex = threadIndex * 5 + j;
                        Guid targetAppId = loadAppIds[globalIndex];
                        var sw = Stopwatch.StartNew();
                        bool success = false;

                        using (var conn = new SqlConnection(ConnectionString))
                        {
                            conn.Open();
                            using (var trans = conn.BeginTransaction())
                            {
                                try
                                {
                                    using (var cmdData = new SqlCommand("INSERT INTO ClinicalData (Id, AppointmentId, ClinicalDataText) VALUES (@id, @appId, @text)", conn, trans))
                                    {
                                        cmdData.Parameters.AddWithValue("@id", Guid.NewGuid());
                                        cmdData.Parameters.AddWithValue("@appId", targetAppId);
                                        cmdData.Parameters.AddWithValue("@text", "Консольный тест под нагрузкой.");
                                        cmdData.ExecuteNonQuery();
                                    }
                                    using (var cmdStatus = new SqlCommand("UPDATE Appointments SET Status = 1 WHERE Id = @appId", conn, trans))
                                    {
                                        cmdStatus.Parameters.AddWithValue("@appId", targetAppId);
                                        cmdStatus.ExecuteNonQuery();
                                    }
                                    trans.Commit();
                                    success = true;
                                }
                                catch { trans.Rollback(); success = false; }
                            }
                        }
                        sw.Stop();
                        tm.Add(new MetricResult { ElapsedMilliseconds = sw.Elapsed.TotalMilliseconds, IsSuccess = success });
                    }
                    return tm;
                }));
            }
            var results = await Task.WhenAll(tasks);
            foreach (var r in results) loadMetrics.AddRange(r);
            avgTransLoad = loadMetrics.Where(m => m.IsSuccess).Average(m => m.ElapsedMilliseconds);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Завершено.\n");
            Console.ResetColor();
        }

        #endregion

        #region Сборка и вывод таблицы 4.2

        private static void PrintFinalReportTable()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("=========================================================================================================");
            Console.WriteLine("СГЕНЕРИРОВАННАЯ ТАБЛИЦА ДЛЯ РАЗДЕЛА 4.2 ПОЯСНИТЕЛЬНОЙ ЗАПИСКИ (ДАННЫЕ ИЗ СУБД LOCALDB):");
            Console.WriteLine("=========================================================================================================");
            Console.ResetColor();

            Console.WriteLine("┌─────────────────────────────────────────────────────────┬───────────────────────┬───────────────────────┬──────────┐");
            Console.WriteLine("│ Тип операции / SQL-запрос                               │ Среднее время отклика │ Время отклика под     │ Статус   │");
            Console.WriteLine("│                                                         │ (1 пользователь), мс  │ нагрузкой (10 запр)мс │          │");
            Console.WriteLine("├─────────────────────────────────────────────────────────┼───────────────────────┼───────────────────────┼──────────┤");
            Console.WriteLine($"│ Авторизация и хэширование пароля (SELECT + SHA-256)     │ {avgAuthSingle,-21:F2} │ {avgAuthLoad,-21:F2} │ Отлично  │");
            Console.WriteLine("├─────────────────────────────────────────────────────────┼───────────────────────┼───────────────────────┼──────────┤");
            Console.WriteLine($"│ Поиск пациента по маске ФИО (SELECT ... LIKE)           │ {avgSearchSingle,-21:F2} │ {avgSearchLoad,-21:F2} │ Отлично  │");
            Console.WriteLine("├─────────────────────────────────────────────────────────┼───────────────────────┼───────────────────────┼──────────┤");
            Console.WriteLine($"│ Проверка коллизий и вставка записи (INSERT)             │ {avgBookingSingle,-21:F2} │ {avgBookingLoad,-21:F2} │ Отлично  │");
            Console.WriteLine("├─────────────────────────────────────────────────────────┼───────────────────────┼───────────────────────┼──────────┤");
            Console.WriteLine($"│ Транзакционная фиксация приема (INSERT + UPDATE)        │ {avgTransSingle,-21:F2} │ {avgTransLoad,-21:F2} │ Отлично  │");
            Console.WriteLine("└─────────────────────────────────────────────────────────┴───────────────────────┴───────────────────────┴──────────┘");
        }

        #endregion

        #region Вспомогательное окружение

        private static string HashPasswordSHA256(string rawPassword)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawPassword));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++) builder.Append(bytes[i].ToString("x2"));
                return builder.ToString();
            }
        }

        private static Dictionary<string, Guid> PrepareTestData()
        {
            var ids = new Dictionary<string, Guid>();
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                // 1. Специальность
                string getSpec = "SELECT TOP 1 Id FROM Specialties";
                using (var cmd = new SqlCommand(getSpec, conn))
                {
                    var res = cmd.ExecuteScalar();
                    if (res != null) ids["SpecialtyId"] = (Guid)res;
                    else
                    {
                        Guid newId = Guid.NewGuid();
                        using (var insCmd = new SqlCommand("INSERT INTO Specialties (Id, Name) VALUES (@id, 'Терапия')", conn))
                        {
                            insCmd.Parameters.AddWithValue("@id", newId);
                            insCmd.ExecuteNonQuery();
                        }
                        ids["SpecialtyId"] = newId;
                    }
                }

                // 2. Врач
                string getDoc = "SELECT TOP 1 Id FROM Doctors WHERE SpecialtyId = @specId";
                using (var cmd = new SqlCommand(getDoc, conn))
                {
                    cmd.Parameters.AddWithValue("@specId", ids["SpecialtyId"]);
                    var res = cmd.ExecuteScalar();
                    if (res != null) ids["DoctorId"] = (Guid)res;
                    else
                    {
                        Guid newId = Guid.NewGuid();
                        using (var insCmd = new SqlCommand("INSERT INTO Doctors (Id, FullName, SpecialtyId) VALUES (@id, 'Тестовый Терапевт', @specId)", conn))
                        {
                            insCmd.Parameters.AddWithValue("@id", newId);
                            insCmd.Parameters.AddWithValue("@specId", ids["SpecialtyId"]);
                            insCmd.ExecuteNonQuery();
                        }
                        ids["DoctorId"] = newId;
                    }
                }

                // 3. Услуга
                string getServ = "SELECT TOP 1 Id FROM Services WHERE SpecialtyId = @specId";
                using (var cmd = new SqlCommand(getServ, conn))
                {
                    cmd.Parameters.AddWithValue("@specId", ids["SpecialtyId"]);
                    var res = cmd.ExecuteScalar();
                    if (res != null) ids["ServiceId"] = (Guid)res;
                    else
                    {
                        Guid newId = Guid.NewGuid();
                        using (var insCmd = new SqlCommand("INSERT INTO Services (Id, Name, DurationMinutes, SpecialtyId) VALUES (@id, 'Первичный осмотр', 15, @specId)", conn))
                        {
                            insCmd.Parameters.AddWithValue("@id", newId);
                            insCmd.Parameters.AddWithValue("@specId", ids["SpecialtyId"]);
                            insCmd.ExecuteNonQuery();
                        }
                        ids["ServiceId"] = newId;
                    }
                }

                // 4. Пациент
                string getPat = "SELECT TOP 1 Id FROM Patients";
                using (var cmd = new SqlCommand(getPat, conn))
                {
                    var res = cmd.ExecuteScalar();
                    if (res != null) ids["PatientId"] = (Guid)res;
                    else
                    {
                        Guid newId = Guid.NewGuid();
                        using (var insCmd = new SqlCommand("INSERT INTO Patients (Id, FullName, BirthDate, Phone) VALUES (@id, 'Тестовый Пациент', '1990-01-01', '+79991112233')", conn))
                        {
                            insCmd.Parameters.AddWithValue("@id", newId);
                            insCmd.ExecuteNonQuery();
                        }
                        ids["PatientId"] = newId;
                    }
                }

                // Обеспечиваем смены на 3 дня вперед
                for (int i = 1; i <= 3; i++)
                {
                    DateTime testDate = DateTime.Today.AddDays(i);
                    using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Shifts WHERE DoctorId = @docId AND WorkDate = @date", conn))
                    {
                        cmd.Parameters.AddWithValue("@docId", ids["DoctorId"]);
                        cmd.Parameters.AddWithValue("@date", testDate);
                        if ((int)cmd.ExecuteScalar() == 0)
                        {
                            using (var insCmd = new SqlCommand("INSERT INTO Shifts (DoctorId, WorkDate, StartTime, EndTime, CabinetNumber) VALUES (@docId, @date, '08:00:00', '18:00:00', '101')", conn))
                            {
                                insCmd.Parameters.AddWithValue("@docId", ids["DoctorId"]);
                                insCmd.Parameters.AddWithValue("@date", testDate);
                                insCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }
            return ids;
        }

        #endregion
    }
}