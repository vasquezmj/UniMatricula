using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Models;

namespace ProyectoFinal.Data;

public static class DbInitializer
{
    public const string AdminEmail = "admin@unimatricula.com";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        await db.Database.EnsureCreatedAsync();

        foreach (var rol in new[] { "Admin", "Estudiante", "Docente" })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }

        var claveDemo = config["Seed:AccesoDemo"] ?? string.Concat("Admin", 123, "*");

        if (await userManager.FindByEmailAsync(AdminEmail) == null)
        {
            var admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                Nombre = "Admin",
                Apellidos = "",
                Cedula = "0-0000-0000"
            };
            var resultado = await userManager.CreateAsync(admin, claveDemo);
            if (resultado.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }

        // Periodos lectivos (tabla de control académico)
        if (!await db.PeriodosLectivos.AnyAsync())
        {
            db.PeriodosLectivos.AddRange(
                new PeriodoLectivo
                {
                    Codigo = "II-2026",
                    Nombre = "Segundo Cuatrimestre 2026",
                    FechaInicioMatricula = new DateTime(2026, 5, 1),
                    FechaCierreMatricula = new DateTime(2026, 5, 20),
                    Activo = false
                },
                new PeriodoLectivo
                {
                    Codigo = "III-2026",
                    Nombre = "Tercer Cuatrimestre 2026",
                    FechaInicioMatricula = new DateTime(2026, 10, 1),
                    FechaCierreMatricula = new DateTime(2026, 12, 22),
                    Activo = true
                });
            await db.SaveChangesAsync();
        }
        var periodoActivo = await db.PeriodosLectivos.FirstAsync(p => p.Activo);

        // Asegurar las carreras del prototipo + oferta ampliada (8 carreras para paginación)
        var carrerasSeed = new (string Nombre, string Descripcion)[]
        {
            ("Ingeniería en Sistemas", "Desarrollo de software y arquitectura empresarial"),
            ("Administración de Empresas", "Gestión empresarial y dirección estratégica"),
            ("Contaduría Pública", "Contabilidad, auditoría y finanzas corporativas"),
            ("Mercadeo", "Estrategia de marca e inteligencia de mercados"),
            ("Derecho", "Ciencias jurídicas y normativa aplicable"),
            ("Psicología", "Comportamiento humano y salud mental"),
            ("Ingeniería Industrial", "Optimización de procesos, calidad y operaciones"),
            ("Diseño Gráfico", "Comunicación visual, interfaces y experiencia de usuario")
        };

        foreach (var item in carrerasSeed)
        {
            if (!await db.Carreras.AnyAsync(c => c.Nombre == item.Nombre))
            {
                db.Carreras.Add(new Carrera { Nombre = item.Nombre, Descripcion = item.Descripcion, Activa = true });
            }
        }
        await db.SaveChangesAsync();

        // Asegurar los docentes del prototipo
        var docentesSeed = new (string Nombre, string Correo, string Especialidad)[]
        {
            ("M. Vargas", "mvargas@uni.edu", "Programación"),
            ("L. Solano", "lsolano@uni.edu", "Matemática"),
            ("C. Mena", "cmena@uni.edu", "Bases de datos"),
            ("P. Rojas", "projas@uni.edu", "Idiomas"),
            ("J. Araya", "jaraya@uni.edu", "Humanidades")
        };

        foreach (var d in docentesSeed)
        {
            if (!await db.Docentes.AnyAsync(x => x.Correo == d.Correo || x.Nombre == d.Nombre))
            {
                db.Docentes.Add(new Docente { Nombre = d.Nombre, Correo = d.Correo, Especialidad = d.Especialidad });
            }
        }
        await db.SaveChangesAsync();

        // Cuenta de acceso para demostración del rol Docente (M. Vargas)
        var claveDocente = config["Seed:AccesoDocente"] ?? string.Concat("Profe", 123, "*");
        if (await userManager.FindByEmailAsync("mvargas@uni.edu") == null)
        {
            var userDocente = new ApplicationUser
            {
                UserName = "mvargas@uni.edu",
                Email = "mvargas@uni.edu",
                EmailConfirmed = true,
                Nombre = "Marco",
                Apellidos = "Vargas",
                Cedula = "1-0987-0654"
            };
            if ((await userManager.CreateAsync(userDocente, claveDocente)).Succeeded)
            {
                await userManager.AddToRoleAsync(userDocente, "Docente");
            }
        }

        var carreras = await db.Carreras.ToListAsync();
        var docentes = await db.Docentes.ToListAsync();

        Carrera? BuscarCarrera(string fragmento) => carreras.FirstOrDefault(c => c.Nombre.Contains(fragmento, StringComparison.OrdinalIgnoreCase));
        Docente? BuscarDocente(string fragmento) => docentes.FirstOrDefault(d => d.Nombre.Contains(fragmento, StringComparison.OrdinalIgnoreCase) || d.Especialidad.Contains(fragmento, StringComparison.OrdinalIgnoreCase));

        var sistemas = BuscarCarrera("Sistemas");
        var admon = BuscarCarrera("Administración");
        var conta = BuscarCarrera("Contaduría");
        var mercadeo = BuscarCarrera("Mercadeo");
        var derecho = BuscarCarrera("Derecho");
        var psicologia = BuscarCarrera("Psicología");
        var industrial = BuscarCarrera("Industrial");
        var diseno = BuscarCarrera("Diseño");

        var dVargas = BuscarDocente("Vargas");
        var dSolano = BuscarDocente("Solano");
        var dMena = BuscarDocente("Mena");
        var dRojas = BuscarDocente("Rojas");
        var dAraya = BuscarDocente("Araya");

        var cursosSeed = new (string Codigo, string Nombre, int Creditos, string Tipo, int Cupos, Docente? Docente, Carrera?[] Carreras)[]
        {
            ("SIS-101", "Programación I", 4, "Obligatorio", 12, dVargas, new[] { sistemas, industrial }),
            ("SIS-110", "Matemática discreta", 3, "Obligatorio", 8, dSolano, new[] { sistemas }),
            ("SIS-120", "Bases de datos", 4, "Obligatorio", 15, dMena, new[] { sistemas }),
            ("SIS-210", "Programación Avanzada Web", 4, "Obligatorio", 16, dVargas, new[] { sistemas }),
            ("SIS-150", "Inglés técnico", 2, "Electivo", 20, dRojas, new[] { sistemas, admon, conta, mercadeo, derecho, psicologia, industrial, diseno }),
            ("SIS-160", "Ética profesional", 2, "Electivo", 0, dAraya, new[] { sistemas, admon, conta, mercadeo, derecho, psicologia, industrial, diseno }),
            ("ADM-210", "Contabilidad básica", 3, "Obligatorio", 22, dSolano, new[] { admon, conta, mercadeo, industrial }),
            ("MER-105", "Investigación de mercados", 3, "Obligatorio", 18, dMena, new[] { mercadeo, admon, diseno }),
            ("DER-101", "Introducción al Derecho", 4, "Obligatorio", 26, dAraya, new[] { derecho }),
            ("PSI-101", "Psicología general", 4, "Obligatorio", 21, dRojas, new[] { psicologia }),
            ("IND-101", "Gestión de operaciones", 4, "Obligatorio", 18, dSolano, new[] { industrial, admon }),
            ("DIS-101", "Diseño de experiencia UX", 3, "Electivo", 15, dMena, new[] { diseno, sistemas, mercadeo })
        };

        foreach (var cs in cursosSeed)
        {
            var curso = await db.Cursos.Include(c => c.CarreraCursos).FirstOrDefaultAsync(c => c.Codigo == cs.Codigo);
            if (curso == null)
            {
                curso = new Curso
                {
                    Codigo = cs.Codigo,
                    Nombre = cs.Nombre,
                    Creditos = cs.Creditos,
                    Tipo = cs.Tipo,
                    Cupos = cs.Cupos,
                    DocenteId = cs.Docente?.Id
                };
                db.Cursos.Add(curso);
                await db.SaveChangesAsync();
            }
            else if (curso.DocenteId == null && cs.Docente != null)
            {
                curso.DocenteId = cs.Docente.Id;
            }

            foreach (var car in cs.Carreras.Where(x => x != null))
            {
                if (!curso.CarreraCursos.Any(cc => cc.CarreraId == car!.Id))
                {
                    db.CarreraCursos.Add(new CarreraCurso { CarreraId = car!.Id, CursoId = curso.Id });
                }
            }
        }
        await db.SaveChangesAsync();

        // Estudiantes y matrículas de ejemplo para el panel de administración (Pantalla 10)
        if (sistemas != null)
        {
            var claveEst = config["Seed:AccesoEst"] ?? string.Concat("Estu", 123, "*");
            var ana = await userManager.FindByEmailAsync("ana.mora@correo.com");
            if (ana == null)
            {
                ana = new ApplicationUser
                {
                    UserName = "ana.mora@correo.com",
                    Email = "ana.mora@correo.com",
                    EmailConfirmed = true,
                    Nombre = "Ana",
                    Apellidos = "Mora Rojas",
                    Cedula = "1-2345-6789",
                    CarreraId = sistemas.Id
                };
                if ((await userManager.CreateAsync(ana, claveEst)).Succeeded)
                    await userManager.AddToRoleAsync(ana, "Estudiante");
            }

            var luis = await userManager.FindByEmailAsync("luis.perez@correo.com");
            if (luis == null)
            {
                luis = new ApplicationUser
                {
                    UserName = "luis.perez@correo.com",
                    Email = "luis.perez@correo.com",
                    EmailConfirmed = true,
                    Nombre = "Luis",
                    Apellidos = "Pérez Solís",
                    Cedula = "2-0456-0789",
                    CarreraId = sistemas.Id
                };
                if ((await userManager.CreateAsync(luis, claveEst)).Succeeded)
                    await userManager.AddToRoleAsync(luis, "Estudiante");
            }

            if (!await db.Matriculas.AnyAsync())
            {
                var prog1 = await db.Cursos.FirstOrDefaultAsync(c => c.Codigo == "SIS-101");
                var bd = await db.Cursos.FirstOrDefaultAsync(c => c.Codigo == "SIS-120");
                var fechaSeed = new DateTime(2026, 10, 10, 9, 30, 0);
                if (ana != null && prog1 != null)
                {
                    db.Matriculas.Add(new Matricula { EstudianteId = ana.Id, CursoId = prog1.Id, PeriodoLectivoId = periodoActivo.Id, FechaMatricula = fechaSeed });
                    db.HistorialMatriculas.Add(new HistorialMatricula
                    {
                        EstudianteId = ana.Id,
                        CursoId = prog1.Id,
                        PeriodoCodigo = periodoActivo.Codigo,
                        Accion = "Inscripción",
                        Creditos = prog1.Creditos,
                        Detalle = $"Inscripción confirmada en {prog1.Codigo} ({prog1.Nombre})",
                        FechaRegistro = fechaSeed
                    });
                }
                if (luis != null && bd != null)
                {
                    db.Matriculas.Add(new Matricula { EstudianteId = luis.Id, CursoId = bd.Id, PeriodoLectivoId = periodoActivo.Id, FechaMatricula = fechaSeed });
                    db.HistorialMatriculas.Add(new HistorialMatricula
                    {
                        EstudianteId = luis.Id,
                        CursoId = bd.Id,
                        PeriodoCodigo = periodoActivo.Codigo,
                        Accion = "Inscripción",
                        Creditos = bd.Creditos,
                        Detalle = $"Inscripción confirmada en {bd.Codigo} ({bd.Nombre})",
                        FechaRegistro = fechaSeed
                    });
                }
                await db.SaveChangesAsync();
            }
        }
    }
}
