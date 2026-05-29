using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace HospitalIS.Testing
{
    /// <summary>
    /// Класс для проведения нагрузочного тестирования транзакционных блоков ИС "Больница".
    /// Имитирует многопоточную работу регистраторов и врачей.
    /// </summary>
    public class LoadTester
    {
        // Строка подключения к базе данных
        private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=HospitalIS;Integrated Security=True;";

        // Структура для хранения результатов замера
        private class MetricResult
        {
            public double ElapsedMilliseconds { get; set; }
            public bool IsSuccess { get; set; }
        }

        public static async Task Main(string[] args)
        {
            Console.Title = "Тестирование производительности ИС 'Больница'";
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Console.WriteLine("=====================================================================");
            Console.WriteLine(" НАГРУЗОЧНОЕ ТЕСТИРОВАНИЕ ТРАНЗАКЦИОННЫХ БЛОКОВ ИС 'БОЛЬНИЦА'       ");
            Console.WriteLine("=====================================================================");
            Console.WriteLine($"Строка подключения: {ConnectionString}");
            Console.WriteLine("Подготовка демонстрационных данных для тестов...");
            
            try
            {
                var testData = PrepareTestData();
                
                Console.WriteLine("\nЗапуск симуляции параллельных запросов...");
                Console.WriteLine("Потоков симуляции: 10 одновременных пользователей.");
                Console.WriteLine("Итераций на одного пользователя: 5 операций.\n");

                // Запуск тестирования сценариев
                await RunAuthAndSearchLoadTest(testData);
                await RunCollisionAndBookingLoadTest(testData);
                await RunClinicalDataTransactionLoadTest(testData);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[ОШИБКА ТЕСТИРОВАНИЯ]: {ex.Message}");
                Console.ResetColor();
            }

            Console.WriteLine("\n=====================================================================");
            Console.WriteLine("Тестирование завершено. Нажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        /// <summary>
        /// Подготовка чистых тестовых ID (сущностей) для прохождения валидаций.
        /// </summary>
        private static Dictionary<string, Guid> PrepareTestData()
        {
            var ids = new Dictionary<string, Guid>();
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();

                // 1. Получаем или создаем специальность
                string getSpec = "SELECT TOP 1 Id FROM Specialties";
                using (var cmd = new SqlCommand(getSpec, conn))
                {
                    var res = cmd.ExecuteScalar();
                    if (res != null) ids["SpecialtyId"] = (Guid)res;
                    else
                    {
                        Guid newId = Guid.NewGuid();
                        string ins = "INSERT INTO Specialties (Id, Name) VALUES (@id, @name)";
                        using (var insCmd = new SqlCommand(ins, conn))
                        {
                            insCmd.Parameters.AddWithValue("@id", newId);
                            insCmd.Parameters.AddWithValue("@name", "Тестовая терапия " + Guid.NewGuid().ToString().Substring(0, 5));
                            insCmd.ExecuteNonQuery();
                        }
                        ids["SpecialtyId"] = newId;
                    }
                }

                // 2. Получаем или создаем врача
                string getDoc = "SELECT TOP 1 Id FROM Doctors WHERE SpecialtyId = @specId";
                using (var cmd = new SqlCommand(getDoc, conn))
                {
                    cmd.Parameters.AddWithValue("@specId", ids["SpecialtyId"]);
                    var res = cmd.ExecuteScalar();
                    if (res != null) ids["DoctorId"] = (Guid)res;
                    else
                    {
                        Guid newId = Guid.NewGuid();
                        string ins = "INSERT INTO Doctors (Id, FullName, SpecialtyId) VALUES (@id, @name, @specId)";
                        using (var insCmd = new SqlCommand(ins, conn))
                        {
                            insCmd.Parameters.AddWithValue("@id", newId);
                            insCmd.Parameters.AddWithValue("@name", "Тестовый Врач В.В.");
                            insCmd.Parameters.AddWithValue("@specId", ids["SpecialtyId"]);
                            insCmd.ExecuteNonQuery();
                        }
                        ids["DoctorId"] = newId;
                    }
                }

                // 3. Получаем или создаем услугу
                string getServ = "SELECT TOP 1 Id FROM Services WHERE SpecialtyId = @specId";
                using (var cmd = new SqlCommand(getServ, conn))
                {
                    cmd.Parameters.AddWithValue("@specId", ids["SpecialtyId"]);
                    var res = cmd.ExecuteScalar();
                    if (res != null) ids["ServiceId"] = (Guid)res;
                    else
                    {
                        Guid newId = Guid.NewGuid();
                        string ins = "INSERT INTO Services (Id, Name, DurationMinutes, SpecialtyId) VALUES (@id, @name, 15, @specId)";
                        using (var insCmd = new SqlCommand(ins, conn))
                        {
                            insCmd.Parameters.AddWithValue("@id", newId);
                            insCmd.Parameters.AddWithValue("@name", "Тестовый прием");
                            insCmd.Parameters.AddWithValue("@specId", ids["SpecialtyId"]);
                            insCmd.ExecuteNonQuery();
                        }
                        ids["ServiceId"] = newId;
                    }
                }

                // 4. Получаем или создаем пациента
                string getPat = "SELECT TOP 1 Id FROM Patients";
                using (var cmd = new SqlCommand(getPat, conn))
                {
                    var res = cmd.ExecuteScalar();
                    if (res != null) ids["PatientId"] = (Guid)res;
                    else
                    {
                        Guid newId = Guid.NewGuid();
                        string ins = "INSERT INTO Patients (Id, FullName, BirthDate, Phone) VALUES (@id, @name, '1990-01-01', '+79991112233')";
                        using (var insCmd = new SqlCommand(ins, conn))
                        {
                            insCmd.Parameters.AddWithValue("@id", newId);
                            insCmd.Parameters.AddWithValue("@name", "Тестовый Пациент П.П.");
                            insCmd.ExecuteNonQuery();
                        }
                        ids["PatientId"] = newId;
                    }
                }

                // 5. Обеспечиваем существование смены врача на будущие даты для теста записи
                DateTime testDate = DateTime.Today.AddDays(1);
                string checkShift = "SELECT COUNT(*) FROM Shifts WHERE DoctorId = @docId AND WorkDate = @date";
                using (var cmd = new SqlCommand(checkShift, conn))
                {
                    cmd.Parameters.AddWithValue("@docId", ids["DoctorId"]);
                    cmd.Parameters.AddWithValue("@date", testDate);
                    int count = (int)cmd.ExecuteScalar();
                    if (count == 0)
                    {
                        string ins = "INSERT INTO Shifts (DoctorId, WorkDate, StartTime, EndTime, CabinetNumber) VALUES (@docId, @date, '08:00:00', '18:00:00', '101')";
                        using (var insCmd = new SqlCommand(ins, conn))
                        {
                            insCmd.Parameters.AddWithValue("@docId", ids["DoctorId"]);
                            insCmd.Parameters.AddWithValue("@date", testDate);
                            insCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            return ids;
        }

        /// <summary>
        /// Тест 1: Имитация авторизации и поиска пациентов по ФИО (Чтение)
        /// </summary>
        private static async Task RunAuthAndSearchLoadTest(Dictionary<string, Guid> testData)
        {
            Console.WriteLine("--- ТЕСТ 1: Поиск пациентов по ФИО (Имитация работы 10 регистраторов) ---");
            int threadsCount = 10;
            int iterations = 5;
            var metrics = new List<MetricResult>();

            List<Task<List<MetricResult>>> tasks = new List<Task<List<MetricResult>>>();

            for (int i = 0; i < threadsCount; i++)
            {
                tasks.Add(Task.Run(() =>
                {
                    var threadMetrics = new List<MetricResult>();
                    for (int j = 0; j < iterations; j++)
                    {
                        var stopwatch = Stopwatch.StartNew();
                        bool success = false;
                        try
                        {
                            using (var conn = new SqlConnection(ConnectionString))
                            {
                                conn.Open();
                                string query = "SELECT COUNT(*) FROM Patients WHERE FullName LIKE @name";
                                using (var cmd = new SqlCommand(query, conn))
                                {
                                    cmd.Parameters.AddWithValue("@name", "%Тестовый%");
                                    cmd.ExecuteScalar();
                                    success = true;
                                }
                            }
                        }
                        catch { success = false; }
                        stopwatch.Stop();
                        threadMetrics.Add(new MetricResult { ElapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds, IsSuccess = success });
                    }
                    return threadMetrics;
                }));
            }

            var results = await Task.WhenAll(tasks);
            foreach (var r in results) metrics.AddRange(r);

            PrintStatistics(metrics);
        }

        /// <summary>
        /// Тест 2: Имитация проверки коллизий и параллельной записи пациентов (Транзакционная запись)
        /// </summary>
        private static async Task RunCollisionAndBookingLoadTest(Dictionary<string, Guid> testData)
        {
            Console.WriteLine("--- ТЕСТ 2: Проверка коллизий и запись на прием (10 регистраторов) ---");
            int threadsCount = 10;
            int iterations = 5;
            var metrics = new List<MetricResult>();

            List<Task<List<MetricResult>>> tasks = new List<Task<List<MetricResult>>>();

            for (int i = 0; i < threadsCount; i++)
            {
                int index = i;
                tasks.Add(Task.Run(() =>
                {
                    var threadMetrics = new List<MetricResult>();
                    for (int j = 0; j < iterations; j++)
                    {
                        var stopwatch = Stopwatch.StartNew();
                        bool success = false;

                        // Сдвигаем время для каждого запроса, чтобы избежать искусственных логических блокировок в тестах
                        DateTime targetStart = DateTime.Today.AddDays(1).AddHours(9).AddMinutes((index * 15) + (j * 15));
                        DateTime targetEnd = targetStart.AddMinutes(15);

                        try
                        {
                            using (var conn = new SqlConnection(ConnectionString))
                            {
                                conn.Open();
                                // Проверка наложения приемов (Бизнес-логика ИС "Больница")
                                string checkQuery = @"
                                    SELECT COUNT(*) FROM Appointments 
                                    WHERE DoctorId = @docId 
                                      AND Status = 0 
                                      AND (@start < EndTime AND @end > StartTime)";

                                int overlaps = 0;
                                using (var cmd = new SqlCommand(checkQuery, conn))
                                {
                                    cmd.Parameters.AddWithValue("@docId", testData["DoctorId"]);
                                    cmd.Parameters.AddWithValue("@start", targetStart);
                                    cmd.Parameters.AddWithValue("@end", targetEnd);
                                    overlaps = (int)cmd.ExecuteScalar();
                                }

                                if (overlaps == 0)
                                {
                                    // Оформление
                                    string ins = "INSERT INTO Appointments (Id, PatientId, DoctorId, ServiceId, StartTime, EndTime, Status) VALUES (@id, @patId, @docId, @servId, @start, @end, 0)";
                                    using (var cmd = new SqlCommand(ins, conn))
                                    {
                                        cmd.Parameters.AddWithValue("@id", Guid.NewGuid());
                                        cmd.Parameters.AddWithValue("@patId", testData["PatientId"]);
                                        cmd.Parameters.AddWithValue("@docId", testData["DoctorId"]);
                                        cmd.Parameters.AddWithValue("@servId", testData["ServiceId"]);
                                        cmd.Parameters.AddWithValue("@start", targetStart);
                                        cmd.Parameters.AddWithValue("@end", targetEnd);
                                        cmd.ExecuteNonQuery();
                                        success = true;
                                    }
                                }
                            }
                        }
                        catch { success = false; }
                        stopwatch.Stop();
                        threadMetrics.Add(new MetricResult { ElapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds, IsSuccess = success });
                    }
                    return threadMetrics;
                }));
            }

            var results = await Task.WhenAll(tasks);
            foreach (var r in results) metrics.AddRange(r);

            PrintStatistics(metrics);
        }

        /// <summary>
        /// Тест 3: Изменение статуса приема и внесение клинических записей (Комплексная транзакция врача)
        /// </summary>
        private static async Task RunClinicalDataTransactionLoadTest(Dictionary<string, Guid> testData)
        {
            Console.WriteLine("--- ТЕСТ 3: Транзакционная фиксация приема врача (10 параллельных врачей) ---");
            int threadsCount = 10;
            int iterations = 5;
            var metrics = new List<MetricResult>();

            // Для тестов подготовим пул ID записей
            List<Guid> appIds = new List<Guid>();
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                for (int i = 0; i < threadsCount * iterations; i++)
                {
                    Guid id = Guid.NewGuid();
                    string ins = "INSERT INTO Appointments (Id, PatientId, DoctorId, ServiceId, StartTime, EndTime, Status) VALUES (@id, @patId, @docId, @servId, @start, @end, 0)";
                    using (var cmd = new SqlCommand(ins, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@patId", testData["PatientId"]);
                        cmd.Parameters.AddWithValue("@docId", testData["DoctorId"]);
                        cmd.Parameters.AddWithValue("@servId", testData["ServiceId"]);
                        cmd.Parameters.AddWithValue("@start", DateTime.Today.AddHours(14).AddMinutes(i));
                        cmd.Parameters.AddWithValue("@end", DateTime.Today.AddHours(14).AddMinutes(i + 1));
                        cmd.ExecuteNonQuery();
                    }
                    appIds.Add(id);
                }
            }

            List<Task<List<MetricResult>>> tasks = new List<Task<List<MetricResult>>>();

            for (int i = 0; i < threadsCount; i++)
            {
                int threadIndex = i;
                tasks.Add(Task.Run(() =>
                {
                    var threadMetrics = new List<MetricResult>();
                    for (int j = 0; j < iterations; j++)
                    {
                        int globalIndex = threadIndex * iterations + j;
                        Guid targetAppId = appIds[globalIndex];

                        var stopwatch = Stopwatch.StartNew();
                        bool success = false;

                        using (var conn = new SqlConnection(ConnectionString))
                        {
                            conn.Open();
                            using (var transaction = conn.BeginTransaction())
                            {
                                try
                                {
                                    // 1. Сохраняем логи
                                    string insData = "INSERT INTO ClinicalData (Id, AppointmentId, ClinicalDataText) VALUES (@id, @appId, @text)";
                                    using (var cmd = new SqlCommand(insData, conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@id", Guid.NewGuid());
                                        cmd.Parameters.AddWithValue("@appId", targetAppId);
                                        cmd.Parameters.AddWithValue("@text", "Результаты тестирования производительности: все показатели в норме.");
                                        cmd.ExecuteNonQuery();
                                    }

                                    // 2. Меняем статус
                                    string updStatus = "UPDATE Appointments SET Status = 1 WHERE Id = @appId";
                                    using (var cmd = new SqlCommand(updStatus, conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@appId", targetAppId);
                                        cmd.ExecuteNonQuery();
                                    }

                                    transaction.Commit();
                                    success = true;
                                }
                                catch
                                {
                                    transaction.Rollback();
                                    success = false;
                                }
                            }
                        }
                        stopwatch.Stop();
                        threadMetrics.Add(new MetricResult { ElapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds, IsSuccess = success });
                    }
                    return threadMetrics;
                }));
            }

            var results = await Task.WhenAll(tasks);
            foreach (var r in results) metrics.AddRange(r);

            PrintStatistics(metrics);
        }

        private static void PrintStatistics(List<MetricResult> metrics)
        {
            var successfulMetrics = metrics.Where(m => m.IsSuccess).ToList();
            int total = metrics.Count;
            int successCount = successfulMetrics.Count;
            int failCount = total - successCount;

            double min = successCount > 0 ? successfulMetrics.Min(m => m.ElapsedMilliseconds) : 0;
            double max = successCount > 0 ? successfulMetrics.Max(m => m.ElapsedMilliseconds) : 0;
            double avg = successCount > 0 ? successfulMetrics.Average(m => m.ElapsedMilliseconds) : 0;

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Успешно завершено транзакций: {successCount}/{total} ({(double)successCount / total * 100:0.##}%)");
            if (failCount > 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Откаты транзакций/Сбои: {failCount}");
            }
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"  Минимальное время отклика (Min Latency): {min:F2} мс");
            Console.WriteLine($"  Максимальное время отклика (Max Latency): {max:F2} мс");
            Console.WriteLine($"  Среднее время отклика (Avg Latency):      {avg:F2} мс");
            Console.ResetColor();
            Console.WriteLine("---------------------------------------------------------------------\n");
        }
    }
}