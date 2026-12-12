# Hotel Casa Malecón · Sistema de reservas

Aplicación de escritorio en C# (Windows Forms, .NET 9) con SQL Server para gestionar las reservas de un hotel: habitaciones, spa, salón de eventos y traslados.

## Cómo ponerlo a correr

Requisitos: Windows, Visual Studio 2022 (17.12 o posterior) con el SDK de .NET 9 y SQL Server (Express sirve).

1. Abre `BaseDatos/HotelCasaMalecon.sql` en SQL Server Management Studio y ejecútalo. Crea la base `HotelCasaMalecon` desde cero, con datos de prueba.
2. Si tu instancia no se llama `.\SQLEXPRESS`, cambia el servidor en `ProyectoReservashotel/appsettings.json`.
3. Abre `ProyectoReservashotel.sln` en Visual Studio y ejecuta el proyecto `ProyectoReservashotel`.

Cuentas de prueba:

- Administrador: usuario `casamalecon` (o `casamalecon@casamalecon.com`), contraseña `Marcelo123`
- Cliente: `laura.pena@gmail.com`, contraseña `Cliente123*`
- Cliente: `rafa.almonte@hotmail.com`, contraseña `Cliente123*`

## Correo

En `appsettings.json`, sección `Correo`, pon `"Habilitado": true` y tus datos SMTP. Con Gmail hace falta la verificación en dos pasos y una contraseña de aplicación. Mientras esté apagado, las reservas funcionan igual y la pantalla avisa que no se envió el correo.

## Estructura

| Proyecto | Capa | Qué contiene |
|---|---|---|
| `Hotel.Entidades` | Entidades | `Usuario`, `Servicio`, `Reserva`, la sesión activa (Singleton) y formatos |
| `Hotel.Datos` | Datos | Repositorios por entidad, `RepositorioFactory`, conexión y lectura de configuración. Solo llama procedimientos almacenados con `SqlParameter` |
| `Hotel.Negocio` | Negocio | Reglas: permisos por rol, validaciones, hash de contraseñas (SHA-256 con sal), cálculo de fin de reserva, notificaciones por correo |
| `ProyectoReservashotel` | Presentación | Formularios. No tiene SQL ni conexiones |

Patrones usados: Repository (`IReservaRepository`, `IServicioRepository`, `IUsuarioRepository`), Factory (`RepositorioFactory`, `NotificadorFactory`) y Singleton (`Sesion`, `Configuracion`).

La disponibilidad se valida dos veces: en negocio (fechas pasadas, servicio activo, permisos) y dentro de `sp_RegistrarReserva` / `sp_ModificarReserva` con bloqueo `UPDLOCK, HOLDLOCK`, para que dos personas no puedan tomar el mismo horario al mismo tiempo.

Cada servicio es un recurso único: la habitación 104, la cabina del spa, el salón. Dos reservas del mismo servicio no pueden solaparse. La duración de las habitaciones es de 1440 minutos (una noche), con entrada sugerida a las 3:00 p. m.
