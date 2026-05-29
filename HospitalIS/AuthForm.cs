using System;
using System.Drawing;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace HospitalIS
{
    public partial class AuthForm : Form
    {
        private TextBox txtLogin;
        private TextBox txtPassword;
        private Button btnLogin;
        private Label lblTitle;
        private Label lblLogin;
        private Label lblPassword;

        public AuthForm()
        {
            InitializeDynamicComponents();
        }
        private void AuthForm_Load(object sender, EventArgs e)
        {
        }
        private void InitializeDynamicComponents()
        {
            this.Icon = new System.Drawing.Icon(@"C:\Users\Admin\source\repos\HospitalIS\HospitalIS\icon.ico");
            this.Text = "ИС больницы - Авторизация";
            this.Size = new Size(350, 300);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.WhiteSmoke;

            lblTitle = new Label();
            lblTitle.Text = "Вход в систему";
            lblTitle.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(90, 20);
            this.Controls.Add(lblTitle);

            lblLogin = new Label();
            lblLogin.Text = "Логин:";
            lblLogin.Font = new Font("Segoe UI", 10);
            lblLogin.Location = new Point(40, 70);
            lblLogin.AutoSize = true;
            this.Controls.Add(lblLogin);

            txtLogin = new TextBox();
            txtLogin.Location = new Point(40, 95);
            txtLogin.Size = new Size(250, 25);
            txtLogin.Font = new Font("Segoe UI", 10);
            this.Controls.Add(txtLogin);

            lblPassword = new Label();
            lblPassword.Text = "Пароль:";
            lblPassword.Font = new Font("Segoe UI", 10);
            lblPassword.Location = new Point(40, 130);
            lblPassword.AutoSize = true;
            this.Controls.Add(lblPassword);

            txtPassword = new TextBox();
            txtPassword.Location = new Point(40, 155);
            txtPassword.Size = new Size(250, 25);
            txtPassword.Font = new Font("Segoe UI", 10);
            txtPassword.PasswordChar = '*';
            this.Controls.Add(txtPassword);

            btnLogin = new Button();
            btnLogin.Text = "Войти";
            btnLogin.Location = new Point(115, 200);
            btnLogin.Size = new Size(100, 35);
            btnLogin.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnLogin.BackColor = Color.LightSteelBlue;
            btnLogin.FlatStyle = FlatStyle.Flat;
            btnLogin.Click += BtnLogin_Click;
            this.Controls.Add(btnLogin);

            this.AcceptButton = btnLogin;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string pass = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Введите логин и пароль.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string hash = DatabaseManager.HashPassword(pass);

            using (SqlConnection conn = new SqlConnection(DatabaseManager.DbConnectionString))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT Id, Role, DoctorId FROM Users WHERE Login = @login AND PasswordHash = @hash";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@login", login);
                        cmd.Parameters.AddWithValue("@hash", hash);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                UserSession.UserId = reader.GetGuid(0);
                                UserSession.Role = reader.GetString(1);
                                UserSession.Login = login;

                                if (!reader.IsDBNull(2))
                                {
                                    UserSession.DoctorId = reader.GetGuid(2);
                                }

                                MessageBox.Show($"Добро пожаловать, {UserSession.Role}!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);

                                this.Hide();
                                MainForm mainForm = new MainForm();
                                mainForm.FormClosed += (s, args) => this.Close(); 
                                mainForm.Show();
                            }
                            else
                            {
                                MessageBox.Show("Неверный логин или пароль.", "Ошибка авторизации", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка подключения к базе данных: " + ex.Message, "Системная ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}