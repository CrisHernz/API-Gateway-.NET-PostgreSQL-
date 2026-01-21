using ApiEmpleado.Data;
using ApiEmpleado.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiEmpleado.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmpleadosController : ControllerBase
    {
        private readonly EmpleadoDbContext _context;

        public EmpleadosController(EmpleadoDbContext context)
        {
            _context = context;
        }

        // GET: api/Empleados
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Empleado>>> GetEmpleados()
        {
            return await _context.Empleados.ToListAsync();
        }

        // GET: api/Empleados/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Empleado>> GetEmpleado(int id)
        {
            var empleado = await _context.Empleados.FindAsync(id);

            if (empleado == null)
            {
                return NotFound(new { mensaje = "Empleado no encontrado" });
            }

            return empleado;
        }

        // GET: api/Empleados/cedula/1234567890
        [HttpGet("cedula/{cedula}")]
        public async Task<ActionResult<Empleado>> GetEmpleadoByCedula(string cedula)
        {
            var empleado = await _context.Empleados.FirstOrDefaultAsync(e => e.Cedula == cedula);

            if (empleado == null)
            {
                return NotFound(new { mensaje = "Empleado no encontrado" });
            }

            return empleado;
        }

        // POST: api/Empleados
        [HttpPost]
        public async Task<ActionResult<Empleado>> PostEmpleado(Empleado empleado)
        {
            // Verificar si ya existe un empleado con la misma cédula
            if (await _context.Empleados.AnyAsync(e => e.Cedula == empleado.Cedula))
            {
                return BadRequest(new { mensaje = "Ya existe un empleado con esta cédula" });
            }

            _context.Empleados.Add(empleado);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetEmpleado), new { id = empleado.Id }, empleado);
        }
    }
}
