# QueueWorker

Este proyecto es un servicio de procesamiento de colas desarrollado en .NET 8.0. Permite consumir mensajes de una cola y realizar operaciones sobre productos, siguiendo una arquitectura limpia basada en capas.

## Estructura del proyecto

- **QueueWorker.Worker**: Servicio principal que consume la cola y ejecuta la lógica de negocio.
- **QueueWorker.Infrastructure**: Implementaciones concretas, servicios y configuración.
- **Shared.Contracts**: Contratos compartidos y modelos de mensajes entre servicios.

## Características

- Consumo de mensajes desde una cola (ej. Azure Service Bus)
- Procesamiento y actualización de productos
- Configuración por entorno (`appsettings.json` y `appsettings.Development.json`)
- Arquitectura desacoplada y extensible

## Requisitos

- .NET 8.0 SDK
- Git

## Instalación

1. Clona el repositorio:
   ```powershell
   git clone <url-del-repositorio>
   ```
2. Restaura los paquetes:
   ```powershell
   dotnet restore
   ```
3. Ejecuta el worker:
   ```powershell
   dotnet run --project QueueWorker.Worker
   ```

## Uso

- El servicio se conecta a la cola configurada y procesa los mensajes recibidos.
- La lógica de procesamiento se encuentra en `ProductsQueueWorker.cs`.
