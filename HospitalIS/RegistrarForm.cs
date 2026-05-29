using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HospitalIS
{
    public partial class RegistrarForm : Form
    {
        // --- Левая панель: Пациенты ---
        private TextBox txtSearchPatient;
        private Button btnSearchPatient;
        private DataGridView gridPatients;
        private TextBox txtPatFullName;
        private DateTimePicker dtpPatBirthDate;
        private TextBox txtPatPhone;
        private Button btnSavePatient;
        private Button btnClearPatient;

        private Guid? selectedPatientId = null;

        // --- Правая панель: Запись на прием ---
        private Label lblSelectedPatient;
        private ComboBox cmbSpecialty;
        private ComboBox cmbDoctor;
        private ComboBox cmbService;
        private DateTimePicker dtpAppDate;
        private DateTimePicker dtpAppTime;
        private Button btnBookAppointment;

        public RegistrarForm()
        {
            InitializeDynamicComponents();
            LoadPatients("");
            LoadSpecialties();
        }
        private void RegistrarForm_Load(object sender, EventArgs e)
        {
        }
        private void InitializeDynamicComponents()
        {
            this.Icon = new System.Drawing.Icon(@"C:\Users\Admin\source\repos\HospitalIS\HospitalIS\icon.ico");
            this.Text = "Рабочее место регистратора (Регистрация и запись)";
            this.Size = new Size(900, 650);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.WhiteSmoke;

            Label lblPatTitle = new Label() { Text = "База пациентов", Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(20, 10), AutoSize = true };
            this.Controls.Add(lblPatTitle);

            txtSearchPatient = new TextBox() { Location = new Point(20, 45), Size = new Size(220, 25) };
            btnSearchPatient = new Button() { Text = "Поиск (по ФИО)", Location = new Point(250, 43), Size = new Size(120, 27), BackColor = Color.LightGray, FlatStyle = FlatStyle.Flat };
            btnSearchPatient.Click += (s, e) => LoadPatients(txtSearchPatient.Text.Trim());
            this.Controls.Add(txtSearchPatient); this.Controls.Add(btnSearchPatient);

            gridPatients = new DataGridView() { Location = new Point(20, 80), Size = new Size(350, 250), ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, MultiSelect = false };
            gridPatients.SelectionChanged += GridPatients_SelectionChanged;
            this.Controls.Add(gridPatients);

            int yPat = 340;
            this.Controls.Add(new Label() { Text = "ФИО:", Location = new Point(20, yPat), AutoSize = true });
            txtPatFullName = new TextBox() { Location = new Point(120, yPat - 3), Size = new Size(250, 25) };

            this.Controls.Add(new Label() { Text = "Дата рожд.:", Location = new Point(20, yPat + 35), AutoSize = true });
            dtpPatBirthDate = new DateTimePicker() { Location = new Point(120, yPat + 32), Size = new Size(150, 25), Format = DateTimePickerFormat.Short };

            this.Controls.Add(new Label() { Text = "Телефон:", Location = new Point(20, yPat + 70), AutoSize = true });
            txtPatPhone = new TextBox() { Location = new Point(120, yPat + 67), Size = new Size(250, 25) };

            btnSavePatient = new Button() { Text = "Сохранить пациента", Location = new Point(20, yPat + 110), Size = new Size(170, 35), BackColor = Color.LightGreen, FlatStyle = FlatStyle.Flat };
            btnSavePatient.Click += BtnSavePatient_Click;

            btnClearPatient = new Button() { Text = "Новая анкета", Location = new Point(200, yPat + 110), Size = new Size(170, 35), BackColor = Color.LightYellow, FlatStyle = FlatStyle.Flat };
            btnClearPatient.Click += (s, e) => ClearPatientForm();

            this.Controls.Add(txtPatFullName); this.Controls.Add(dtpPatBirthDate); this.Controls.Add(txtPatPhone);
            this.Controls.Add(btnSavePatient); this.Controls.Add(btnClearPatient);

            // Разделитель
            this.Controls.Add(new Label() { BorderStyle = BorderStyle.Fixed3D, Location = new Point(390, 10), Size = new Size(2, 580) });

            // ================= ПРАВАЯ ЧАСТЬ (ЗАПИСЬ) =================
            Label lblAppTitle = new Label() { Text = "Оформление приема", Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(410, 10), AutoSize = true };
            this.Controls.Add(lblAppTitle);

            lblSelectedPatient = new Label() { Text = "Пациент не выбран", Font = new Font("Segoe UI", 10, FontStyle.Italic), ForeColor = Color.DarkRed, Location = new Point(410, 45), AutoSize = true };
            this.Controls.Add(lblSelectedPatient);

            int yApp = 90;
            this.Controls.Add(new Label() { Text = "Специальность:", Location = new Point(410, yApp), AutoSize = true });
            cmbSpecialty = new ComboBox() { Location = new Point(530, yApp - 3), Size = new Size(330, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSpecialty.SelectedIndexChanged += CmbSpecialty_SelectedIndexChanged;

            this.Controls.Add(new Label() { Text = "Врач:", Location = new Point(410, yApp + 40), AutoSize = true });
            cmbDoctor = new ComboBox() { Location = new Point(530, yApp + 37), Size = new Size(330, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            this.Controls.Add(new Label() { Text = "Услуга:", Location = new Point(410, yApp + 80), AutoSize = true });
            cmbService = new ComboBox() { Location = new Point(530, yApp + 77), Size = new Size(330, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            this.Controls.Add(new Label() { Text = "Дата приема:", Location = new Point(410, yApp + 130), AutoSize = true });
            dtpAppDate = new DateTimePicker() { Location = new Point(530, yApp + 127), Size = new Size(150, 25), Format = DateTimePickerFormat.Short };

            this.Controls.Add(new Label() { Text = "Время:", Location = new Point(700, yApp + 130), AutoSize = true });
            dtpAppTime = new DateTimePicker() { Location = new Point(760, yApp + 127), Size = new Size(100, 25), Format = DateTimePickerFormat.Time, ShowUpDown = true };
            dtpAppTime.Value = DateTime.Today.AddHours(9);

            btnBookAppointment = new Button() { Text = "Забронировать время", Location = new Point(410, yApp + 190), Size = new Size(450, 45), Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = Color.LightSteelBlue, FlatStyle = FlatStyle.Flat };
            btnBookAppointment.Click += BtnBookAppointment_Click;

            this.Controls.Add(cmbSpecialty); this.Controls.Add(cmbDoctor); this.Controls.Add(cmbService);
            this.Controls.Add(dtpAppDate); this.Controls.Add(dtpAppTime); this.Controls.Add(btnBookAppointment);
        }

        // --- ЛОГИКА ПАЦИЕНТОВ ---
        private void LoadPatients(string searchQuery)
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT Id, FullName AS 'ФИО', BirthDate AS 'Дата рожд.', Phone AS 'Телефон' FROM Patients WHERE FullName LIKE @search ORDER BY FullName";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@search", $"%{searchQuery}%");
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            gridPatients.DataSource = dt;
                            if (gridPatients.Columns["Id"] != null) gridPatients.Columns["Id"].Visible = false;
                        }
                    }
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }

        private void GridPatients_SelectionChanged(object sender, EventArgs e)
        {
            if (gridPatients.SelectedRows.Count > 0)
            {
                DataGridViewRow row = gridPatients.SelectedRows[0];
                selectedPatientId = (Guid)row.Cells["Id"].Value;
                txtPatFullName.Text = row.Cells["ФИО"].Value.ToString();
                dtpPatBirthDate.Value = Convert.ToDateTime(row.Cells["Дата рожд."].Value);
                txtPatPhone.Text = row.Cells["Телефон"].Value.ToString();

                lblSelectedPatient.Text = $"Выбран: {txtPatFullName.Text}";
                lblSelectedPatient.ForeColor = Color.DarkGreen;
            }
        }

        private void ClearPatientForm()
        {
            selectedPatientId = null;
            txtPatFullName.Clear();
            dtpPatBirthDate.Value = DateTime.Today;
            txtPatPhone.Clear();
            gridPatients.ClearSelection();
            lblSelectedPatient.Text = "Пациент не выбран";
            lblSelectedPatient.ForeColor = Color.DarkRed;
        }

        private void BtnSavePatient_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtPatFullName.Text)) { MessageBox.Show("Введите ФИО пациента."); return; }

            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    if (selectedPatientId == null) // Добавление нового (INSERT)
                    {
                        string query = "INSERT INTO Patients (FullName, BirthDate, Phone) VALUES (@name, @dob, @phone)";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@name", txtPatFullName.Text.Trim());
                            cmd.Parameters.AddWithValue("@dob", dtpPatBirthDate.Value.Date);
                            cmd.Parameters.AddWithValue("@phone", txtPatPhone.Text.Trim());
                            cmd.ExecuteNonQuery();
                        }
                        MessageBox.Show("Новый пациент зарегистрирован.");
                    }
                    else // Обновление существующего (UPDATE)
                    {
                        string query = "UPDATE Patients SET FullName = @name, BirthDate = @dob, Phone = @phone WHERE Id = @id";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@name", txtPatFullName.Text.Trim());
                            cmd.Parameters.AddWithValue("@dob", dtpPatBirthDate.Value.Date);
                            cmd.Parameters.AddWithValue("@phone", txtPatPhone.Text.Trim());
                            cmd.Parameters.AddWithValue("@id", selectedPatientId.Value);
                            cmd.ExecuteNonQuery();
                        }
                        MessageBox.Show("Данные пациента обновлены.");
                    }
                    LoadPatients("");
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }

        // --- ЛОГИКА ЗАПИСИ НА ПРИЕМ ---
        private void LoadSpecialties()
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT Id, Name FROM Specialties ORDER BY Name";
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        cmbSpecialty.DataSource = dt;
                        cmbSpecialty.DisplayMember = "Name";
                        cmbSpecialty.ValueMember = "Id";
                    }
                }
                catch (Exception ex) { MessageBox.Show("Ошибка загрузки специальностей: " + ex.Message); }
            }
        }

        // Каскадное обновление: при выборе специальности загружаем ее врачей и услуги
        private void CmbSpecialty_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbSpecialty.SelectedValue == null || !(cmbSpecialty.SelectedValue is Guid)) return;
            Guid specId = (Guid)cmbSpecialty.SelectedValue;

            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    // Загрузка врачей
                    using (SqlDataAdapter adapterDoc = new SqlDataAdapter("SELECT Id, FullName FROM Doctors WHERE SpecialtyId = @specId", conn))
                    {
                        adapterDoc.SelectCommand.Parameters.AddWithValue("@specId", specId);
                        DataTable dtDocs = new DataTable();
                        adapterDoc.Fill(dtDocs);
                        cmbDoctor.DataSource = dtDocs;
                        cmbDoctor.DisplayMember = "FullName";
                        cmbDoctor.ValueMember = "Id";
                    }

                    // Загрузка услуг (добавляем длительность в название для информативности)
                    using (SqlDataAdapter adapterServ = new SqlDataAdapter("SELECT Id, Name + ' (' + CAST(DurationMinutes AS NVARCHAR) + ' мин)' AS DisplayName, DurationMinutes FROM Services WHERE SpecialtyId = @specId", conn))
                    {
                        adapterServ.SelectCommand.Parameters.AddWithValue("@specId", specId);
                        DataTable dtServ = new DataTable();
                        adapterServ.Fill(dtServ);
                        cmbService.DataSource = dtServ;
                        cmbService.DisplayMember = "DisplayName";
                        cmbService.ValueMember = "Id";
                    }
                }
                catch (Exception ex) { MessageBox.Show("Ошибка загрузки данных: " + ex.Message); }
            }
        }

        private void BtnBookAppointment_Click(object sender, EventArgs e)
        {
            if (selectedPatientId == null) { MessageBox.Show("Выберите пациента из списка слева."); return; }
            if (cmbDoctor.SelectedValue == null || cmbService.SelectedValue == null) { MessageBox.Show("Выберите врача и услугу."); return; }

            Guid docId = (Guid)cmbDoctor.SelectedValue;
            Guid servId = (Guid)cmbService.SelectedValue;
            DateTime appDate = dtpAppDate.Value.Date;
            TimeSpan appTime = dtpAppTime.Value.TimeOfDay;

            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();

                    // 1. Получаем длительность услуги
                    int durationMins = 0;
                    using (SqlCommand cmd = new SqlCommand("SELECT DurationMinutes FROM Services WHERE Id = @servId", conn))
                    {
                        cmd.Parameters.AddWithValue("@servId", servId);
                        object res = cmd.ExecuteScalar();
                        if (res != null) durationMins = (int)res;
                    }

                    // Высчитываем точное время начала и прогнозного конца (StartA и EndA)
                    DateTime startDateTime = appDate.Add(appTime);
                    DateTime endDateTime = startDateTime.AddMinutes(durationMins);

                    // 2. ГЛУБОКАЯ ПРОВЕРКА 1: Работает ли врач в эту смену, и помещается ли прием в график?
                    string checkShiftQuery = "SELECT COUNT(*) FROM Shifts WHERE DoctorId = @docId AND WorkDate = @date AND StartTime <= @timeStart AND EndTime >= @timeEnd";
                    using (SqlCommand cmd = new SqlCommand(checkShiftQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@docId", docId);
                        cmd.Parameters.AddWithValue("@date", appDate);
                        cmd.Parameters.AddWithValue("@timeStart", appTime);
                        cmd.Parameters.AddWithValue("@timeEnd", endDateTime.TimeOfDay);

                        int shiftsCount = (int)cmd.ExecuteScalar();
                        if (shiftsCount == 0)
                        {
                            MessageBox.Show($"Врач не работает в это время, либо длительность услуги ({durationMins} мин) выходит за рамки конца его смены.", "Ошибка расписания", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    // 3. ГЛУБОКАЯ ПРОВЕРКА 2: Математическая проверка коллизий (наложения приемов)
                    // Формула пересечения: StartA < EndB AND EndA > StartB
                    string checkOverlapQuery = @"
                        SELECT COUNT(*) FROM Appointments 
                        WHERE DoctorId = @docId 
                          AND Status = 0 
                          AND (@start < EndTime AND @end > StartTime)";

                    using (SqlCommand cmd = new SqlCommand(checkOverlapQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@docId", docId);
                        cmd.Parameters.AddWithValue("@start", startDateTime);
                        cmd.Parameters.AddWithValue("@end", endDateTime);

                        int overlaps = (int)cmd.ExecuteScalar();
                        if (overlaps > 0)
                        {
                            MessageBox.Show("Выбранное время пересекается с уже существующей записью другого пациента. Выберите другое время.", "Время занято", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    // 4. Оформление записи (INSERT) [cite: 148]
                    string insertAppQuery = "INSERT INTO Appointments (PatientId, DoctorId, ServiceId, StartTime, EndTime, Status) VALUES (@patId, @docId, @servId, @start, @end, 0)";
                    using (SqlCommand cmd = new SqlCommand(insertAppQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@patId", selectedPatientId.Value);
                        cmd.Parameters.AddWithValue("@docId", docId);
                        cmd.Parameters.AddWithValue("@servId", servId);
                        cmd.Parameters.AddWithValue("@start", startDateTime);
                        cmd.Parameters.AddWithValue("@end", endDateTime);
                        cmd.ExecuteNonQuery();
                    }

                    MessageBox.Show($"Талон успешно оформлен!\nПациент: {txtPatFullName.Text}\nВремя: {startDateTime:dd.MM.yyyy HH:mm} - {endDateTime:HH:mm}", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show("Системная ошибка БД: " + ex.Message); }
            }
        }
    }
}