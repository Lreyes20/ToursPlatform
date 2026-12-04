using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToursPlatform.Models;

namespace ToursPlatform.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.TodosStaff)]
public sealed class ApiAdminController(
    AppDbContext db,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    // ---------------- Dashboard ----------------

    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<DashboardApiDto>>> Dashboard(CancellationToken ct)
    {
        var reservas = await db.Reservas.AsNoTracking()
            .Select(r => new { r.Estado, r.Total })
            .ToListAsync(ct);
        var cfg = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();

        return Ok(ApiResponse<DashboardApiDto>.Ok(new DashboardApiDto
        {
            TotalReservas = reservas.Count,
            Pendientes = reservas.Count(r => r.Estado == EstadoReserva.Pendiente),
            Confirmadas = reservas.Count(r => r.Estado == EstadoReserva.Confirmada),
            Canceladas = reservas.Count(r => r.Estado == EstadoReserva.Cancelada),
            ToursActivos = await db.Tours.CountAsync(t => t.Activo, ct),
            TotalUsuarios = await db.Users.CountAsync(ct),
            IngresosConfirmados = reservas.Where(r => r.Estado == EstadoReserva.Confirmada).Sum(r => r.Total),
            Moneda = cfg.Moneda
        }));
    }

    // ---------------- Historial Anual y Promedio Mensual ----------------

    [HttpGet("historial")]
    public async Task<ActionResult<ApiResponse<HistorialAnualApiDto>>> HistorialAnual([FromQuery] int? anio, CancellationToken ct)
    {
        var year = anio ?? DateTime.Today.Year;
        var inicio = new DateOnly(year, 1, 1);
        var fin = new DateOnly(year, 12, 31);
        var cfg = await db.Configuraciones.AsNoTracking().FirstOrDefaultAsync(ct) ?? new ConfiguracionAgencia();

        var reservas = await db.Reservas.AsNoTracking().Include(r => r.Tour)
            .Where(r => r.FechaTour >= inicio && r.FechaTour <= fin)
            .OrderByDescending(r => r.FechaTour)
            .Select(r => new ReservaAdminApiDto
            {
                Id = r.Id,
                CodigoReserva = r.CodigoReserva,
                TourId = r.TourId,
                TourTitulo = r.Tour != null ? r.Tour.TituloEs : $"Tour #{r.TourId}",
                TourZona = r.Tour != null ? r.Tour.Zona : null,
                FechaTour = r.FechaTour,
                HoraSalida = r.HoraSalida,
                Adultos = r.Adultos,
                Ninos = r.Ninos,
                Total = r.Total,
                Moneda = r.Moneda,
                NombreCliente = r.NombreCliente,
                Correo = r.Correo,
                Telefono = r.Telefono,
                Estado = r.Estado,
                FechaReserva = r.FechaReserva
            })
            .ToListAsync(ct);

        string[] nombres = ["Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"];
        var meses = Enumerable.Range(1, 12).Select(m =>
        {
            var delMes = reservas.Where(r => r.FechaTour.Month == m).ToList();
            return new MesHistorialApiDto
            {
                Mes = m,
                NombreMes = nombres[m - 1],
                Total = delMes.Count,
                Confirmadas = delMes.Count(r => r.Estado == EstadoReserva.Confirmada),
                Pendientes = delMes.Count(r => r.Estado == EstadoReserva.Pendiente),
                Canceladas = delMes.Count(r => r.Estado == EstadoReserva.Cancelada),
                Personas = delMes.Where(r => r.Estado != EstadoReserva.Cancelada).Sum(r => r.Adultos + r.Ninos),
                Ingresos = delMes.Where(r => r.Estado != EstadoReserva.Cancelada).Sum(r => r.Total)
            };
        }).ToList();

        var pico = meses.OrderByDescending(m => m.Total).First();
        var mesesConDatos = Math.Max(1, meses.Count(m => m.Total > 0));

        return Ok(ApiResponse<HistorialAnualApiDto>.Ok(new HistorialAnualApiDto
        {
            Anio = year,
            TotalAnio = reservas.Count,
            ConfirmadasAnio = reservas.Count(r => r.Estado == EstadoReserva.Confirmada),
            CanceladasAnio = reservas.Count(r => r.Estado == EstadoReserva.Cancelada),
            IngresosAnio = reservas.Where(r => r.Estado != EstadoReserva.Cancelada).Sum(r => r.Total),
            Moneda = cfg.Moneda,
            PromedioMensual = Math.Round(reservas.Count / 12.0, 1),
            MesPico = pico.Total > 0 ? $"{pico.NombreMes} ({pico.Total})" : "Sin datos",
            MaxMesCantidad = Math.Max(1, pico.Total),
            Meses = meses,
            Reservas = reservas
        }));
    }

    // ---------------- Tours (vista completa para edición en Admin) ----------------

    [HttpGet("tours")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<Tour>>>> ListarToursAdmin(CancellationToken ct)
    {
        var tours = await db.Tours.AsNoTracking().OrderByDescending(t => t.Id).ToListAsync(ct);
        return Ok(ApiResponse<IReadOnlyList<Tour>>.Ok(tours));
    }

    [HttpGet("tours/{id:int}")]
    public async Task<ActionResult<ApiResponse<Tour>>> ObtenerTourAdmin(int id, CancellationToken ct)
    {
        var t = await db.Tours.AsNoTracking()
            .Include(x => x.Fotos.OrderBy(f => f.Orden))
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return t is null ? NotFound(ApiResponse<Tour>.Fallo("Tour no encontrado.")) : Ok(ApiResponse<Tour>.Ok(t));
    }

    // ---------------- Usuarios y Roles (SOLO Admin) ----------------

    [HttpGet("usuarios")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UsuarioApiDto>>>> ListarUsuarios(CancellationToken ct)
    {
        var users = await db.Users.AsNoTracking().OrderBy(u => u.NombreCompleto).ToListAsync(ct);
        var list = new List<UsuarioApiDto>(users.Count);
        foreach (var u in users)
        {
            var roles = await userManager.GetRolesAsync(u);
            list.Add(new UsuarioApiDto
            {
                Id = u.Id,
                Email = u.Email ?? "",
                NombreCompleto = u.NombreCompleto,
                Rol = roles.FirstOrDefault() ?? RolesSistema.SoloLectura,
                Activo = u.Activo,
                Bloqueado = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow,
                CreadoEn = u.CreadoEn
            });
        }
        return Ok(ApiResponse<IReadOnlyList<UsuarioApiDto>>.Ok(list));
    }

    [HttpPost("usuarios")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<string>>> CrearUsuario([FromBody] UsuarioCreateApiDto dto)
    {
        if (!RolesSistema.Lista.Contains(dto.Rol))
            return BadRequest(ApiResponse<string>.Fallo("Rol inválido."));

        var email = dto.Email.Trim().ToLowerInvariant();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            NombreCompleto = dto.NombreCompleto.Trim(),
            Activo = true,
            CreadoEn = DateTime.UtcNow
        };

        var res = await userManager.CreateAsync(user, dto.Password);
        if (!res.Succeeded)
            return BadRequest(ApiResponse<string>.Fallo(string.Join(" ", res.Errors.Select(e => e.Description))));

        await userManager.AddToRoleAsync(user, dto.Rol);
        return Ok(ApiResponse<string>.Ok(user.Id, $"Usuario creado con rol {dto.Rol}."));
    }

    [HttpPut("usuarios/{id}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<object?>>> ActualizarUsuario(string id, [FromBody] UsuarioUpdateApiDto dto)
    {
        if (!RolesSistema.Lista.Contains(dto.Rol))
            return BadRequest(ApiResponse<object?>.Fallo("Rol inválido."));

        var u = await userManager.FindByIdAsync(id);
        if (u is null) return NotFound(ApiResponse<object?>.Fallo("Usuario no encontrado."));

        var actualId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (u.Id == actualId && (!dto.Activo || dto.Rol != RolesSistema.Admin))
            return BadRequest(ApiResponse<object?>.Fallo("No puedes quitarte el rol Admin ni desactivar tu propia cuenta."));

        u.NombreCompleto = dto.NombreCompleto.Trim();
        u.Activo = dto.Activo;
        await userManager.UpdateAsync(u);

        var rolesActuales = await userManager.GetRolesAsync(u);
        if (!rolesActuales.Contains(dto.Rol) || rolesActuales.Count != 1)
        {
            await userManager.RemoveFromRolesAsync(u, rolesActuales);
            await userManager.AddToRoleAsync(u, dto.Rol);
        }

        return Ok(ApiResponse<object?>.Ok(null, "Usuario actualizado."));
    }

    [HttpPost("usuarios/{id}/desbloquear")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<object?>>> DesbloquearUsuario(string id)
    {
        var u = await userManager.FindByIdAsync(id);
        if (u is null) return NotFound();
        await userManager.SetLockoutEndDateAsync(u, null);
        await userManager.ResetAccessFailedCountAsync(u);
        return Ok(ApiResponse<object?>.Ok(null, "Usuario desbloqueado."));
    }

    [HttpDelete("usuarios/{id}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = RolesSistema.Admin)]
    public async Task<ActionResult<ApiResponse<object?>>> EliminarUsuario(string id)
    {
        var actualId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == actualId)
            return BadRequest(ApiResponse<object?>.Fallo("No puedes eliminar tu propia cuenta."));

        var u = await userManager.FindByIdAsync(id);
        if (u is null) return NotFound();
        await userManager.DeleteAsync(u);
        return Ok(ApiResponse<object?>.Ok(null, "Usuario eliminado."));
    }
}
