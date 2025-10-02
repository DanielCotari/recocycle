using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Web_Recocycle.Models;

namespace Web_Recocycle.Controllers
{
    public class UsuarioController : Controller
    {

        private readonly ILogger<UsuarioController> _logger;
        private readonly DatabaseHelper1 _db;

        public UsuarioController(ILogger<UsuarioController> logger, DatabaseHelper1 db)
        {
            _logger = logger;
            _db = db;
        }

        public ActionResult PerfilReciclador()
        {
            int id = SesionGlobal.IdUsuario;
            var vm = _db.DatosUsuario(id);
            return View(vm);
        }

        public ActionResult RegistroReciclaje()
        {
            return View();
        }
    }
}
