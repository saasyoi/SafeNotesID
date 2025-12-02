using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.Windows.Forms;

namespace SafeNotesID
{
	public class MainForm : Form
	{
		private DataGridView grid;
		private TextBox txtTitle, txtCategory, txtContent;
		private Button btnAdd, btnUpdate, btnDelete, btnClear;
		private int selectedNoteId = 0;

		public MainForm()
		{
			SetupUI();
			LoadNotes();
		}

		private void SetupUI()
		{
			this.Text = "SafeNotes ID - Encrypted Storage";
			this.Size = new Size(900, 600);
			this.StartPosition = FormStartPosition.CenterScreen;
			this.BackColor = Color.White;

			Panel panelInput = new Panel { Dock = DockStyle.Left, Width = 300, BackColor = Color.WhiteSmoke, Padding = new Padding(20) };

			Label l1 = new Label { Text = "Judul Note", Location = new Point(20, 20), AutoSize = true };
			txtTitle = new TextBox { Location = new Point(20, 45), Width = 240, Font = new Font("Segoe UI", 10) };

			Label l2 = new Label { Text = "Kategori", Location = new Point(20, 80), AutoSize = true };
			txtCategory = new TextBox { Location = new Point(20, 105), Width = 240, Font = new Font("Segoe UI", 10) };

			Label l3 = new Label { Text = "Isi Catatan (Rahasia)", Location = new Point(20, 140), AutoSize = true };
			txtContent = new TextBox { Location = new Point(20, 165), Width = 240, Height = 200, Multiline = true, Font = new Font("Segoe UI", 10), ScrollBars = ScrollBars.Vertical };

			btnAdd = new Button { Text = "Simpan", Location = new Point(20, 380), Width = 115, Height = 40, BackColor = Color.SeaGreen, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
			btnUpdate = new Button { Text = "Update", Location = new Point(145, 380), Width = 115, Height = 40, BackColor = Color.Orange, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
			btnDelete = new Button { Text = "Hapus", Location = new Point(20, 430), Width = 115, Height = 40, BackColor = Color.Crimson, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
			btnClear = new Button { Text = "Clear", Location = new Point(145, 430), Width = 115, Height = 40, BackColor = Color.Gray, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };

			btnAdd.Click += (s, e) => SaveNote(false);
			btnUpdate.Click += (s, e) => SaveNote(true);
			btnDelete.Click += (s, e) => DeleteNote();
			btnClear.Click += (s, e) => ClearForm();

			panelInput.Controls.Add(l1); panelInput.Controls.Add(txtTitle);
			panelInput.Controls.Add(l2); panelInput.Controls.Add(txtCategory);
			panelInput.Controls.Add(l3); panelInput.Controls.Add(txtContent);
			panelInput.Controls.Add(btnAdd); panelInput.Controls.Add(btnUpdate);
			panelInput.Controls.Add(btnDelete); panelInput.Controls.Add(btnClear);

			grid = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, ReadOnly = true, AllowUserToAddRows = false, BackgroundColor = Color.White };
			grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", DataPropertyName = "Id", Width = 50 });
			grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kategori", DataPropertyName = "Category", Width = 150 });
			grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Judul", DataPropertyName = "Title", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

			grid.CellClick += Grid_CellClick;

			this.Controls.Add(grid);
			this.Controls.Add(panelInput);
		}

		private void LoadNotes()
		{
			grid.DataSource = null;
			var list = new List<NoteItem>();
			try
			{
				using var conn = DatabaseHelper.GetConnection();
				conn.Open();
				string query = "SELECT id, title, category FROM notes WHERE user_id = @uid";
				using var cmd = new MySqlCommand(query, conn);
				cmd.Parameters.AddWithValue("@uid", LoginForm.LoggedInUserId);
				using var reader = cmd.ExecuteReader();
				while (reader.Read())
				{
					list.Add(new NoteItem
					{
						Id = reader.GetInt32("id"),
						Title = reader.GetString("title"),
						Category = reader.IsDBNull(2) ? "-" : reader.GetString("category")
					});
				}
			}
			catch (Exception ex) { MessageBox.Show(ex.Message); }
			grid.DataSource = list;
		}

		private void Grid_CellClick(object sender, DataGridViewCellEventArgs e)
		{
			if (e.RowIndex < 0) return;
			selectedNoteId = (int)grid.Rows[e.RowIndex].Cells[0].Value;
			LoadNoteContent(selectedNoteId);
		}

		private void LoadNoteContent(int noteId)
		{
			try
			{
				using var conn = DatabaseHelper.GetConnection();
				conn.Open();
				string query = "SELECT title, category, encrypted_content, iv, auth_tag FROM notes WHERE id = @id";
				using var cmd = new MySqlCommand(query, conn);
				cmd.Parameters.AddWithValue("@id", noteId);

				using var reader = cmd.ExecuteReader();
				if (reader.Read())
				{
					txtTitle.Text = reader.GetString("title");
					txtCategory.Text = reader.IsDBNull(1) ? "" : reader.GetString("category");

					byte[] content = (byte[])reader["encrypted_content"];
					byte[] iv = (byte[])reader["iv"];
					byte[] tag = (byte[])reader["auth_tag"];

					byte[] masterKey = SecurityHelper.GetMasterKey();
					txtContent.Text = SecurityHelper.DecryptData(content, iv, tag, masterKey);
				}
			}
			catch (Exception ex) { MessageBox.Show("Gagal mendekripsi: " + ex.Message); }
		}

		private void SaveNote(bool isUpdate)
		{
			var model = new NoteModel { Title = txtTitle.Text, Content = txtContent.Text, Category = txtCategory.Text };
			var context = new ValidationContext(model);
			var results = new List<ValidationResult>();

			if (!Validator.TryValidateObject(model, context, results, true))
			{
				MessageBox.Show(results[0].ErrorMessage);
				return;
			}

			try
			{
				byte[] masterKey = SecurityHelper.GetMasterKey();
				var (cipher, nonce, tag) = SecurityHelper.EncryptData(txtContent.Text, masterKey);

				using var conn = DatabaseHelper.GetConnection();
				conn.Open();
				string query = "";

				if (isUpdate && selectedNoteId > 0)
				{
					query = "UPDATE notes SET title=@t, category=@c, encrypted_content=@ec, iv=@iv, auth_tag=@at WHERE id=@id AND user_id=@u";
				}
				else
				{
					query = "INSERT INTO notes (user_id, title, category, encrypted_content, iv, auth_tag) VALUES (@u, @t, @c, @ec, @iv, @at)";
				}

				using var cmd = new MySqlCommand(query, conn);
				cmd.Parameters.AddWithValue("@u", LoginForm.LoggedInUserId);
				cmd.Parameters.AddWithValue("@t", txtTitle.Text);
				cmd.Parameters.AddWithValue("@c", txtCategory.Text);
				cmd.Parameters.AddWithValue("@ec", cipher);
				cmd.Parameters.AddWithValue("@iv", nonce);
				cmd.Parameters.AddWithValue("@at", tag);
				if (isUpdate) cmd.Parameters.AddWithValue("@id", selectedNoteId);

				cmd.ExecuteNonQuery();
				MessageBox.Show("Berhasil disimpan!");
				LoadNotes();
				ClearForm();
			}
			catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
		}

		private void DeleteNote()
		{
			if (selectedNoteId == 0) return;
			if (MessageBox.Show("Hapus catatan ini?", "Konfirmasi", MessageBoxButtons.YesNo) == DialogResult.No) return;

			using var conn = DatabaseHelper.GetConnection();
			conn.Open();
			new MySqlCommand($"DELETE FROM notes WHERE id={selectedNoteId}", conn).ExecuteNonQuery();
			LoadNotes();
			ClearForm();
		}

		private void ClearForm()
		{
			txtTitle.Text = ""; txtCategory.Text = ""; txtContent.Text = "";
			selectedNoteId = 0;
		}
	}
}