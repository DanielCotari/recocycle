using Microsoft.CodeAnalysis.Elfie.Diagnostics;
using Microsoft.Data.SqlClient;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text;

namespace Web_Recocycle.Models

{
    public class Empresa
    {
        [Key]
        public int IdUsuario { get; set; }
        public string NombreEmpresa { get; set; }
        public byte[] ImgLogo { get; set; }
        public string Categoria { get; set; }

        public int Telefono { get; set; }
        public string Correo { get; set; }
        public string Contrasenia { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime FechaModificacion { get; set; }
        public int Estado { get; set; }
        public int Rol { get; set; }


    }

    public class EmpresaHelper
    {
        private readonly string _connectionString;

        public EmpresaHelper(string connectionString)
        {
            _connectionString = connectionString;
        }

        public int RegistrarUsuario(Empresa empresa)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string query = @"INSERT INTO Usuario (correo, telefono, contrasenia, fechaRegistro, fechaModificacion, estado, idRol)
                         OUTPUT INSERTED.idUsuario
                         VALUES (@correo, @telefono, @contrasenia, GETDATE(), GETDATE(), @estado, @rol)";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@correo", empresa.Correo ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@telefono", empresa.Telefono);
                    cmd.Parameters.AddWithValue("@contrasenia", HashPassword(empresa.Contrasenia ?? ""));
                    cmd.Parameters.AddWithValue("@estado", empresa.Estado);
                    cmd.Parameters.AddWithValue("@rol", empresa.Rol);


                    return (int)cmd.ExecuteScalar();
                }
            }
        }


        public bool RegistrarEmpresaRecolector(Empresa empresa)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string query = @"INSERT INTO EmpresaRecolector (idUsuario, nombreEmpresa, imgLogo, categoria)
                         VALUES (@idUsuario, @nombreEmpresa, @imgLogo, @categoria)";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@idUsuario", empresa.IdUsuario);
                    cmd.Parameters.AddWithValue("@nombreEmpresa", empresa.NombreEmpresa);
                    cmd.Parameters.AddWithValue("@imgLogo", empresa.ImgLogo ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@categoria", empresa.Categoria ?? "");


                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }


        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(password);
                byte[] hash = sha256.ComputeHash(bytes);
                return BitConverter.ToString(hash).Replace("-", "").ToLower();
            }
        }

        public List<Empresa> ObtenerEmpresas()
        {
            var lista = new List<Empresa>();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string query = @"
            SELECT 
                e.idUsuario,
                e.nombreEmpresa,
                e.imgLogo,
                e.categoria,
                u.correo,
                u.telefono,
                u.contrasenia,
                u.fechaRegistro,
                u.fechaModificacion,
                u.estado,
                u.idRol
            FROM EmpresaRecolector e
            INNER JOIN Usuario u ON e.idUsuario = u.idUsuario
            WHERE u.idRol = 2"; // solo empresas

                using (SqlCommand cmd = new SqlCommand(query, con))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var empresa = new Empresa
                        {
                            IdUsuario = reader.GetInt32(reader.GetOrdinal("idUsuario")),
                            NombreEmpresa = reader.GetString(reader.GetOrdinal("nombreEmpresa")),
                            ImgLogo = reader.IsDBNull(reader.GetOrdinal("imgLogo")) ? null : (byte[])reader["imgLogo"],
                            Categoria = reader.GetString(reader.GetOrdinal("categoria")),
                            Correo = reader.IsDBNull(reader.GetOrdinal("correo")) ? "Sin correo" : reader.GetString(reader.GetOrdinal("correo")),
                            Telefono = reader.IsDBNull(reader.GetOrdinal("telefono")) ? 0 : reader.GetInt32(reader.GetOrdinal("telefono")),
                            Contrasenia = reader.IsDBNull(reader.GetOrdinal("contrasenia")) ? "Sin contraseña" : reader.GetString(reader.GetOrdinal("contrasenia")),
                            FechaRegistro = reader.IsDBNull(reader.GetOrdinal("fechaRegistro")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("fechaRegistro")),
                            FechaModificacion = reader.IsDBNull(reader.GetOrdinal("fechaModificacion")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("fechaModificacion")),
                            Estado = reader.IsDBNull(reader.GetOrdinal("estado")) ? 0 : (reader.GetBoolean(reader.GetOrdinal("estado")) ? 1 : 0),
                            Rol = reader.GetInt32(reader.GetOrdinal("idRol"))
                        };

                        lista.Add(empresa);
                    }
                }
            }

            return lista;
        }


        public void EliminarEmpresa(int idUsuario)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string queryEmpresa = "DELETE FROM EmpresaRecolector WHERE idUsuario = @idUsuario";
                using (SqlCommand cmd = new SqlCommand(queryEmpresa, con))
                {
                    cmd.Parameters.AddWithValue("@idUsuario", idUsuario);
                    cmd.ExecuteNonQuery();
                }
                string queryUsuario = "DELETE FROM Usuario WHERE idUsuario = @idUsuario";
                using (SqlCommand cmd = new SqlCommand(queryUsuario, con))
                {
                    cmd.Parameters.AddWithValue("@idUsuario", idUsuario);
                    cmd.ExecuteNonQuery();
                }
            }
        }


        public void ActualizarEmpresa(Empresa empresa)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string queryEmpresa = @"UPDATE EmpresaRecolector SET
                                nombreEmpresa = @nombreEmpresa,
                                imgLogo = @imgLogo,
                                categoria = @categoria
                                WHERE idUsuario = @idUsuario";

                using (SqlCommand cmd = new SqlCommand(queryEmpresa, con))
                {
                    cmd.Parameters.AddWithValue("@nombreEmpresa", empresa.NombreEmpresa);
                    cmd.Parameters.AddWithValue("@imgLogo", empresa.ImgLogo ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@categoria", empresa.Categoria ?? "");
                    cmd.Parameters.AddWithValue("@idUsuario", empresa.IdUsuario);
                    cmd.ExecuteNonQuery();
                }

                string queryUsuario = @"UPDATE Usuario SET
                                correo = @correo,
                                telefono = @telefono,
                                fechaModificacion = GETDATE()
                                WHERE idUsuario = @idUsuario";

                using (SqlCommand cmd = new SqlCommand(queryUsuario, con))
                {
                    cmd.Parameters.AddWithValue("@correo", empresa.Correo ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@telefono", empresa.Telefono);
                    cmd.Parameters.AddWithValue("@idUsuario", empresa.IdUsuario);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public Empresa ObtenerEmpresaPorId(int idUsuario)
        {
            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                string query = @"
            SELECT 
                e.nombreEmpresa,
                e.imgLogo,
                e.categoria,
                u.correo,
                u.telefono
            FROM EmpresaRecolector e
            INNER JOIN Usuario u ON e.idUsuario = u.idUsuario
            WHERE e.idUsuario = @idUsuario";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@idUsuario", idUsuario);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Empresa
                            {
                                IdUsuario = idUsuario,
                                NombreEmpresa = reader.GetString(0),
                                ImgLogo = reader.IsDBNull(1) ? null : (byte[])reader["imgLogo"],
                                Categoria = reader.GetString(2),
                                Correo = reader.IsDBNull(3) ? "Sin correo" : reader.GetString(3),
                                Telefono = reader.IsDBNull(4) ? 0 : reader.GetInt32(4)
                            };
                        }
                    }
                }
            }

            return null;
        }




    }


}
