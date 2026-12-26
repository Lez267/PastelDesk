<p align="center"><img src="docs/icono.png" width="96" alt=""></p>
<h1 align="center">PastelDesk</h1>
<p align="center">Widgets, barra y fondos para el escritorio de Windows.</p>
<p align="center"><a href="../../releases/latest"><img src="docs/descargar.svg" alt="Descargar para Windows"></a></p>
<p align="center">
  <a href="../../releases"><img src="https://img.shields.io/github/v/release/Lez267/PastelDesk?label=versi%C3%B3n&color=1B3377" alt="Versión"></a>
  <a href="../../releases"><img src="https://img.shields.io/github/downloads/Lez267/PastelDesk/total?label=descargas&color=1B3377" alt="Descargas"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/Lez267/PastelDesk?label=licencia&color=1B3377" alt="Licencia"></a>
</p>
<p align="center"><a href="#funciones">Funciones</a> · <a href="#instalar">Instalar</a> · <a href="#compilar">Compilar</a> · <a href="#privacidad">Privacidad</a></p>

![Escritorio con PastelDesk](docs/capturas/escritorio.jpg)

| Modo oscuro | Otro color y fondo |
| --- | --- |
| ![Modo oscuro](docs/capturas/oscuro.jpg) | ![Tema verde](docs/capturas/lago.jpg) |

## Funciones

- **Widgets:** reloj, clima, estado de la PC, calendario, notas con recordatorio y música.
- **Barra flotante:** apps abiertas, apps en segundo plano, volumen, Wi-Fi, batería y notificaciones. Se esconde en juegos y pantalla completa.
- **Menú Inicio:** búsqueda de apps. Se puede abrir con la tecla Windows.
- **Fondos:** 9 diseños en cualquier color, para modo claro y oscuro, fijos o animados, hasta 4K.
- **Carpetas:** 6 diseños de icono que combinan con tu tema.
- **Personalizar:** colores, tamaños y el lugar de cada widget.

### Acomoda los widgets

Clic derecho en un widget o en la barra → **Acomodar widgets...** Al soltarlos quedan alineados.

![Acomodar widgets](docs/capturas/acomodar.jpg)

### Fondos

![Los 9 fondos](docs/capturas/fondos.jpg)

### Paneles y personalización

![Notas y ajustes rápidos](docs/capturas/paneles.jpg)

| Colores | Carpetas |
| --- | --- |
| ![Colores](docs/capturas/colores.jpg) | ![Carpetas](docs/capturas/carpetas.jpg) |

## Instalar

1. Descarga `PastelDesk-Instalador.exe` desde [Releases](../../releases/latest).
2. Ábrelo y presiona **Instalar**. No pide permisos de administrador.

<img src="docs/capturas/instalador.png" width="620" alt="Instalador en claro y oscuro">

El instalador no tiene firma digital, así que Windows puede mostrar el aviso "Windows protegió su PC".

**Requisitos:** Windows de 64 bits, versión 10 (1809) o posterior, y 300 MB libres. Solo se ha probado en Windows 11.

Para quitarlo: Configuración → Aplicaciones → PastelDesk → Desinstalar.

## Compilar

No hay que instalar nada: usa el compilador de C# que ya trae Windows.

```bat
compilar.bat
instalador\instalador.bat
```

El primero crea `PastelDesk.exe`; el segundo, `instalador\PastelDesk-Instalador.exe`.

| Carpeta | Contenido |
| --- | --- |
| `src` | Código del programa |
| `instalador` | Instalador y desinstalador |
| `docs` | Capturas e icono |

## Privacidad

PastelDesk no tiene cuentas, anuncios ni estadísticas de uso. Tus notas y ajustes se guardan en tu PC.

Solo se conecta a internet para el clima: si eliges una ciudad, envía a [Open-Meteo](https://open-meteo.com/) la búsqueda y las coordenadas.

## Limitaciones

- Si usas solo la barra de PastelDesk, la de Windows se oculta y regresa al cerrarlo. Windows no ofrece una forma oficial de hacerlo, así que una actualización podría afectarlo.
- Las apps abiertas como administrador no se pueden controlar desde el panel de segundo plano.
- Los recordatorios avisan solo con la PC encendida y PastelDesk abierto.

## Licencia y créditos

Copyright © 2026 [Lez267](https://github.com/Lez267). PastelDesk es software libre con licencia [GPL-3.0](LICENSE). Los servicios y marcas de otros están en [CREDITOS.md](CREDITOS.md).
