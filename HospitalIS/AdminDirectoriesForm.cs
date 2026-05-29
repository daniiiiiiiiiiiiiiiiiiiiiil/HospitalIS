using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HospitalIS
{
    public partial class AdminDirectoriesForm : Form
    {
        // Элементы для Специальностей
        private DataGridView gridSpecialties;
        private TextBox txtSpecialtyName;
        private Button btnAddSpecialty;

        // Элементы для Услуг
        private DataGridView gridServices;
        private TextBox txtServiceName;
        private NumericUpDown numDuration;
        private ComboBox cmbSpecialtyForService;
        private Button btnAddService;

        public AdminDirectoriesForm()
        {
            InitializeDynamicComponents();
            LoadSpecialties();
            LoadServices();
        }
        private void AdminDirectoriesForm_Load(object sender, EventArgs e)
        {
        }

        private void InitializeDynamicComponents()
        {
            this.Icon = new System.Drawing.Icon(@"C:\Users\Admin\source\repos\HospitalIS\HospitalIS\icon.ico");
            this.Text = "Ведение справочников: Специальности и Услуги";
            this.Size = new Size(850, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.WhiteSmoke;

            // --- БЛОК СПЕЦИАЛЬНОСТЕЙ (Слева) ---
            Label lblSpecTitle = new Label() { Text = "Специальности", Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(20, 10), AutoSize = true };
            this.Controls.Add(lblSpecTitle);

            gridSpecialties = new DataGridView() { Location = new Point(20, 40), Size = new Size(300, 300), ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            this.Controls.Add(gridSpecialties);

            Label lblSpecName = new Label() { Text = "Название:", Location = new Point(20, 350), AutoSize = true };
            txtSpecialtyName = new TextBox() { Location = new Point(90, 347), Size = new Size(230, 25) };
            btnAddSpecialty = new Button() { Text = "Добавить специальность", Location = new Point(20, 380), Size = new Size(300, 30), BackColor = Color.LightGreen, FlatStyle = FlatStyle.Flat };
            btnAddSpecialty.Click += BtnAddSpecialty_Click;

            this.Controls.Add(lblSpecName); this.Controls.Add(txtSpecialtyName); this.Controls.Add(btnAddSpecialty);

            // Разделитель
            Label separator = new Label() { BorderStyle = BorderStyle.Fixed3D, Location = new Point(340, 10), Size = new Size(2, 430) };
            this.Controls.Add(separator);

            // --- БЛОК УСЛУГ (Справа) ---
            Label lblServTitle = new Label() { Text = "Каталог услуг", Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(360, 10), AutoSize = true };
            this.Controls.Add(lblServTitle);

            gridServices = new DataGridView() { Location = new Point(360, 40), Size = new Size(450, 220), ReadOnly = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            this.Controls.Add(gridServices);

            Label lblServName = new Label() { Text = "Название услуги:", Location = new Point(360, 280), AutoSize = true };
            txtServiceName = new TextBox() { Location = new Point(480, 277), Size = new Size(330, 25) };

            Label lblDuration = new Label() { Text = "Длительность (мин):", Location = new Point(360, 315), AutoSize = true };
            numDuration = new NumericUpDown() { Location = new Point(480, 312), Size = new Size(100, 25), Minimum = 1, Maximum = 300, Value = 15 };

            Label lblServSpec = new Label() { Text = "Специальность:", Location = new Point(360, 350), AutoSize = true };
            cmbSpecialtyForService = new ComboBox() { Location = new Point(480, 347), Size = new Size(330, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            btnAddService = new Button() { Text = "Добавить услугу", Location = new Point(360, 380), Size = new Size(450, 30), BackColor = Color.LightGreen, FlatStyle = FlatStyle.Flat };
            btnAddService.Click += BtnAddService_Click;

            this.Controls.Add(lblServName); this.Controls.Add(txtServiceName);
            this.Controls.Add(lblDuration); this.Controls.Add(numDuration);
            this.Controls.Add(lblServSpec); this.Controls.Add(cmbSpecialtyForService);
            this.Controls.Add(btnAddService);
        }

        private void LoadSpecialties()
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT Id, Name AS 'Название специальности' FROM Specialties ORDER BY Name";
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);

                        // Загружаем в таблицу слева
                        gridSpecialties.DataSource = dt;
                        if (gridSpecialties.Columns["Id"] != null) gridSpecialties.Columns["Id"].Visible = false;

                        // Загружаем в выпадающий список справа (для привязки услуг)
                        cmbSpecialtyForService.DataSource = dt.Copy();
                        cmbSpecialtyForService.DisplayMember = "Название специальности";
                        cmbSpecialtyForService.ValueMember = "Id";
                    }
                }
                catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
            }
        }

        private void LoadServices()
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    // Используем JOIN для вывода имени специальности вместо GUID
                    string query = @"
                        SELECT s.Name AS 'Услуга', s.DurationMinutes AS 'Длит. (мин)', sp.Name AS 'Специальность' 
                        FROM Services s
                        JOIN Specialties sp ON s.SpecialtyId = sp.Id
                        ORDER BY sp.Name, s.Name";
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        gridServices.DataSource = dt;
                    }
                }
                catch (Exception ex) { MessageBox.Show("Ошибка БД: " + ex.Message); }
            }
        }

        private void BtnAddSpecialty_Click(object sender, EventArgs e)
        {
            string specName = txtSpecialtyName.Text.Trim();
            if (string.IsNullOrEmpty(specName)) { MessageBox.Show("Введите название специальности."); return; }

            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = "INSERT INTO Specialties (Name) VALUES (@name)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", specName);
                        cmd.ExecuteNonQuery();
                    }
                    txtSpecialtyName.Clear();
                    LoadSpecialties(); // Обновляем оба списка
                    LoadServices();
                }
                catch (SqlException ex) when (ex.Number == 2627) { MessageBox.Show("Специальность с таким названием уже существует!"); }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }

        private void BtnAddService_Click(object sender, EventArgs e)
        {
            string servName = txtServiceName.Text.Trim();
            int duration = (int)numDuration.Value;

            if (string.IsNullOrEmpty(servName) || cmbSpecialtyForService.SelectedValue == null)
            {
                MessageBox.Show("Заполните название и выберите специальность.");
                return;
            }

            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    // Проверка ограничения DurationMinutes > 0 обрабатывается SQL Server (CHECK), 
                    // но NumericUpDown и так не даст ввести меньше 1.
                    string query = "INSERT INTO Services (Name, DurationMinutes, SpecialtyId) VALUES (@name, @dur, @specId)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", servName);
                        cmd.Parameters.AddWithValue("@dur", duration);
                        cmd.Parameters.AddWithValue("@specId", (Guid)cmbSpecialtyForService.SelectedValue);
                        cmd.ExecuteNonQuery();
                    }
                    txtServiceName.Clear();
                    numDuration.Value = 15;
                    LoadServices(); // Обновляем список услуг
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }
    }
}