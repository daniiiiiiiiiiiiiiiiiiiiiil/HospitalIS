using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HospitalIS
{
    public partial class RegistrarRequestsForm : Form
    {
        private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=HospitalIS;Integrated Security=True;";

        private DataGridView dgvRequests;
        private DateTimePicker dtpAppointmentTime;
        private Button btnApprove;

        public RegistrarRequestsForm()
        {
            InitializeDynamicComponents();
            LoadActiveRequests();
        }
        private void RegistrarRequestsForm_Load(object sender, EventArgs e)
        {
        }

        private void InitializeDynamicComponents()
        {
            this.Icon = new System.Drawing.Icon(@"C:\Users\Admin\source\repos\HospitalIS\HospitalIS\icon.ico");
            this.Text = "Обработка электронных заявок от врачей";
            this.Size = new Size(850, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.WhiteSmoke;

            Label lblTitle = new Label { Text = "Активные электронные заявки на повторный прием:", Location = new Point(20, 15), Size = new Size(400, 20), Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            dgvRequests = new DataGridView
            {
                Location = new Point(20, 40),
                Size = new Size(790, 280),
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };

            GroupBox gbAction = new GroupBox { Text = "Назначение параметров талона по выбранной заявке", Location = new Point(20, 335), Size = new Size(790, 120), Font = new Font("Segoe UI", 9, FontStyle.Bold) };

            Label lblTime = new Label { Text = "Дата и время приема:", Location = new Point(20, 35), Size = new Size(150, 20), Font = new Font("Segoe UI", 9, FontStyle.Regular) };
            dtpAppointmentTime = new DateTimePicker
            {
                Location = new Point(20, 60),
                Size = new Size(220, 25),
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy HH:mm"
            };

            btnApprove = new Button
            {
                Text = "Утвердить заявку и создать запись на прием",
                Location = new Point(280, 55),
                Size = new Size(480, 35),
                BackColor = Color.DarkGreen,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            btnApprove.Click += BtnApprove_Click;

            gbAction.Controls.AddRange(new Control[] { lblTime, dtpAppointmentTime, btnApprove });
            this.Controls.AddRange(new Control[] { lblTitle, dgvRequests, gbAction });
        }

        private void LoadActiveRequests()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                // Получаем подробные данные: кто направил, кого направил, к кому и когда
                string query = @"
                    SELECT r.Id as [RequestId],
                           r.RequestDate as [Дата заявки],
                           p.FullName as [Пациент],
                           p.Id as [PatientId],
                           dSource.FullName as [Направил врач],
                           dTarget.FullName as [Целевой врач],
                           r.TargetDoctorId as [TargetDoctorId],
                           aOld.ServiceId as [ServiceId]
                    FROM DoctorRequests r
                    JOIN Appointments aOld ON r.AppointmentId = aOld.Id
                    JOIN Patients p ON aOld.PatientId = p.Id
                    JOIN Doctors dSource ON aOld.DoctorId = dSource.Id
                    JOIN Doctors dTarget ON r.TargetDoctorId = dTarget.Id
                    WHERE r.Status = 0
                    ORDER BY r.RequestDate ASC";

                using (var cmd = new SqlCommand(query, conn))
                {
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvRequests.DataSource = dt;
                }
            }

            // Прячем системные столбцы идентификаторов
            if (dgvRequests.Columns["RequestId"] != null) dgvRequests.Columns["RequestId"].Visible = false;
            if (dgvRequests.Columns["PatientId"] != null) dgvRequests.Columns["PatientId"].Visible = false;
            if (dgvRequests.Columns["TargetDoctorId"] != null) dgvRequests.Columns["TargetDoctorId"].Visible = false;
            if (dgvRequests.Columns["ServiceId"] != null) dgvRequests.Columns["ServiceId"].Visible = false;
        }

        private void BtnApprove_Click(object sender, EventArgs e)
        {
            if (dgvRequests.SelectedRows.Count == 0)
            {
                MessageBox.Show("Пожалуйста, выберите заявку из списка.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedRow = dgvRequests.SelectedRows[0];
            Guid requestId = (Guid)selectedRow.Cells["RequestId"].Value;
            Guid patientId = (Guid)selectedRow.Cells["PatientId"].Value;
            Guid targetDoctorId = (Guid)selectedRow.Cells["TargetDoctorId"].Value;
            Guid serviceId = (Guid)selectedRow.Cells["ServiceId"].Value;

            DateTime startTime = dtpAppointmentTime.Value;
            DateTime endTime = startTime.AddMinutes(15); // Стандартный интервал длительности приема 15 мин

            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Проверяем коллизии на это время у выбранного врача (чтобы избежать накладок)
                        string checkSql = @"SELECT COUNT(*) FROM Appointments 
                                            WHERE DoctorId = @docId AND Status = 0 
                                            AND (@start < EndTime AND @end > StartTime)";

                        using (var checkCmd = new SqlCommand(checkSql, conn, transaction))
                        {
                            checkCmd.Parameters.AddWithValue("@docId", targetDoctorId);
                            checkCmd.Parameters.AddWithValue("@start", startTime);
                            checkCmd.Parameters.AddWithValue("@end", endTime);

                            int count = (int)checkCmd.ExecuteScalar();
                            if (count > 0)
                            {
                                MessageBox.Show("Выбранное временное окно уже занято другим талоном у данного врача!", "Конфликт времени", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                transaction.Rollback();
                                return;
                            }
                        }

                        // 2. Создаем новую запись на прием (INSERT INTO Appointments)
                        string insertAppSql = @"INSERT INTO Appointments (Id, PatientId, DoctorId, ServiceId, StartTime, EndTime, Status) 
                                                VALUES (@id, @patId, @docId, @servId, @start, @end, 0)";
                        using (var insCmd = new SqlCommand(insertAppSql, conn, transaction))
                        {
                            insCmd.Parameters.AddWithValue("@id", Guid.NewGuid());
                            insCmd.Parameters.AddWithValue("@patId", patientId);
                            insCmd.Parameters.AddWithValue("@docId", targetDoctorId);
                            insCmd.Parameters.AddWithValue("@servId", serviceId);
                            insCmd.Parameters.AddWithValue("@start", startTime);
                            insCmd.Parameters.AddWithValue("@end", endTime);
                            insCmd.ExecuteNonQuery();
                        }

                        // 3. Обновляем статус заявки на "Проведено/Назначено" (Status = 1)
                        string updateReqSql = "UPDATE DoctorRequests SET Status = 1 WHERE Id = @reqId";
                        using (var updCmd = new SqlCommand(updateReqSql, conn, transaction))
                        {
                            updCmd.Parameters.AddWithValue("@reqId", requestId);
                            updCmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        MessageBox.Show("Заявка успешно обработана, талон на прием зафиксирован.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show($"Ошибка выполнения транзакции СУБД: {ex.Message}", "Критическая ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            LoadActiveRequests(); // Обновляем сетку
        }
    }
}