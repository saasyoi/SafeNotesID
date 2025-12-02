using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.Windows.Forms;

namespace SafeNotesID
{
	public class LoginForm : Form
	{
		private TextBox txtUser, txtPass;
		private Button btnLogin, btnRegister;
		private Label lblTitle, lblToggle;
		private bool isRegisterMode = false;

		public static int LoggedInUserId = 0;

		public LoginForm()
		{
			SetupUI();
		}

		private void SetupUI()
		{
			this.Text = "SafeNotes ID - Auth";
			this.Size = new Size(400, 500);
			this.StartPosition = FormStartPosition.CenterScreen;
			this.FormBorderStyle = FormBorderStyle.FixedSingle;
			this.MaximizeBox = false;
			this.BackColor = Color.WhiteSmoke;

			lblTitle = new Label { Text = "LOGIN", Font = new Font("Segoe UI", 20, FontStyle.Bold), AutoSize = true, Location = new Point(150, 40) };

			Label l1 = new Label { Text = "Username", Location = new Point(50, 100), AutoSize = true };
			txtUser = new TextBox { Location = new Point(50, 125), Width = 280, Font = new Font("Segoe UI", 10) };

			Label l2 = new Label { Text = "Password", Location = new Point(50, 160), AutoSize = true };
			txtPass = new TextBox { Location = new Point(50, 185), Width = 280, PasswordChar = '•', Font = new Font("Segoe UI", 10) };

			btnLogin = new Button { Text = "Masuk", Location = new Point(50, 240), Width = 280, Height = 40, BackColor = Color.DodgerBlue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
			btnLogin.Click += BtnAction_Click;

			lblToggle = new Label { Text = "Belum punya akun? Daftar disini", Location = new Point(90, 300), AutoSize = true, ForeColor = Color.Blue, Cursor = Cursors.Hand };
			lblToggle.Click += (s, e) => ToggleMode();

			this.Controls.Add(lblTitle);
			this.Controls.Add(l1); this.Controls.Add(txtUser);
			this.Controls.Add(l2); this.Controls.Add(txtPass);
			this.Controls.Add(btnLogin);
			this.Controls.Add(lblToggle);
		}

		private void ToggleMode()
		{
			isRegisterMode = !isRegisterMode;
			lblTitle.Text = isRegisterMode ? "REGISTER" : "LOGIN";
			btnLogin.Text = isRegisterMode ? "Daftar Sekarang" : "Masuk";
			lblToggle.Text = isRegisterMode ? "Sudah punya akun? Login disini" : "Belum punya akun? Daftar disini";
			txtUser.Text = ""; txtPass.Text = "";
		}

		private void BtnAction_Click(object sender, EventArgs e)
		{
			if (isRegisterMode) DoRegister();
			else DoLogin();
		}

		private void DoRegister()
		{
			var model = new UserRegistrationModel { Username = txtUser.Text, Password = txtPass.Text };
			var context = new ValidationContext(model);
			var results = new List<ValidationResult>();

			if (!Validator.TryValidateObject(model, context, results, true))
			{
				MessageBox.Show(results[0].ErrorMessage, "Validasi Gagal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}

			try
			{
				using var conn = DatabaseHelper.GetConnection();
				conn.Open();

				var (hash, salt) = SecurityHelper.HashPassword(txtPass.Text);
				string query = "INSERT INTO users (username, password_hash, password_salt) VALUES (@u, @h, @s)";

				using var cmd = new MySqlCommand(query, conn);
				cmd.Parameters.AddWithValue("@u", txtUser.Text);
				cmd.Parameters.AddWithValue("@h", hash);
				cmd.Parameters.AddWithValue("@s", salt);
				cmd.ExecuteNonQuery();

				MessageBox.Show("Registrasi Berhasil! Silakan Login.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
				ToggleMode();
			}
			catch (Exception ex)
			{
				MessageBox.Show("Error: Username mungkin sudah dipakai.\n" + ex.Message);
			}
		}

		private void DoLogin()
		{
			try
			{
				using var conn = DatabaseHelper.GetConnection();
				conn.Open();

				string query = "SELECT id, password_hash, password_salt FROM users WHERE username = @u";
				using var cmd = new MySqlCommand(query, conn);
				cmd.Parameters.AddWithValue("@u", txtUser.Text);

				using var reader = cmd.ExecuteReader();
				if (reader.Read())
				{
					int id = reader.GetInt32("id");
					string storedHash = reader.GetString("password_hash");
					string storedSalt = reader.GetString("password_salt");

					if (SecurityHelper.VerifyPassword(txtPass.Text, storedHash, storedSalt))
					{
						LoggedInUserId = id;
						this.Hide();
						new MainForm().ShowDialog();
						this.Close();
					}
					else
					{
						MessageBox.Show("Password salah!", "Login Gagal", MessageBoxButtons.OK, MessageBoxIcon.Error);
					}
				}
				else
				{
					MessageBox.Show("Username tidak ditemukan!", "Login Gagal", MessageBoxButtons.OK, MessageBoxIcon.Error);
				}
			}
			catch (Exception ex)
			{
				MessageBox.Show("Error DB: " + ex.Message);
			}
		}
	}
}