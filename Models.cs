using System.ComponentModel.DataAnnotations;

namespace SafeNotesID
{
	public class UserRegistrationModel
	{
		[Required(ErrorMessage = "Username wajib diisi")]
		public string Username { get; set; }

		[Required(ErrorMessage = "Password wajib diisi")]
		[MinLength(8, ErrorMessage = "Password minimal 8 karakter")]
		[RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$", ErrorMessage = "Password harus ada Huruf Besar, Kecil, dan Angka")]
		public string Password { get; set; }
	}

	public class NoteModel
	{
		[Required(ErrorMessage = "Judul wajib diisi")]
		[StringLength(100, ErrorMessage = "Judul maksimal 100 karakter")]
		public string Title { get; set; }

		[Required(ErrorMessage = "Isi catatan wajib diisi")]
		public string Content { get; set; }

		public string Category { get; set; }
	}

	public class NoteItem
	{
		public int Id { get; set; }
		public string Title { get; set; }
		public string Category { get; set; }
	}
}