using MySql.Data.MySqlClient;
using System.Data;

namespace SafeNotesID
{
	public static class DatabaseHelper
	{
		private static string ConnectionString = "Server=localhost;Database=safenotes_db;Uid=root;Pwd=;";

		public static MySqlConnection GetConnection()
		{
			return new MySqlConnection(ConnectionString);
		}
	}
}