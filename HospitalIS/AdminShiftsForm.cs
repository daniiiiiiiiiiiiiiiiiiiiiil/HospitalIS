using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HospitalIS
{
    public partial class AdminShiftsForm : Form
    {
        private DataGridView gridShifts;
        private ComboBox cmbDoctor;
        private DateTimePicker dtpWorkDate;
        private DateTimePicker dtpStartTime;
        private DateTimePicker dtpEndTime;
        private TextBox txtCabinet;
        private Button btnAddShift;

        public AdminShiftsForm()
        {
            InitializeDynamicComponents();
            LoadDoctors();
            LoadShifts();
        }
        private void AdminShiftsForm_Load(object sender, EventArgs e)
        {
        }

        private void InitializeDynamicComponents()
        {
            this.Icon = new System.Drawing.Icon(@"C:\Users\Admin\source\repos\HospitalIS\HospitalIS\icon.ico");
            this.Text = "Формирование графика смен";
            this.Size = new Size(800, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.WhiteSmoke;

            // Таблица текущих смен
            gridShifts = new DataGridView();
            gridShifts.Location = new Point(20, 20);
            gridShifts.Size = new Size(740, 250);
            gridShifts.ReadOnly = true;
            gridShifts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridShifts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this.Controls.Add(gridShifts);

            // Блок ввода новой смены
            int yPos = 290;

            Label lblDoc = new Label() { Text = "Врач:", Location = new Point(20, yPos), AutoSize = true };
            cmbDoctor = new ComboBox() { Location = new Point(120, yPos - 3), Size = new Size(250, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            Label lblDate = new Label() { Text = "Дата смены:", Location = new Point(400, yPos), AutoSize = true };
            dtpWorkDate = new DateTimePicker() { Location = new Point(500, yPos - 3), Size = new Size(150, 25), Format = DateTimePickerFormat.Short };

            yPos += 40;

            Label lblStart = new Label() { Text = "Начало (чч:мм):", Location = new Point(20, yPos), AutoSize = true };
            dtpStartTime = new DateTimePicker() { Location = new Point(120, yPos - 3), Size = new Size(100, 25), Format = DateTimePickerFormat.Time, ShowUpDown = true };
            dtpStartTime.Value = DateTime.Today.AddHours(8); // По умолчанию 08:00

            Label lblEnd = new Label() { Text = "Конец (чч:мм):", Location = new Point(240, yPos), AutoSize = true };
            dtpEndTime = new DateTimePicker() { Location = new Point(340, yPos - 3), Size = new Size(100, 25), Format = DateTimePickerFormat.Time, ShowUpDown = true };
            dtpEndTime.Value = DateTime.Today.AddHours(14); // По умолчанию 14:00

            Label lblCab = new Label() { Text = "Кабинет:", Location = new Point(460, yPos), AutoSize = true };
            txtCabinet = new TextBox() { Location = new Point(520, yPos - 3), Size = new Size(130, 25) };

            yPos += 50;

            btnAddShift = new Button() { Text = "Добавить смену", Location = new Point(120, yPos), Size = new Size(530, 35), BackColor = Color.LightSteelBlue, FlatStyle = FlatStyle.Flat };
            btnAddShift.Click += BtnAddShift_Click;

            this.Controls.Add(lblDoc); this.Controls.Add(cmbDoctor);
            this.Controls.Add(lblDate); this.Controls.Add(dtpWorkDate);
            this.Controls.Add(lblStart); this.Controls.Add(dtpStartTime);
            this.Controls.Add(lblEnd); this.Controls.Add(dtpEndTime);
            this.Controls.Add(lblCab); this.Controls.Add(txtCabinet);
            this.Controls.Add(btnAddShift);
        }

        private void LoadDoctors()
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT Id, FullName FROM Doctors ORDER BY FullName";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        DataTable dt = new DataTable();
                        dt.Load(reader);
                        cmbDoctor.DataSource = dt;
                        cmbDoctor.DisplayMember = "FullName";
                        cmbDoctor.ValueMember = "Id";
                    }
                }
                catch (Exception ex) { MessageBox.Show("Ошибка загрузки врачей: " + ex.Message); }
            }
        }

        private void LoadShifts()
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            d.FullName AS 'Врач', 
                            sh.WorkDate AS 'Дата', 
                            sh.StartTime AS 'Начало', 
                            sh.EndTime AS 'Конец', 
                            sh.CabinetNumber AS 'Кабинет'
                        FROM Shifts sh
                        JOIN Doctors d ON sh.DoctorId = d.Id
                        ORDER BY sh.WorkDate DESC, sh.StartTime";

                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        gridShifts.DataSource = dt;
                    }
                }
                catch (Exception ex) { MessageBox.Show("Ошибка загрузки смен: " + ex.Message); }
            }
        }

        private void BtnAddShift_Click(object sender, EventArgs e)
        {
            if (cmbDoctor.SelectedValue == null) { MessageBox.Show("Выберите врача."); return; }
            if (string.IsNullOrEmpty(txtCabinet.Text.Trim())) { MessageBox.Show("Укажите номер кабинета."); return; }

            // Перепроверка логики: Конец смены должен быть позже начала
            TimeSpan start = dtpStartTime.Value.TimeOfDay;
            TimeSpan end = dtpEndTime.Value.TimeOfDay;

            if (start >= end)
            {
                MessageBox.Show("Время окончания смены должно быть больше времени начала.", "Логическая ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = "INSERT INTO Shifts (DoctorId, WorkDate, StartTime, EndTime, CabinetNumber) VALUES (@docId, @date, @start, @end, @cab)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@docId", (Guid)cmbDoctor.SelectedValue);
                        cmd.Parameters.AddWithValue("@date", dtpWorkDate.Value.Date);
                        cmd.Parameters.AddWithValue("@start", start);
                        cmd.Parameters.AddWithValue("@end", end);
                        cmd.Parameters.AddWithValue("@cab", txtCabinet.Text.Trim());
                        cmd.ExecuteNonQuery();
                    }
                    MessageBox.Show("Смена успешно добавлена!");
                    LoadShifts();
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("Ошибка БД. Проверьте правильность введенных данных. " + ex.Message);
                }
            }
        }
    }
}