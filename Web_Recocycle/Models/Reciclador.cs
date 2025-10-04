using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

using System.Security.Cryptography;
using System.Text;

namespace Web_Recocycle.Models
{
    public class Reciclador : Usuario
    {
        public int Id { get; set; }
        public string Nombres { get; set; }
        public string Apellidos { get; set; }
        public char Genero { get; set; }
        public int Puntos { get; set; }
        public byte[] ImgPerfil { get; set; }
    }

    public class UsuarioRecicladorViewModel
    {
        public Usuario? Usuario { get; set; }
        public Reciclador? Reciclador { get; set; }
        public List<Reciclador>  TopRecicladores { get; set; } = new List<Reciclador>();
        public Premio Premio { get; set; }
    }

    public class DatabaseHelper1
    {
        private readonly string _connectionString;

        public DatabaseHelper1(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        //Lectura de datos
        public UsuarioRecicladorViewModel DatosUsuario(int id)
        {
            var vm = new UsuarioRecicladorViewModel();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string query = @"SELECT u.correo, r.nombres, r.apellidos, r.puntos, r.imgPerfil
                         FROM Usuario u
                         INNER JOIN Reciclador r ON r.idUsuario = u.idUsuario
                         WHERE u.idUsuario = @idUsuario AND u.estado = 1";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@idUsuario", id);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            vm.Usuario = new Usuario
                            {
                                Correo = reader.GetString(0)
                            };
                            vm.Reciclador = new Reciclador
                            {
                                Nombres = reader.GetString(1),
                                Apellidos = reader.GetString(2),
                                Puntos = reader.GetInt32(3),
                                ImgPerfil = reader.IsDBNull(4) ? null : (byte[])reader[4]
                            };
                        }
                        else
                        {
                            vm.Usuario = new Usuario { Correo = "" };
                            vm.Reciclador = new Reciclador { Nombres = "No se encontraron datos", Apellidos = "", Puntos = 0 };
                        }
                    }
                }
            }

            vm.TopRecicladores = Top10Recicladores();
            vm.Premio = ObtenerPremio();

            return vm;
        }

        //Lista del Ranking
        public List<Reciclador> Top10Recicladores()
        {
            var lista = new List<Reciclador>();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string query = @"SELECT TOP 10 r.nombres, r.apellidos, r.puntos, r.imgPerfil
                         FROM Reciclador r
                         ORDER BY r.puntos DESC";

                using (SqlCommand cmd = new SqlCommand(query, con))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new Reciclador
                        {
                            Nombres = reader.GetString(0),
                            Apellidos = reader.GetString(1),
                            Puntos = reader.GetInt32(2),
                            ImgPerfil = reader.IsDBNull(3) ? null : (byte[])reader[3]
                        });
                    }
                }
            }

            return lista;
        }

        //verificar si el correo ya existe en EMPRESA
        public bool CorreoExiste(string correo)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                string query = "SELECT COUNT(*) FROM Usuario WHERE correo = @correo";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@correo", correo);
                int count = (int)cmd.ExecuteScalar();
                return count > 0; // true si el correo ya existe
            }
        }

        public bool TelefonoValido(int telefono)
        {
            string telStr = telefono.ToString();

            if (telStr.Length > 8 || telStr.Length < 7)
                return false;

            foreach (char c in telStr)
            {
                if (!char.IsDigit(c))
                    return false;
            }

            return true;
        }

        public static string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2")); // Convierte a hexadecimal
                }
                return builder.ToString();
            }
        }

        public int RegistrarUsuario(Usuario user, Reciclador reciclador)
        {

            if (CorreoExiste(user.Correo))
            {
                return 3; // código 3 para "correo ya existe"
            }

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();
                SqlTransaction transaction = con.BeginTransaction();

                try
                {
                    string insertUsuario = @"
                            INSERT INTO Usuario (telefono, correo, contrasenia, idRol)
                            VALUES (@telefono, @correo, @contrasenia, @idRol);
                            SELECT SCOPE_IDENTITY();";

                    SqlCommand cmdUsuario = new SqlCommand(insertUsuario, con, transaction);
                    cmdUsuario.Parameters.AddWithValue("@telefono", user.Telefono);
                    cmdUsuario.Parameters.AddWithValue("@correo", user.Correo);

                    string contraseñaCifrada = HashPassword(user.Contrasenia);

                    cmdUsuario.Parameters.AddWithValue("@contrasenia", contraseñaCifrada);
                    cmdUsuario.Parameters.AddWithValue("@idRol", 3); // Asgina el Rol Reciclador

                    int idUsuario = Convert.ToInt32((decimal)cmdUsuario.ExecuteScalar());

                    string insertReciclador = @"
                            INSERT INTO Reciclador (idUsuario, nombres, apellidos, genero, imgPerfil)
                            VALUES (@idUsuario, @nombres, @apellidos, @genero, @imgPerfil);";

                    SqlCommand cmdReciclador = new SqlCommand(insertReciclador, con, transaction);
                    cmdReciclador.Parameters.AddWithValue("@idUsuario", idUsuario);
                    cmdReciclador.Parameters.AddWithValue("@nombres", reciclador.Nombres);
                    cmdReciclador.Parameters.AddWithValue("@apellidos", reciclador.Apellidos);
                    cmdReciclador.Parameters.AddWithValue("@genero", reciclador.Genero);
                    cmdReciclador.Parameters.AddWithValue("@imgPerfil", reciclador.ImgPerfil);

                    cmdReciclador.ExecuteNonQuery();

                    transaction.Commit();
                    return 1;
                }
                catch
                {
                    transaction.Rollback();
                    return 2;
                }
            }
        }

        public Premio ObtenerPremio()
        {
            var vm = new Premio();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string query = @"SELECT TOP 1 nombre, imgPremio, fechaLimite
                         FROM Premio
                         ORDER BY fechaLimite DESC";

                using (SqlCommand cmd = new SqlCommand(query, con))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        vm = new Premio
                        {
                            Nombre = reader.GetString(0),
                            ImgPremio = reader.IsDBNull(1) ? null : (byte[])reader[1],
                            FechaLimite = reader.GetDateTime(2)
                        };
                    }
                }
            }

            return vm;
        }



    }
}
