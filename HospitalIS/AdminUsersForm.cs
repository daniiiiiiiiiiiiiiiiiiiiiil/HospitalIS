using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace HospitalIS
{
    public partial class AdminUsersForm : Form
    {
        private DataGridView gridUsers;
        private TextBox txtLogin;
        private TextBox txtPassword;
        private ComboBox cmbRole;

        // Поля, специфичные для врача
        private TextBox txtDoctorFullName;
        private ComboBox cmbSpecialty;
        private Label lblDoctorFullName;
        private Label lblSpecialty;

        private Button btnAddUser;
        private Button btnRefresh;

        public AdminUsersForm()
        {
            InitializeDynamicComponents();
            LoadSpecialties(); // Загружаем специальности для врачей
            LoadUsersData();   // Загружаем список пользователей
        }
        private void AdminUsersForm_Load(object sender, EventArgs e)
        {
        }

        private void InitializeDynamicComponents()
        {
            this.Icon = new System.Drawing.Icon(@"C:\Users\Admin\source\repos\HospitalIS\HospitalIS\icon.ico");
            this.Text = "Управление учетными записями и врачами";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.WhiteSmoke;

            // Таблица (DataGridView) для отображения пользователей
            gridUsers = new DataGridView();
            gridUsers.Location = new Point(20, 20);
            gridUsers.Size = new Size(740, 300);
            gridUsers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridUsers.AllowUserToAddRows = false;
            gridUsers.AllowUserToDeleteRows = false;
            gridUsers.ReadOnly = true;
            gridUsers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            this.Controls.Add(gridUsers);

            // Блок ввода данных (Левая колонка)
            int startY = 340;

            Label lblLogin = new Label() { Text = "Логин:", Location = new Point(20, startY), AutoSize = true };
            txtLogin = new TextBox() { Location = new Point(120, startY), Size = new Size(150, 25) };

            Label lblPassword = new Label() { Text = "Пароль:", Location = new Point(20, startY + 35), AutoSize = true };
            txtPassword = new TextBox() { Location = new Point(120, startY + 35), Size = new Size(150, 25) };

            Label lblRole = new Label() { Text = "Роль:", Location = new Point(20, startY + 70), AutoSize = true };
            cmbRole = new ComboBox() { Location = new Point(120, startY + 70), Size = new Size(150, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            cmbRole.Items.AddRange(new string[] { "Admin", "Registrar", "Doctor" });
            cmbRole.SelectedIndexChanged += CmbRole_SelectedIndexChanged;

            this.Controls.Add(lblLogin); this.Controls.Add(txtLogin);
            this.Controls.Add(lblPassword); this.Controls.Add(txtPassword);
            this.Controls.Add(lblRole); this.Controls.Add(cmbRole);

            // Блок ввода данных (Правая колонка - отображается только для врача)
            lblDoctorFullName = new Label() { Text = "ФИО Врача:", Location = new Point(320, startY), AutoSize = true, Visible = false };
            txtDoctorFullName = new TextBox() { Location = new Point(420, startY), Size = new Size(250, 25), Visible = false };

            lblSpecialty = new Label() { Text = "Специальность:", Location = new Point(320, startY + 35), AutoSize = true, Visible = false };
            cmbSpecialty = new ComboBox() { Location = new Point(420, startY + 35), Size = new Size(250, 25), DropDownStyle = ComboBoxStyle.DropDownList, Visible = false };

            this.Controls.Add(lblDoctorFullName); this.Controls.Add(txtDoctorFullName);
            this.Controls.Add(lblSpecialty); this.Controls.Add(cmbSpecialty);

            // Кнопки
            btnAddUser = new Button() { Text = "Добавить пользователя", Location = new Point(120, startY + 120), Size = new Size(200, 35), BackColor = Color.LightGreen, FlatStyle = FlatStyle.Flat };
            btnAddUser.Click += BtnAddUser_Click;

            btnRefresh = new Button() { Text = "Обновить таблицу", Location = new Point(340, startY + 120), Size = new Size(150, 35), BackColor = Color.LightGray, FlatStyle = FlatStyle.Flat };
            btnRefresh.Click += (s, e) => LoadUsersData();

            this.Controls.Add(btnAddUser);
            this.Controls.Add(btnRefresh);
        }

        // Событие: скрыть/показать поля врача в зависимости от выбранной роли
        private void CmbRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool isDoctor = cmbRole.SelectedItem.ToString() == "Doctor";
            lblDoctorFullName.Visible = isDoctor;
            txtDoctorFullName.Visible = isDoctor;
            lblSpecialty.Visible = isDoctor;
            cmbSpecialty.Visible = isDoctor;
        }

        // Загрузка справочника специальностей в ComboBox из БД (ADO.NET)
        private void LoadSpecialties()
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT Id, Name FROM Specialties ORDER BY Name";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        DataTable dt = new DataTable();
                        dt.Load(reader);
                        cmbSpecialty.DataSource = dt;
                        cmbSpecialty.DisplayMember = "Name";
                        cmbSpecialty.ValueMember = "Id";
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка загрузки специальностей: " + ex.Message);
                }
            }
        }

        // Загрузка пользователей в DataGridView (ADO.NET)
        private void LoadUsersData()
        {
            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    // Используем JOIN, чтобы если это врач, подтянуть его ФИО
                    string query = @"
                        SELECT 
                            u.Login AS 'Логин', 
                            u.Role AS 'Роль', 
                            d.FullName AS 'ФИО Врача',
                            s.Name AS 'Специальность'
                        FROM Users u
                        LEFT JOIN Doctors d ON u.DoctorId = d.Id
                        LEFT JOIN Specialties s ON d.SpecialtyId = s.Id
                        ORDER BY u.Role, u.Login";

                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        gridUsers.DataSource = dt;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка загрузки пользователей: " + ex.Message);
                }
            }
        }

        private void BtnAddUser_Click(object sender, EventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string pass = txtPassword.Text.Trim();
            string role = cmbRole.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(pass) || string.IsNullOrEmpty(role))
            {
                MessageBox.Show("Заполните логин, пароль и выберите роль.");
                return;
            }

            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                conn.Open();
                // Начинаем транзакцию, так как нам возможно придется делать два INSERT
                SqlTransaction transaction = conn.BeginTransaction();

                try
                {
                    Guid? doctorId = null;

                    // Если создаем врача
                    if (role == "Doctor")
                    {
                        string fullName = txtDoctorFullName.Text.Trim();
                        if (string.IsNullOrEmpty(fullName) || cmbSpecialty.SelectedValue == null)
                        {
                            MessageBox.Show("Для врача необходимо указать ФИО и выбрать специальность.");
                            return;
                        }

                        // 1. Создаем запись в таблице Doctors
                        doctorId = Guid.NewGuid();
                        string insertDoctorQuery = "INSERT INTO Doctors (Id, FullName, SpecialtyId) VALUES (@id, @name, @specId)";
                        using (SqlCommand cmdDoc = new SqlCommand(insertDoctorQuery, conn, transaction))
                        {
                            cmdDoc.Parameters.AddWithValue("@id", doctorId.Value);
                            cmdDoc.Parameters.AddWithValue("@name", fullName);
                            cmdDoc.Parameters.AddWithValue("@specId", (Guid)cmbSpecialty.SelectedValue);
                            cmdDoc.ExecuteNonQuery();
                        }
                    }

                    // 2. Создаем учетную запись в таблице Users
                    string hash = DatabaseManager.HashPassword(pass);
                    string insertUserQuery = "INSERT INTO Users (Login, PasswordHash, Role, DoctorId) VALUES (@log, @hash, @role, @docId)";
                    using (SqlCommand cmdUser = new SqlCommand(insertUserQuery, conn, transaction))
                    {
                        cmdUser.Parameters.AddWithValue("@log", login);
                        cmdUser.Parameters.AddWithValue("@hash", hash);
                        cmdUser.Parameters.AddWithValue("@role", role);

                        if (doctorId.HasValue)
                            cmdUser.Parameters.AddWithValue("@docId", doctorId.Value);
                        else
                            cmdUser.Parameters.AddWithValue("@docId", DBNull.Value);

                        cmdUser.ExecuteNonQuery();
                    }

                    // Подтверждаем транзакцию (сохраняем всё в БД)
                    transaction.Commit();

                    MessageBox.Show("Пользователь успешно добавлен!");

                    // Очистка полей
                    txtLogin.Clear();
                    txtPassword.Clear();
                    txtDoctorFullName.Clear();
                    LoadUsersData(); // Обновляем таблицу
                }
                catch (SqlException sqlEx)
                {
                    transaction.Rollback(); // Откат изменений в случае ошибки
                    // Проверка на уникальность логина (Ошибка 2627 - Primary Key/Unique violation)
                    if (sqlEx.Number == 2627)
                        MessageBox.Show("Пользователь с таким логином уже существует.");
                    else
                        MessageBox.Show("Ошибка БД: " + sqlEx.Message);
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show("Системная ошибка: " + ex.Message);
                }
            }
        }
    }
}