using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HospitalIS
{
    public partial class DoctorRequestsForm : Form
    {
        private const string ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=HospitalIS;Integrated Security=True;";
        private Guid _currentDoctorId;

        // Элементы управления
        private ComboBox cbAppointments;
        private ComboBox cbTargetDoctors;
        private Button btnSendRequest;
        private DataGridView dgvMyRequests;

        public DoctorRequestsForm(Guid doctorId)
        {
            _currentDoctorId = doctorId;
            EnsureTableExists();
            InitializeDynamicComponents();
            LoadDoctorAppointments();
            LoadAllDoctors();
            LoadMyActiveRequests();
        }
        private void DoctorRequestsForm_Load(object sender, EventArgs e)
        {
        }

        private void EnsureTableExists()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = @"
                    IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DoctorRequests]') AND type in (N'U'))
                    BEGIN
                        CREATE TABLE [dbo].[DoctorRequests] (
                            [Id] UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                            [AppointmentId] UNIQUEIDENTIFIER NOT NULL,
                            [TargetDoctorId] UNIQUEIDENTIFIER NOT NULL,
                            [RequestDate] DATETIME NOT NULL,
                            [Status] INT NOT NULL DEFAULT 0
                        )
                    END";
                using (var cmd = new SqlCommand(sql, conn)) { cmd.ExecuteNonQuery(); }
            }
        }

        private void InitializeDynamicComponents()
        {
            this.Icon = new System.Drawing.Icon(@"C:\Users\Admin\source\repos\HospitalIS\HospitalIS\icon.ico");
            this.Text = "Назначение повторных записей (Электронные заявки)";
            this.Size = new Size(750, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.WhiteSmoke;

            Label lblApp = new Label { Text = "Выберите завершенный прием / пациента:", Location = new Point(20, 20), Size = new Size(300, 20), Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbAppointments = new ComboBox { Location = new Point(20, 45), Size = new Size(320, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            Label lblDoc = new Label { Text = "Направить к врачу (выберите специалиста):", Location = new Point(360, 20), Size = new Size(300, 20), Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbTargetDoctors = new ComboBox { Location = new Point(360, 45), Size = new Size(340, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            btnSendRequest = new Button
            {
                Text = "Отправить электронную заявку в регистратуру",
                Location = new Point(20, 90),
                Size = new Size(680, 35),
                BackColor = Color.SteelBlue,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            btnSendRequest.Click += BtnSendRequest_Click;

            Label lblGrid = new Label { Text = "История отправленных вами заявок, ожидающих обработки:", Location = new Point(20, 145), Size = new Size(500, 20), Font = new Font("Segoe UI", 9, FontStyle.Italic) };

            dgvMyRequests = new DataGridView
            {
                Location = new Point(20, 170),
                Size = new Size(680, 260),
                AllowUserToAddRows = false,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.Fixed3D
            };

            this.Controls.AddRange(new Control[] { lblApp, cbAppointments, lblDoc, cbTargetDoctors, btnSendRequest, lblGrid, dgvMyRequests });
        }

        private void LoadDoctorAppointments()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                // Загружаем приемы данного врача, которые уже завершены (Status = 1)
                string query = @"
                    SELECT a.Id, p.FullName + ' (от ' + CONVERT(varchar, a.StartTime, 104) + ')' as DisplayName
                    FROM Appointments a
                    JOIN Patients p ON a.PatientId = p.Id
                    WHERE a.DoctorId = @docId AND a.Status = 1
                    ORDER BY a.StartTime DESC";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@docId", _currentDoctorId);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    cbAppointments.DisplayMember = "DisplayName";
                    cbAppointments.ValueMember = "Id";
                    cbAppointments.DataSource = dt;
                }
            }
        }

        private void LoadAllDoctors()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = "SELECT Id, FullName FROM Doctors ORDER BY FullName";
                using (var cmd = new SqlCommand(query, conn))
                {
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    cbTargetDoctors.DisplayMember = "FullName";
                    cbTargetDoctors.ValueMember = "Id";
                    cbTargetDoctors.DataSource = dt;
                }
            }
        }

        private void LoadMyActiveRequests()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string query = @"
                    SELECT r.RequestDate as [Дата заявки], p.FullName as [Пациент], d.FullName as [К кому направлен],
                           CASE WHEN r.Status = 0 THEN 'В очереди' ELSE 'Назначено' END as [Статус]
                    FROM DoctorRequests r
                    JOIN Appointments a ON r.AppointmentId = a.Id
                    JOIN Patients p ON a.PatientId = p.Id
                    JOIN Doctors d ON r.TargetDoctorId = d.Id
                    WHERE a.DoctorId = @myDocId
                    ORDER BY r.RequestDate DESC";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@myDocId", _currentDoctorId);
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvMyRequests.DataSource = dt;
                }
            }
        }

        private void BtnSendRequest_Click(object sender, EventArgs e)
        {
            if (cbAppointments.SelectedValue == null || cbTargetDoctors.SelectedValue == null)
            {
                MessageBox.Show("Пожалуйста, выберите пациента и целевого врача.", "Предупреждение", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string insertSql = "INSERT INTO DoctorRequests (Id, AppointmentId, TargetDoctorId, RequestDate, Status) VALUES (@id, @appId, @targetDocId, @date, 0)";
                using (var cmd = new SqlCommand(insertSql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", Guid.NewGuid());
                    cmd.Parameters.AddWithValue("@appId", cbAppointments.SelectedValue);
                    cmd.Parameters.AddWithValue("@targetDocId", cbTargetDoctors.SelectedValue);
                    cmd.Parameters.AddWithValue("@date", DateTime.Now);

                    cmd.ExecuteNonQuery();
                }
            }

            MessageBox.Show("Электронная заявка успешно отправлена на пульт регистратуры.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            LoadMyActiveRequests();
        }
    }
}