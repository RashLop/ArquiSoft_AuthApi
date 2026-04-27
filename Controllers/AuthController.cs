using Microsoft.AspNetCore.Mvc;
using ProyectoArqSoft.Application.Interfaces;
using ProyectoArqSoft.Domain.DTOs;
using ProyectoArqSoft.Domain.Validators;
using ProyectoArqSoft.Infrastructure.Helpers;

namespace AuthApi.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IUsuarioService _usuarioService;

        public AuthController(
            IAuthService authService,
            IUsuarioService usuarioService)
        {
            _authService = authService;
            _usuarioService = usuarioService;
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] UsuarioLoginRequestDto loginRequest)
        {
            Result validacion = _authService.IniciarSesion(
                loginRequest,
                out UsuarioLoginResponseDto? respuesta
            );

            if (!validacion.IsSuccess)
                return Unauthorized(new { mensaje = validacion.Error });

            if (respuesta == null)
                return BadRequest(new { mensaje = "No se pudo iniciar sesión." });

            return Ok(respuesta);
        }

        [HttpPost("register")]
        public IActionResult Register([FromBody] UsuarioRegistroDto registro)
        {
            string role = "Bioquimico";

            registro.UserName = CredencialesHelper.GenerarUserName(
                registro.Nombres,
                registro.ApellidoPaterno,
                registro.Ci
            );

            registro.Password = CredencialesHelper.GenerarPasswordTemporal();

            Result resultado = _usuarioService.CrearUsuario(registro, role, null);

            if (!resultado.IsSuccess)
                return BadRequest(new { mensaje = resultado.Error });

            return Ok(new
            {
                mensaje = "Usuario registrado correctamente. Revisa las credenciales generadas y tu correo electrónico.",
                userName = registro.UserName
            });
        }

        [HttpGet("activar-cuenta/validar")]
        public IActionResult ValidarActivacionCuenta([FromQuery] string token)
        {
            token = token?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(token))
                return BadRequest(new { mensaje = "Token inválido." });

            Result resultado = _usuarioService.ValidarActivacionCuenta(token);

            if (!resultado.IsSuccess)
                return BadRequest(new { mensaje = resultado.Error });

            return Ok(new
            {
                mensaje = "Token válido. Ahora debes definir tu nueva contraseña."
            });
        }

        [HttpPost("activar-cuenta")]
        public IActionResult ActivarCuenta([FromBody] ActivarCuentaRequest request)
        {
            string token = request.Token?.Trim() ?? string.Empty;
            string nuevaPassword = request.NuevaPassword?.Trim() ?? string.Empty;
            string confirmarPassword = request.ConfirmarPassword?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(token))
                return BadRequest(new { mensaje = "Token inválido." });

            if (string.IsNullOrWhiteSpace(nuevaPassword))
                return BadRequest(new { mensaje = "La nueva contraseña es obligatoria." });

            if (nuevaPassword != confirmarPassword)
                return BadRequest(new { mensaje = "La contraseña y su confirmación no coinciden." });

            Result resultado = _usuarioService.ActivarCuenta(token, nuevaPassword);

            if (!resultado.IsSuccess)
                return BadRequest(new { mensaje = resultado.Error });

            return Ok(new
            {
                mensaje = "Cuenta activada correctamente. Ya puedes iniciar sesión."
            });
        }
    }

    public class ActivarCuentaRequest
    {
        public string Token { get; set; } = string.Empty;
        public string NuevaPassword { get; set; } = string.Empty;
        public string ConfirmarPassword { get; set; } = string.Empty;
    }
}