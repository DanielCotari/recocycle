using Microsoft.AspNetCore.Mvc;
using System.Diagnostics.Contracts;
using Web_Recocycle.Data;
using Web_Recocycle.Models;

namespace Web_Recocycle.Controllers
{
    public class AdministradorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly DatabaseHelper _helper;
        private readonly EmpresaHelper _empresaHelper;
        private readonly RecicladoresHelper _recicladoresHelper;

        public AdministradorController(ApplicationDbContext context, IConfiguration configuration)
        {
            _helper = new DatabaseHelper(configuration);
            _context = context;
            _configuration = configuration;
            string connectionString = configuration.GetConnectionString("DefaultConnection");
            _empresaHelper = new EmpresaHelper(connectionString);
            _recicladoresHelper = new RecicladoresHelper(connectionString);
        }

        public IActionResult Index()
        {
            var idUsuario = HttpContext.Session.GetInt32("IdUsuario");
            if (idUsuario == null)
            {
                return RedirectToAction("LoginAdministrador");
            }
            var usuariosTop = new List<Reciclador>
    {
        new Reciclador { Nombres = "Juan Pérez López", Puntos = 270 },
        new Reciclador { Nombres = "Pedro Gómez", Puntos = 250 },
        new Reciclador { Nombres = "María López", Puntos = 200 }
    };

            var premio = _context.Premio
                .OrderByDescending(p => p.FechaRegistro)
                .FirstOrDefault();

            var empresasActivas = 17;
            var personasReciclaron = 201;

            ViewBag.TopUsuarios = usuariosTop;
            ViewBag.Premio = premio;
            ViewBag.EmpresasActivas = empresasActivas;
            ViewBag.PersonasReciclaron = personasReciclaron;

            return View(); // ← ahora sí muestra el menú principal
        }


        public IActionResult Ranking()
        {
            var recicladores = _recicladoresHelper.ObtenerRankingRecicladores();
            return View(recicladores);
        }
        

        public IActionResult LoginAdministrador()
        {
            return View(); 
        }


        [HttpPost]
        public IActionResult IniciarSesion(string correo, string contrasenia)
        {
            var usuario = _helper.IniciarSesionAdministrador(correo, contrasenia);

            if (usuario.Sesion != 0)
            {
                
                HttpContext.Session.SetInt32("IdUsuario", usuario.Sesion);

                return RedirectToAction("Index");
            }

            ViewBag.Error = "Credenciales inválidas o no eres administrador.";
            return View("Index");
        }

        [HttpPost]
        public IActionResult RegistrarAdministrador(Administrador admin)
        {
            admin.FechaRegistro = DateTime.Now;
            admin.FechaModificacion = DateTime.Now;
            admin.Estado = 1;

            int id = _helper.RegistrarAdministrador(admin);
            return RedirectToAction("LoginAdministrador");
        }

        //Premio 
        public IActionResult Premio()
        {

            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Premio(IFormFile ImgPremio, string Nombre, DateTime FechaLimite)
        {
            var idUsuario = HttpContext.Session.GetInt32("IdUsuario");
            byte[] imagenBytes = null;

            if (ImgPremio != null && ImgPremio.Length > 0)
            {
                using (var ms = new MemoryStream())
                {
                    await ImgPremio.CopyToAsync(ms);
                    imagenBytes = ms.ToArray();
                }
            }

            if (idUsuario == null)
                return RedirectToAction("LoginAdministrador");

            var nuevoPremio = new Premio
            {
                Nombre = Nombre,
                FechaLimite = FechaLimite,
                ImgPremio = imagenBytes,
                FechaRegistro = DateTime.Now,
                IdUsuario = idUsuario.Value
            };


            _context.Premio.Add(nuevoPremio);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }


        //EMPRESA
        public IActionResult CrudEmpresa()
        {
            List<Empresa> empresas = _empresaHelper.ObtenerEmpresas();
            return View(empresas);
        }

        public IActionResult RegistrarEmpresa()
        {
            return View();
        }


        [HttpPost]
        public async Task<IActionResult> RegistrarEmpresa(IFormFile logo, string nombreEmpresa, string[] categoria, string correo, string telefono, string contraseña)
        {

            byte[] logoBytes = null;

            if (logo != null && logo.Length > 0)
            {
                using (var ms = new MemoryStream())
                {
                    await logo.CopyToAsync(ms);
                    logoBytes = ms.ToArray();
                }
            }
            else
            {
               
                var defaultLogoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "default-logo.png");

                if (System.IO.File.Exists(defaultLogoPath))
                {
                    logoBytes = await System.IO.File.ReadAllBytesAsync(defaultLogoPath);
                }
                else
                {
                    // Si no existe, puedes lanzar un error o dejar el logo como null
                    ViewBag.Error = "No se encontró el logo por defecto.";
                    return View();
                }
            }


            string categoriasFinal = string.Join(", ", categoria);
            //Console.WriteLine($"Nombre: {nombreEmpresa}");
            //Console.WriteLine($"Correo: {correo}");
            //Console.WriteLine($"Teléfono: {telefono}");
            //Console.WriteLine($"Contraseña: {contraseña}");
            //Console.WriteLine($"Categorías: {string.Join(", ", categoria)}");

            Empresa nuevaEmpresa = new Empresa
            {
                NombreEmpresa = nombreEmpresa,
                Categoria = categoriasFinal,
                Correo = correo,
                Telefono = int.Parse(telefono),
                Contrasenia = contraseña,
                ImgLogo = logoBytes,
                FechaRegistro = DateTime.Now,
                FechaModificacion = DateTime.Now,
                Estado = 1,
                Rol = 2
            };

            int nuevoId = _empresaHelper.RegistrarUsuario(nuevaEmpresa);
            nuevaEmpresa.IdUsuario = nuevoId;

            bool registrado = _empresaHelper.RegistrarEmpresaRecolector(nuevaEmpresa);

            if (registrado)
                return RedirectToAction("CrudEmpresa"); // o tu panel de administración
            else
                ViewBag.Error = "No se pudo registrar la empresa.";

            return View();
        }


        [HttpPost]
        public IActionResult EliminarEmpresa(int idUsuario)
        {
            _empresaHelper.EliminarEmpresa(idUsuario); // usa tu helper real
            return RedirectToAction("CrudEmpresa");
        }

 
        public IActionResult ModificarEmpresa(int id)
        {
            var empresa = _empresaHelper.ObtenerEmpresaPorId(id);
            if (empresa == null)
            {
                return NotFound();
            }
            return View(empresa);
        }

        [HttpPost]
        public async Task<IActionResult> ModificarEmpresa(Empresa empresa, IFormFile Logo)
        {
            if (Logo != null && Logo.Length > 0)
            {
                using (var ms = new MemoryStream())
                {
                    await Logo.CopyToAsync(ms);
                    empresa.ImgLogo = ms.ToArray();
                }
            }

            _empresaHelper.ActualizarEmpresa(empresa);

            return RedirectToAction("CrudEmpresa");
        }


        

    }

}
