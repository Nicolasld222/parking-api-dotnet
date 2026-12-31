# Parqueadero

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![C#](https://img.shields.io/badge/C%23-14-239120)
![SQLite](https://img.shields.io/badge/SQLite-EF_Core-003B57)
![xUnit](https://img.shields.io/badge/pruebas-xUnit-5E1F87)

Sistema web para administrar un parqueadero: registra ingresos, cobra salidas, controla los cupos y calcula el recaudo diario. Se distribuye como un solo ejecutable con su propia base de datos, sin instalar nada más.

![Pantalla principal: ingreso por placa, cupos y vehículos adentro](docs/captura.png)

## Funcionalidades

- Ingreso y salida de carros, motos y bicicletas.
- Control de cupos por tipo de vehículo.
- Cobro por hora o fracción, con minutos de gracia y tope por cada 24 horas.
- Tarifas y cupos configurables desde la página.
- Reporte diario de salidas y recaudo.

## Tecnologías

| Área | Tecnología |
|---|---|
| API | ASP.NET Core 10, Minimal API |
| Datos | Entity Framework Core, SQLite |
| Interfaz | HTML, CSS y JavaScript |
| Pruebas | xUnit, WebApplicationFactory |

## Arquitectura

```
src/
├── Parqueadero.Domain    Reglas de negocio, sin dependencias externas
└── Parqueadero.Api
    ├── Endpoints         Rutas HTTP y manejo de errores
    ├── Servicios         Casos de uso y contratos
    ├── Persistencia      Contexto de EF Core y migraciones
    └── wwwroot           Interfaz web
tests/
└── Parqueadero.Tests     Pruebas del dominio y de la API
```

### Decisiones técnicas

- **Ingresos simultáneos:** cada ingreso se valida y se guarda en una misma transacción, para que dos vehículos no ocupen el último cupo. Un índice único impide además dos tickets abiertos con la misma placa.
- **Tarifa por ticket:** cada ticket guarda la tarifa vigente al ingresar. Un cambio de precios no afecta a los vehículos que ya están adentro.
- **Fechas en UTC:** se guardan en UTC, y el reporte diario usa la hora local del equipo.
- **SQLite:** permite llevar la aplicación a otro equipo sin instalar un servidor de base de datos.

## Ejecución

Requiere el [SDK de .NET 10](https://dotnet.microsoft.com/download).

```
dotnet run --project src/Parqueadero.Api
```

La aplicación queda disponible en http://localhost:5090 y crea la base de datos en el primer inicio.

### Pruebas

```
dotnet test
```

### Versión portable

```
dotnet publish src/Parqueadero.Api -r win-x64 -o publicado/win-x64
```

Copia la carpeta `publicado/win-x64` al otro equipo, abre `Parqueadero.Api.exe` y entra a http://localhost:5090. No requiere .NET instalado. Los datos se guardan en la carpeta `datos`, junto al ejecutable.

## Configuración

Se define en `src/Parqueadero.Api/appsettings.json`:

| Clave | Uso |
|---|---|
| `Urls` | Dirección y puerto |
| `BaseDatos:Ruta` | Ubicación de la base de datos |
| `TarifasIniciales` | Tarifas y cupos con los que se crea la base de datos |

## API

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/api/cupos` | Cupos por tipo de vehículo |
| `GET` | `/api/tickets/activos` | Vehículos en el parqueadero |
| `POST` | `/api/tickets` | Registrar un ingreso |
| `GET` | `/api/tickets/{placa}` | Consultar el valor actual |
| `POST` | `/api/tickets/{placa}/salida` | Registrar la salida y el cobro |
| `GET` | `/api/tarifas` | Consultar tarifas |
| `PUT` | `/api/tarifas/{tipo}` | Modificar una tarifa |
| `GET` | `/api/reportes/diario?fecha=2026-01-15` | Recaudo de un día |
| `GET` | `/health` | Estado del servicio |

## Próximas mejoras

- [ ] Inicio de sesión con JWT y roles de administrador y cajero
- [ ] HTTPS y acceso desde otros equipos de la red

Mientras no haya autenticación, la aplicación solo acepta conexiones del mismo equipo.

## Autor

Desarrollado por [Nicolasld222](https://github.com/Nicolasld222).

© 2026 Nicolasld222. Todos los derechos reservados. El código se publica como muestra de portafolio; su uso, copia o distribución requiere autorización del autor.
