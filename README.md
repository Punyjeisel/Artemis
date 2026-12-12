# Artemis Banking Pro

Sistema bancario académico desarrollado como proyecto final de Desarrollo de Software en el ITLA. Combina una aplicación web MVC y una API REST en .NET 10 que comparten las reglas de negocio.

**[Abrir aplicación en Azure](https://artemisbankingpro-ftdnd9g4hxe5ame2.brazilsouth-01.azurewebsites.net) · [Ver los videos por rol](#videos-de-demostración)**

La aplicación abre en el inicio de sesión. Los videos muestran los flujos con datos ficticios y se pueden ver sin tener una cuenta.

## Videos de demostración

| Rol | Qué muestra |
| --- | --- |
| [Cliente](./artemis-cliente.mp4) | Transferencias entre cuentas propias y a terceros, saldos actualizados e historial de movimientos. |
| [Administrador](./artemis-administrador.mp4) | Panel de indicadores, filtros por rol y alta de un cliente con cuenta principal y saldo inicial. |
| [Cajero](./artemis-cajero.mp4) | Depósito y retiro en ventanilla, con confirmación de cada operación. |
| [Comercio](./artemis-comercio.mp4) | Un pago de prueba reflejado en la tarjeta del cliente y acreditado en la cuenta del comercio. |

<details>
<summary>▶ Ver demo: Cliente</summary>

https://github.com/user-attachments/assets/7573375d-dc85-46a1-a7d7-3917af8906a4

</details>

<details>
<summary>▶ Ver demo: Administrador</summary>

https://github.com/user-attachments/assets/7a3447f1-0f79-4700-aae2-1022594a1261

</details>

<details>
<summary>▶ Ver demo: Cajero</summary>

https://github.com/user-attachments/assets/c8f34c88-0cc3-43ec-bc3c-284a411d7b68

</details>

<details>
<summary>▶ Ver demo: Comercio</summary>

https://github.com/user-attachments/assets/3348a93e-dc3e-4b2d-9c19-99876ef10255

</details>

## Decisiones técnicas

- **Arquitectura Onion:** MVC y API comparten la capa de aplicación; CQRS con MediatR y validaciones con FluentValidation.
- **Identidad y permisos:** ASP.NET Core Identity, cookies para la interfaz web y JWT para la API, con acceso según el rol.
- **Consistencia de datos:** EF Core y SQL Server; importes de tipo decimal y operaciones transaccionales con reversión si falla un paso.
- **Pruebas y despliegue:** xUnit para reglas de negocio, integración con SQL Server y pruebas de navegador con Playwright. Despliegue en Azure con WebApp, API y una función programada.

## Explorar el repositorio

- [Código fuente](./src)
- [Pruebas](./tests)

La aplicación desplegada y los videos muestran la versión de demostración; no todos los flujos de esa versión están necesariamente en esta revisión pública del código.
