using Microsoft.Data.SqlClient;
using System.Text;

using System.Security.Cryptography;

namespace Web_Recocycle.Models
{
    public class Usuario
    {
        public int IdUsuario { get; set; }
        public int Telefono { get; set; }
        public string Correo { get; set; }
        public string Contrasenia { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime FechaModificacion { get; set; }
        public int Estado { get; set; }
        public int Rol { get; set; }

        public int Sesion { get; set; }
        public int RolSesion { get; set; }
    }

    public static class SesionGlobal
    {
        public static int IdUsuario { get; set; }
    }

    public class DatabaseHelper
    {
        private readonly string _connectionString;

        public DatabaseHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public static string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }

        public Usuario IniciarSesion(string correo, string contraseña)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string query = @"SELECT idUsuario, idRol
                         FROM Usuario 
                         WHERE correo = @correo AND contrasenia = @contrasenia AND estado = 1";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@correo", correo);

                    string contraseñaCifrada = HashPassword(contraseña);

                    cmd.Parameters.AddWithValue("@contrasenia", contraseñaCifrada);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            SesionGlobal.IdUsuario = reader.GetInt32(0);
                            return new Usuario
                            {
                                Sesion = reader.GetInt32(0),
                                RolSesion = reader.GetInt32(1)
                            };
                        }
                    }
                }
            }

            return new Usuario
            {
                Sesion = 0,
                RolSesion = 0
            };
        }



        //Registro administrador
        public int RegistrarAdministrador(Administrador admin)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                // 1. Insertar en Usuario
                string queryUsuario = @"INSERT INTO Usuario (telefono, correo, contrasenia, fechaRegistro, fechaModificacion, estado, idRol)
                                OUTPUT INSERTED.idUsuario
                                VALUES (@telefono, @correo, @contrasenia, @fechaRegistro, @fechaModificacion, @estado, @idRol)";

                using (SqlCommand cmd = new SqlCommand(queryUsuario, con))
                {
                    cmd.Parameters.AddWithValue("@telefono", admin.Telefono);
                    cmd.Parameters.AddWithValue("@correo", admin.Correo);
                    cmd.Parameters.AddWithValue("@contrasenia", HashPassword(admin.Contrasenia));
                    cmd.Parameters.AddWithValue("@fechaRegistro", admin.FechaRegistro);
                    cmd.Parameters.AddWithValue("@fechaModificacion", admin.FechaModificacion);
                    cmd.Parameters.AddWithValue("@estado", admin.Estado);
                    cmd.Parameters.AddWithValue("@idRol", 1); // ← Rol de administrador

                    int idUsuario = (int)cmd.ExecuteScalar();

                    // 2. Insertar en Administrador
                    string queryAdmin = @"INSERT INTO Administrador (idUsuario, nombres, apellidos, genero)
                                  VALUES (@idUsuario, @nombres, @apellidos, @genero)";

                    using (SqlCommand cmdAdmin = new SqlCommand(queryAdmin, con))
                    {
                        cmdAdmin.Parameters.AddWithValue("@idUsuario", idUsuario);
                        cmdAdmin.Parameters.AddWithValue("@nombres", admin.Nombres);
                        cmdAdmin.Parameters.AddWithValue("@apellidos", admin.Apellidos);
                        cmdAdmin.Parameters.AddWithValue("@genero", admin.Genero);

                        cmdAdmin.ExecuteNonQuery();
                    }

                    return idUsuario;
                }
            }
        }


        public Usuario IniciarSesionAdministrador(string correo, string contraseña)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string contraseñaCifrada = HashPassword(contraseña);
                Console.WriteLine("Hash generado: " + contraseñaCifrada);

                string query = @"SELECT idUsuario, idRol
                         FROM Usuario
                         WHERE correo = @correo AND contrasenia = @contrasenia AND estado = 1";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@correo", correo);
                    cmd.Parameters.AddWithValue("@contrasenia", contraseñaCifrada);
                    //cmd.Parameters.AddWithValue("@contrasenia", HashPassword(contraseña));
                    // cmd.Parameters.AddWithValue("@contrasenia", hashed);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int rol = reader.GetInt32(1);
                            if (rol == 1) // ← solo si es administrador
                            {
                                return new Usuario
                                {
                                    Sesion = reader.GetInt32(0),
                                    RolSesion = 1
                                };
                            }
                        }
                    }
                }
            }

            return new Usuario { Sesion = 0, RolSesion = 0 };
        }


    }
}
