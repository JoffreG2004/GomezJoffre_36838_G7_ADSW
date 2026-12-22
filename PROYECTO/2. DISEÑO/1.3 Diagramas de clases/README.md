# 36838_G7_ADSW

Diagramas de clases del SCA RBG, hechos a partir del código de [`SCA.RBG`](../../3.%20CODIGO/SCA.RBG/README.md). Cada diagrama tiene su archivo PlantUML (`.puml`) y su imagen (`.png`).

| Diagrama | Qué muestra |
| --- | --- |
| `01_diagrama_clases_general` | Vista completa de las 3 capas: pantallas, fachada, controles, observadores, servicios, los tres repositorios (ArrayList, Excel y SQL Server) y las entidades. |
| `02_capa_datos` | Las 13 entidades con sus atributos y relaciones, la interfaz `IRepositorio<T>` y sus tres implementaciones: `RepositorioMemoria`, `RepositorioExcel` y `RepositorioSqlServer`, que elige `ConexionDatos`. |
| `03_capa_logica` | `FachadaSCA`, los 11 controles con sus métodos (uno por caso de uso, con usuarios y roles separados, y la bitácora), los servicios del Bridge y las clases del Observer. |
| `04_capa_presentacion` | `PaginaBase`, las pantallas con sus acciones, el menú por permisos y el arranque con la clase `Credenciales`. |
| `05_patrones_fachada_observer_bridge` | Solo las clases que cumplen un rol en los patrones Fachada, Observer y Bridge. |

Diagramas relacionados: arquitectura en [1.1](../1.1%20Diseño%20de%20arquitectura), componentes en [1.4](../1.4%20Diagramas%20de%20Componentes) y entidad relación de la base de datos en [1.5](../1.5%20Diagramas%20ER).
