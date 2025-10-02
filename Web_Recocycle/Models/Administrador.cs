using Microsoft.Data.SqlClient;
namespace Web_Recocycle.Models

{
    public class Administrador  : Usuario
    {
        public int Id { get; set; }
        public string Nombres { get; set; }
        public string Apellidos { get; set; }
        public char Genero { get; set; }
    }

    public class RecicladoresHelper
    {
        private readonly string _connectionString;

        public RecicladoresHelper(string connectionString)
        {
            _connectionString = connectionString;
        }
        public List<Reciclador> ObtenerRankingRecicladores()
        {
            var lista = new List<Reciclador>();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string query = @"
    SELECT idUsuario, Nombres, Apellidos, ImgPerfil, Puntos
    FROM Reciclador
    ORDER BY Puntos DESC";


                using (SqlCommand cmd = new SqlCommand(query, con))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new Reciclador
                        {
                            Id = reader.GetInt32(0),
                            Nombres = reader.GetString(1),
                            Apellidos = reader.GetString(2),
                            ImgPerfil = !reader.IsDBNull(3) ? (byte[])reader.GetValue(3) : new byte[0],

                            Puntos = reader.GetInt32(4)
                        });
                    }
                }
            }

            return lista;
        }

    }
}
