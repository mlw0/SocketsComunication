# SocketsCommunication

Aplicación de comunicación en tiempo real mediante sockets TCP en .NET 8. Incluye chat bidireccional y un juego de **Tres en Raya** entre dos participantes conectados en red.

El proyecto tiene dos variantes:

| Proyecto | Plataforma | Descripción |
|---|---|---|
| `Soc_Comunicaciones/SocketCommunication` | Windows (WinForms) | Interfaz gráfica — actúa como servidor o cliente |
| `SocketCommunicationConsole` | Multiplataforma (consola) | Cliente de consola pensado para Linux/Ubuntu |

---

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10/11 para el proyecto WinForms
- Linux/macOS (o cualquier SO) para el cliente de consola

---

## Estructura del proyecto

```
SocketApp/
├── Soc_Comunicaciones/
│   └── SocketCommunication/          # App WinForms (servidor + cliente gráfico)
│       ├── Common/                   # Protocolo de mensajes y handler de sockets
│       ├── Server/                   # Lógica del servidor TCP
│       └── UI/                       # Formularios: inicio, servidor, cliente
└── SocketCommunicationConsole/       # Cliente de consola multiplataforma
    ├── Client/                       # ConsoleClient
    └── Common/                       # Protocolo compartido
```

---

## Compilar

### Proyecto WinForms (Windows)

```bash
cd Soc_Comunicaciones/SocketCommunication
dotnet build -c Release
```

### Cliente de consola

```bash
cd SocketCommunicationConsole
dotnet build -c Release
```

---

## Ejecutar

### 1. Iniciar el servidor (WinForms — Windows)

```bash
cd Soc_Comunicaciones/SocketCommunication
dotnet run
```

Al abrirse la ventana:
1. Escribe el **puerto** (por defecto `5000`).
2. Haz clic en **SERVIDOR**.
3. La ventana del servidor queda esperando conexiones.

### 2. Conectar un cliente gráfico (WinForms — Windows)

En otra instancia de la app (o en otra máquina Windows):
1. Escribe el **host** del servidor (p. ej. `192.168.1.10` o `localhost`).
2. Escribe el mismo **puerto**.
3. Haz clic en **CLIENTE**.

### 3. Conectar el cliente de consola (Linux / Ubuntu)

**Sin publicar (modo desarrollo):**

```bash
cd SocketCommunicationConsole
dotnet run -- <host> <puerto>
# Ejemplo:
dotnet run -- 192.168.1.10 5000
```

Si no se pasan argumentos, la app solicita host y puerto interactivamente.

**Publicado como binario autocontenido para Linux x64:**

```bash
cd SocketCommunicationConsole
dotnet publish -c Release -r linux-x64 --self-contained true -o publish/linux
```

Luego en la máquina Linux:

```bash
chmod +x publish/linux/SocketCommunicationConsole
./publish/linux/SocketCommunicationConsole <host> <puerto>
```

---

## Funcionamiento

### Chat

- Escribe en el cuadro de texto inferior y presiona **Enter** o **Enviar**.
- Los mensajes aparecen en el panel de chat con timestamp.

### Tres en Raya

- El **Servidor** juega como `X` y mueve primero.
- El **Cliente** juega como `O`.
- Haz clic en una celda del tablero (WinForms) o escribe `fila,col` en la consola (ej. `1,2`).
- Usa el botón **Reiniciar Juego** o el comando `/reset` para empezar una partida nueva.
- El marcador (victorias / derrotas / empates) se mantiene durante la sesión.

### Comandos del cliente de consola

| Comando | Acción |
|---|---|
| `fila,col` | Realizar un movimiento (ej. `0,2`) |
| `/reset` | Reiniciar la partida |
| `salir` | Desconectar y cerrar la app |
| cualquier otro texto | Enviar mensaje de chat |

---

## Protocolo

Los mensajes se serializan como JSON y se envían con un prefijo de 4 bytes (little-endian) que indica la longitud del payload:

```
[4 bytes longitud][N bytes JSON]
```

Tipos de mensaje (`MessageType`):

| Tipo | Uso |
|---|---|
| `Text` | Mensaje de chat |
| `GameMove` | Movimiento en el tablero (`"fila,col"`) |
| `GameReset` | Reinicio de partida |
| `Status` | Estado de conexión |

---

## Tecnologías

- **C# / .NET 8**
- **System.Net.Sockets** — comunicación TCP asíncrona
- **Windows Forms** — interfaz gráfica
- **System.Text.Json** — serialización de mensajes
