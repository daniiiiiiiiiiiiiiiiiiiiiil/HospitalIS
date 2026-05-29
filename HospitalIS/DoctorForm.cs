using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HospitalIS
{
    public partial class DoctorForm : Form
    {
        // --- Левая панель: Приемы ---
        private DataGridView gridAppointments;
        private Button btnRefresh;
        private DateTimePicker dtpFilterDate;

        // --- Правая панель: Клинические данные ---
        private Label lblCurrentPatient;
        private Label lblServiceInfo;
        private TextBox txtClinicalData;
        private Button btnCompleteAppointment;

        private Guid? selectedAppointmentId = null;
        private int currentStatus = 0;

        public DoctorForm()
        {
            InitializeDynamicComponents();
            LoadAppointments(DateTime.Today);
        }

        private void DoctorForm_Load(object sender, EventArgs e)
        {
        }

        private void InitializeDynamicComponents()
        {
            this.Icon = new System.Drawing.Icon(@"C:\Users\Admin\source\repos\HospitalIS\HospitalIS\icon.ico");
            this.Text = "Рабочее место врача";
            this.Size = new Size(950, 650);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.WhiteSmoke;

            if (!UserSession.DoctorId.HasValue)
            {
                MessageBox.Show("Ошибка доступа. Ваша учетная запись не привязана к профилю врача.", "Критическая ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
                return;
            }

            // ================= ЛЕВАЯ ЧАСТЬ (ПРИЕМЫ) =================
            Label lblAppTitle = new Label() { Text = "Мои приемы", Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(20, 10), AutoSize = true };
            this.Controls.Add(lblAppTitle);

            Label lblFilter = new Label() { Text = "Дата:", Location = new Point(20, 45), AutoSize = true };
            dtpFilterDate = new DateTimePicker() { Location = new Point(65, 42), Size = new Size(130, 25), Format = DateTimePickerFormat.Short };
            dtpFilterDate.ValueChanged += (s, e) => LoadAppointments(dtpFilterDate.Value.Date);

            btnRefresh = new Button() { Text = "Обновить", Location = new Point(205, 40), Size = new Size(100, 27), BackColor = Color.LightGray, FlatStyle = FlatStyle.Flat };
            btnRefresh.Click += (s, e) => LoadAppointments(dtpFilterDate.Value.Date);

            this.Controls.Add(lblFilter); this.Controls.Add(dtpFilterDate); this.Controls.Add(btnRefresh);

            gridAppointments = new DataGridView() { Location = new Point(20, 80), Size = new Size(400, 500), ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, MultiSelect = false };
            gridAppointments.SelectionChanged += GridAppointments_SelectionChanged;
            this.Controls.Add(gridAppointments);

            // Разделитель
            this.Controls.Add(new Label() { BorderStyle = BorderStyle.Fixed3D, Location = new Point(440, 10), Size = new Size(2, 580) });

            // ================= ПРАВАЯ ЧАСТЬ (КЛИНИЧЕСКИЕ ДАННЫЕ) =================
            Label lblClinTitle = new Label() { Text = "Электронная карта приема", Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(460, 10), AutoSize = true };
            this.Controls.Add(lblClinTitle);

            lblCurrentPatient = new Label() { Text = "Пациент не выбран", Font = new Font("Segoe UI", 11, FontStyle.Italic), ForeColor = Color.DarkRed, Location = new Point(460, 45), AutoSize = true };
            lblServiceInfo = new Label() { Text = "Услуга: - | Время: -", Font = new Font("Segoe UI", 9), ForeColor = Color.DimGray, Location = new Point(460, 70), AutoSize = true };

            this.Controls.Add(lblCurrentPatient);
            this.Controls.Add(lblServiceInfo);

            this.Controls.Add(new Label() { Text = "Жалобы, диагноз, анамнез и назначения:", Location = new Point(460, 105), AutoSize = true });

            txtClinicalData = new TextBox() { Location = new Point(460, 130), Size = new Size(450, 380), Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 10) };
            this.Controls.Add(txtClinicalData);

            // Кнопка сохранения развернута по ширине текстового блока, так как кнопка повторной записи была удалена
            btnCompleteAppointment = new Button() { Text = "Завершить прием и сохранить в мед.карту", Location = new Point(460, 530), Size = new Size(450, 50), BackColor = Color.LightGreen, Font = new Font("Segoe UI", 10, FontStyle.Bold), FlatStyle = FlatStyle.Flat };
            btnCompleteAppointment.Click += BtnCompleteAppointment_Click;

            this.Controls.Add(btnCompleteAppointment);
        }

        private void LoadAppointments(DateTime date)
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            a.Id, 
                            a.Status,
                            CONVERT(VARCHAR(5), a.StartTime, 108) + ' - ' + CONVERT(VARCHAR(5), a.EndTime, 108) AS 'Время',
                            p.FullName AS 'Пациент',
                            s.Name AS 'Услуга',
                            CASE WHEN a.Status = 0 THEN 'План' ELSE 'Завершен' END AS 'Статус'
                        FROM Appointments a
                        JOIN Patients p ON a.PatientId = p.Id
                        JOIN Services s ON a.ServiceId = s.Id
                        WHERE a.DoctorId = @docId 
                          AND CAST(a.StartTime AS DATE) = @date
                        ORDER BY a.StartTime";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@docId", UserSession.DoctorId.Value);
                        cmd.Parameters.AddWithValue("@date", date);

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            gridAppointments.DataSource = dt;

                            if (gridAppointments.Columns["Id"] != null) gridAppointments.Columns["Id"].Visible = false;
                            if (gridAppointments.Columns["Status"] != null) gridAppointments.Columns["Status"].Visible = false;
                        }
                    }
                    ClearClinicalDataForm();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
            }
        }

        private void GridAppointments_SelectionChanged(object sender, EventArgs e)
        {
            if (gridAppointments.SelectedRows.Count > 0)
            {
                DataGridViewRow row = gridAppointments.SelectedRows[0];
                selectedAppointmentId = (Guid)row.Cells["Id"].Value;
                currentStatus = Convert.ToInt32(row.Cells["Status"].Value);

                lblCurrentPatient.Text = $"Пациент: {row.Cells["Пациент"].Value}";
                lblCurrentPatient.ForeColor = Color.DarkGreen;
                lblServiceInfo.Text = $"Услуга: {row.Cells["Услуга"].Value} | Время: {row.Cells["Время"].Value}";

                if (currentStatus == 1)
                {
                    LoadClinicalData(selectedAppointmentId.Value);
                    txtClinicalData.ReadOnly = true;
                    btnCompleteAppointment.Enabled = false;
                    txtClinicalData.BackColor = Color.WhiteSmoke;
                }
                else
                {
                    txtClinicalData.Clear();
                    txtClinicalData.ReadOnly = false;
                    btnCompleteAppointment.Enabled = true;
                    txtClinicalData.BackColor = Color.White;
                }
            }
        }

        private void LoadClinicalData(Guid appId)
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT ClinicalDataText FROM ClinicalData WHERE AppointmentId = @appId";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@appId", appId);
                        object result = cmd.ExecuteScalar();
                        if (result != null)
                            txtClinicalData.Text = result.ToString();
                        else
                            txtClinicalData.Text = "Данные не найдены.";
                    }
                }
                catch (Exception ex) { MessageBox.Show("Ошибка загрузки карты: " + ex.Message); }
            }
        }

        private void ClearClinicalDataForm()
        {
            selectedAppointmentId = null;
            currentStatus = 0;
            lblCurrentPatient.Text = "Пациент не выбран";
            lblCurrentPatient.ForeColor = Color.DarkRed;
            lblServiceInfo.Text = "Услуга: - | Время: -";
            txtClinicalData.Clear();
            btnCompleteAppointment.Enabled = false;
        }

        private void BtnCompleteAppointment_Click(object sender, EventArgs e)
        {
            if (selectedAppointmentId == null) return;
            if (string.IsNullOrWhiteSpace(txtClinicalData.Text))
            {
                MessageBox.Show("Заполните клинические данные перед завершением приема.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();
                try
                {
                    string insertData = "INSERT INTO ClinicalData (AppointmentId, ClinicalDataText) VALUES (@appId, @text)";
                    using (SqlCommand cmdData = new SqlCommand(insertData, conn, transaction))
                    {
                        cmdData.Parameters.AddWithValue("@appId", selectedAppointmentId.Value);
                        cmdData.Parameters.AddWithValue("@text", txtClinicalData.Text.Trim());
                        cmdData.ExecuteNonQuery();
                    }

                    string updateApp = "UPDATE Appointments SET Status = 1 WHERE Id = @appId";
                    using (SqlCommand cmdApp = new SqlCommand(updateApp, conn, transaction))
                    {
                        cmdApp.Parameters.AddWithValue("@appId", selectedAppointmentId.Value);
                        cmdApp.ExecuteNonQuery();
                    }

                    transaction.Commit();
                    MessageBox.Show("Прием успешно завершен. Данные сохранены в карту пациента.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadAppointments(dtpFilterDate.Value.Date);
                }
                catch (SqlException sqlEx)
                {
                    transaction.Rollback();
                    if (sqlEx.Number == 2627)
                        MessageBox.Show("Клинические данные для этого приема уже были сохранены ранее.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    else
                        MessageBox.Show("Системная ошибка БД: " + sqlEx.Message, "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}