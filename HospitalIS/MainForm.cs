using System;
using System.Drawing;
using System.Windows.Forms;

namespace HospitalIS
{
    public partial class MainForm : Form
    {
        private Label lblWelcome;
        private FlowLayoutPanel menuPanel;
        private Button btnLogout;

        public MainForm()
        {
            InitializeDynamicComponents();
            BuildMenuBasedOnRole();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
        }

        private void InitializeDynamicComponents()
        {
            this.Icon = new System.Drawing.Icon(@"C:\Users\Admin\source\repos\HospitalIS\HospitalIS\icon.ico");
            this.Text = "ИС больницы - Главное меню";
            this.Size = new Size(600, 400);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.WhiteSmoke;

            lblWelcome = new Label();
            lblWelcome.Text = $"Пользователь: {UserSession.Login} | Роль: {UserSession.Role}";
            lblWelcome.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblWelcome.AutoSize = true;
            lblWelcome.Location = new Point(20, 20);
            this.Controls.Add(lblWelcome);

            btnLogout = new Button();
            btnLogout.Text = "Выход";
            btnLogout.Size = new Size(100, 30);
            btnLogout.Location = new Point(460, 20);
            btnLogout.BackColor = Color.IndianRed;
            btnLogout.ForeColor = Color.White;
            btnLogout.FlatStyle = FlatStyle.Flat;
            btnLogout.Click += BtnLogout_Click;
            this.Controls.Add(btnLogout);

            menuPanel = new FlowLayoutPanel();
            menuPanel.Location = new Point(20, 70);
            menuPanel.Size = new Size(540, 270);
            menuPanel.FlowDirection = FlowDirection.LeftToRight;
            menuPanel.WrapContents = true;
            this.Controls.Add(menuPanel);
        }

        private void BuildMenuBasedOnRole()
        {
            menuPanel.Controls.Clear();

            switch (UserSession.Role)
            {
                case "Admin":
                    menuPanel.Controls.Add(CreateMenuButton("Управление пользователями и врачами", OpenAdminUsersForm));
                    menuPanel.Controls.Add(CreateMenuButton("Справочники", (s, e) => { new AdminDirectoriesForm().ShowDialog(); }));
                    menuPanel.Controls.Add(CreateMenuButton("Формирование графика смен", (s, e) => { new AdminShiftsForm().ShowDialog(); }));
                    break;

                case "Registrar":
                    // Доступ к ведению базы пациентов и обычным записям
                    menuPanel.Controls.Add(CreateMenuButton("Регистрация и Запись на прием", (s, e) => { new RegistrarForm().ShowDialog(); }));
                    // НОВЫЙ МОДУЛЬ: Обработка входящих электронных заявок от врачей
                    menuPanel.Controls.Add(CreateMenuButton("Просмотр и назначение электронных заявок", (s, e) => { new RegistrarRequestsForm().ShowDialog(); }));
                    break;

                case "Doctor":
                    // Просмотр расписания приемов на сегодня и ведение электронной карты
                    menuPanel.Controls.Add(CreateMenuButton("Мои приемы и электронные карты", (s, e) => { new DoctorForm().ShowDialog(); }));
                    // НОВЫЙ МОДУЛЬ: Формирование исходящей заявки на повторный прием
                    menuPanel.Controls.Add(CreateMenuButton("Назначение повторных записей", (s, e) => {
                        if (UserSession.DoctorId.HasValue)
                        {
                            new DoctorRequestsForm(UserSession.DoctorId.Value).ShowDialog();
                        }
                        else
                        {
                            MessageBox.Show("Ваш аккаунт не сопоставлен со штатной единицей врача в справочнике.", "Ошибка доступа", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }));
                    break;
            }
        }

        private Button CreateMenuButton(string text, EventHandler onClickAction)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Size = new Size(250, 60);
            btn.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btn.BackColor = Color.LightSteelBlue;
            btn.FlatStyle = FlatStyle.Flat;
            btn.Margin = new Padding(10);

            if (onClickAction != null)
            {
                btn.Click += onClickAction;
            }
            else
            {
                btn.Click += (s, e) => MessageBox.Show("Модуль находится на стадии наполнения.", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            return btn;
        }

        private void OpenAdminUsersForm(object sender, EventArgs e)
        {
            AdminUsersForm usersForm = new AdminUsersForm();
            usersForm.ShowDialog();
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            UserSession.Clear();
            this.Hide();
            AuthForm authForm = new AuthForm();
            authForm.FormClosed += (s, args) => this.Close();
            authForm.Show();
        }
    }
}