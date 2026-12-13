# 🎓 UniMatrícula — Sistema de Matrícula Universitaria (Entrega Final)

**Curso:** SC-601 Programación Avanzada · Universidad Fidélitas  
**Profesor:** Lenin Ortega Jiménez  
**Estudiante:** Mauricio Vásquez Loría  
**Identificación:** 305220648  
**Entregable:** Entrega Final — Proyecto Final (`ProyectoFinal_VasquezMauricio`)  

---

## 📋 Descripción del Proyecto

**UniMatrícula** es un sistema web integral de matrícula universitaria desarrollado con **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core (SQL Server / Code First)** y **ASP.NET Core Identity**. Gestiona estudiantes, docentes, carreras, cursos, periodos lectivos, matrículas y auditoría transaccional en tiempo real, diferenciando permisos y flujos para tres roles (**Estudiante**, **Docente** y **Administrador**) e integrando generación administrada de comprobantes oficiales PDF firmados con `SHA-256` y documentación interactiva OpenAPI / Swagger.

---

## 🚀 Tecnologías e Innovaciones Implementadas

* **Backend y Arquitectura:** ASP.NET Core MVC (.NET 10.0) + Minimal API REST (`/api/catalogo`)
* **Persistencia Relacional:** Entity Framework Core 10 (Code First + SQL Server LocalDB, **14 tablas**: 8 de dominio + 6 de Identity)
* **Seguridad:** ASP.NET Core Identity con tres roles (`Estudiante`, `Docente`, `Admin`), políticas (`SoloEstudiante`, `SoloDocente`, `SoloAdmin`) y protección Anti-Forgery
* **Interfaz Dinámica y Accesibilidad:** Razor Views, **3 Custom Widgets (`ViewComponents`)** (`EstadoPeriodo`, `IndicadoresKpi`, `Paginador`), Fetch AJAX sin recarga, diálogo modal nativo HTML5 `<dialog>` y tablas semánticas WCAG 2.1
* **Tecnologías Investigadas:**
  * **PDFsharp 6.2 + Criptografía SHA-256:** Emisión vectorial en memoria del Comprobante Oficial de Matrícula en PDF (`/Matricula/ComprobantePdf`) con sello único de verificación
  * **OpenAPI 3.1 + Swagger UI:** Documentación interactiva y pruebas en vivo en `/swagger` (`/openapi/v1.json`)
* **Calidad y Pruebas:** Suite automatizada de **12 pruebas de integración en `xUnit`** ([`ProyectoFinal_VasquezMauricio.Tests`](ProyectoFinal_VasquezMauricio.Tests)) con `WebApplicationFactory<Program>` y SQLite relacional en memoria

---

## 🗄️ Estructura de Base de Datos (8 Tablas de Dominio + 6 Identity)

Definida en [`ApplicationDbContext.cs`](ProyectoFinal_VasquezMauricio/Data/ApplicationDbContext.cs) y en [`BaseDatos/UniMatricula_BaseDatos.sql`](BaseDatos/UniMatricula_BaseDatos.sql):

1. **`Estudiantes`** (`ApplicationUser` extendiendo `IdentityUser`): Credenciales, nombre completo, cédula y relación con `Carrera`.
2. **`Carreras`**: Catálogo de programas universitarios con protección `DeleteBehavior.Restrict`.
3. **`Cursos`**: Código único, nombre, créditos, tipo (`Obligatorio` / `Electivo`), cupos y docente asignado.
4. **`Docentes`**: Directorio del profesorado vinculado por correo institucional al Portal Docente.
5. **`CarreraCursos`**: Tabla asociativa muchos-a-muchos (`N:M`) entre carreras y cursos.
6. **`PeriodosLectivos`**: Control académico de apertura, vigencia y cierre del ciclo activo (`III-2026`).
7. **`Matriculas`**: Tabla transaccional operativa con índice único compuesto `(EstudianteId, CursoId)`.
8. **`HistorialMatriculas`**: Bitácora transaccional auditable de cada *Inscripción*, *Retiro* y emisión de *Comprobante PDF*.

---

## 📄 Documentación Científica IEEE

* **Artículo Técnico IEEE (PDF):** [`Documentacion/Articulo_IEEE_ProyectoFinal_VasquezMauricio.pdf`](Documentacion/Articulo_IEEE_ProyectoFinal_VasquezMauricio.pdf)

---

## 🔑 Cuentas Semilla de Demostración (Carga Automática)

| Rol | Correo electrónico | Clave de acceso | Portal principal |
| :--- | :--- | :--- | :--- |
| **Estudiante** | `ana.mora@correo.com` | `Estu` seguido de `123*` | `/Estudiante`, `/Carreras`, `/Matricula`, `/Matricula/MisCursos` |
| **Docente** | `mvargas@uni.edu` | `Profe` seguido de `123*` | `/Docente` (cátedra y nómina estudiantil AJAX) |
| **Administrador** | `admin@unimatricula.com` | `Admin` seguido de `123*` | `/Admin`, `/Admin/Carreras`, `/Admin/Cursos`, `/Admin/Profesores` |
| **Swagger / OpenAPI** | *(Acceso interactivo)* | — | `/swagger` y `/openapi/v1.json` |

---

## ⚙️ Ejecución y Pruebas Automatizadas

```bash
# Ejecutar las 12 pruebas de integración (xUnit)
dotnet test

# Iniciar la aplicación web en http://localhost:5155
dotnet run --project ProyectoFinal_VasquezMauricio/ProyectoFinal_VasquezMauricio.csproj --launch-profile http
```
