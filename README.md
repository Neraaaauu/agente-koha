# Cimabot - Agente Inteligente para la Biblioteca Central UABC

Prototipo funcional (MVP) de **Cimabot**, un agente conversacional para la Biblioteca Central de la Universidad Autónoma de Baja California (Campus Mexicali), desarrollado en el marco del trabajo terminal de maestría (MTAO, FCITEC - UABC).

El sistema permite a los estudiantes consultar material bibliográfico, existencias, estanterías físicas y reglamentos institucionales mediante lenguaje natural coloquial, interactuando de forma desacoplada con la API REST del sistema de gestión bibliotecaria **KOHA**.

---

## Características Principales

* **Inferencia Local en CPU (Sin Costos de Nube):** Utiliza un Small Language Model (**Qwen 2.5 0.5B Instruct**) cuantizado a 4 bits (**GGUF Q4_K_M, 397 MB**) mediante LLamaSharp con ejecución stateless (`StatelessExecutor`) para evitar saturación de contexto entre consultas consecutivas. Opera on-premise en CPU con un consumo menor a **380 MB de memoria RAM**, sin depender de APIs externas.
* **Fine-Tuning Especializado:** Ajustado con **LoRA** ($r=32, \alpha=64$) a lo largo de 1,200 pasos sobre un dataset supervisado de **10,000 pares conversacionales** en formato ChatML adaptados a materias de la UABC y jerga estudiantil cimarrona.
* **Preprocesamiento y Control de Precisión:** Normalización de siglas (*IA, BD, POO, SO*), filtrado de muletillas coloquiales, algoritmos de *stem matching* en español y supresión de falsos positivos en el catálogo.
* **Interfaz Web (SPA):** Diseño institucional UABC enfocado en el usuario, con tipografía legible (`18px` base), columna única centrada, envío de fichas bibliográficas por correo y desplazamiento automático al inicio de cada respuesta.

---

## Cambios Recientes

* **Nombre oficial:** Unificación de marca a **Cimabot** en `appsettings.json`, `AgentService.cs` y la interfaz web.
* **Corrección de contexto lleno:** Migración de `InteractiveExecutor` a `StatelessExecutor` en `LocalLlmService.cs` para eliminar el error `ContextOverflowException` tras varias consultas seguidas.
* **Rediseño de interfaz:** Eliminación de paneles técnicos y métricas internas en `wwwroot/index.html` para dejar una experiencia centrada en la consulta bibliográfica, con escala de lectura cómoda, ejemplos rápidos funcionales y scroll al inicio de cada respuesta.
* **Envío de fichas por correo:** Se agregó el botón **"Enviar al correo"** en cada resultado junto con `Services/EmailService.cs` y el endpoint `POST /api/books/send-email` para enviar la portada y ficha completa por SMTP (con respaldo `mailto:` si no hay credenciales configuradas).

---

## Limitaciones Actuales

* **Catálogo de muestra (`UseMock=true`):** Al no contar todavía con las credenciales OAuth 2.0 de producción de KOHA, las búsquedas responden sobre un catálogo simulado de 750 registros (`catalog_mock.json`) y no contra el inventario en tiempo real de la biblioteca.
* **Sin descarga ni lectura de libros completos:** El sistema únicamente muestra fichas bibliográficas de referencia (título, autor, clasificación, ubicación física y disponibilidad en sala); no almacena ni distribuye archivos PDF/EPUB de las obras.
* **Sin desglose de contenido ni tesis digitales:** Los registros actuales no incluyen tablas de contenido completas ni búsqueda en repositorios de tesis digitales, ya que estas capacidades dependen de los metadatos y enlaces que exponga el servidor real de KOHA y los repositorios institucionales.
* **Envío de correo dependiente de configuración SMTP:** Para que el servidor envíe correos automáticamente es necesario definir `EmailSettings:SenderEmail` y `EmailSettings:SenderPassword` en un archivo local (`appsettings.Production.json`) o mediante variables de entorno; de lo contrario, la interfaz abre el cliente de correo del usuario (`mailto:`).

---

## Descarga del Modelo Entrenado (GGUF)

Debido al límite de tamaño de archivos de GitHub (100 MB), los pesos cuantizados del modelo (~397 MB) se encuentran en Google Drive:

* **[Descargar qwen_entrenado_koha.gguf desde Google Drive](https://drive.google.com/file/d/12S3ppYByCx_Gpxml4yGP-B8VU0RwXh_C/view?usp=sharing)**

Una vez descargado, colócalo en la carpeta `Models/` del proyecto:
```bash
mkdir -p Models
# Colocar qwen_entrenado_koha.gguf dentro de Models/
```

---

## Estructura del Proyecto

```text
koha_agent_mvp/
├── Models/                 # Entidades del dominio y directorio para qwen_entrenado_koha.gguf
├── Services/
│   ├── AgentService.cs     # Orquestador del agente, reglas de negocio y formateo
│   ├── LocalLlmService.cs  # Inferencia local en CPU con LLamaSharp
│   ├── IKohaService.cs     # Interfaz abstracta del catálogo
│   ├── KohaMockService.cs  # Sandbox RFC con acervo representativo de Mexicali (750 libros)
│   └── KohaApiClient.cs    # Cliente oficial Koha REST API v1 (OAuth 2.0)
├── training/               # Cuadernos de Colab, generadores y datasets ChatML (10,000 muestras)
├── wwwroot/                # Interfaz web del chat (SPA) y diapositivas interactivas
├── catalog_mock.json       # Acervo representativo con 750 registros MARC21
├── Dockerfile              # Construcción multi-etapa en .NET 10
├── docker-compose.yml      # Definición del servicio y túnel de pruebas
├── MANUAL_INSTALACION_SERVIDOR.md  # Guía para administradores de sistemas
└── Program.cs              # Punto de entrada y Minimal APIs de ASP.NET Core
```

---

## Despliegue Rápido en Servidor

Para detalles completos sobre instalación en servidores institucionales y actualización continua, consultar el [Manual de Instalación en Servidor](MANUAL_INSTALACION_SERVIDOR.md).

### 1. Requisitos
* Docker y Docker Compose
* Git

### 2. Arranque con Docker
```bash
# 1. Clonar el repositorio
git clone https://github.com/Neraaaauu/agente-koha.git
cd agente-koha

# 2. Descargar el modelo y colocarlo en Models/
# Enlace: https://drive.google.com/file/d/12S3ppYByCx_Gpxml4yGP-B8VU0RwXh_C/view?usp=sharing
mkdir -p Models
# Mover qwen_entrenado_koha.gguf a Models/

# 3. Construir y levantar contenedor
docker compose up -d --build
```

El servicio estará disponible en `http://localhost:5000` (o en la IP del servidor).

### 3. Actualización de Versiones
Para aplicar cambios futuros publicados en el repositorio:
```bash
git pull origin main
docker compose up -d --build
```

---

## Ejecución Local en Desarrollo (Windows / Linux)

Requisitos: **.NET 10 SDK**.

```bash
# Restaurar y compilar
dotnet build

# Ejecutar
dotnet run
```
Abrir el navegador en `http://localhost:5000` para el chat interactivo, o `http://localhost:5000/presentacion.html` para la presentación del proyecto.
