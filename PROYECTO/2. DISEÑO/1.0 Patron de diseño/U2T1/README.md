# U2T1 - CRUD Estudiante en arquitectura de tres capas

Grupo 7, NRC 36838, Análisis y Diseño de Software.
Integrantes: Joffre Gómez, Luciana Bolaños, Daniela Flores.

## Propósito

Diseñar e implementar un CRUD base de estudiantes en Java, orientado a objetos, separando la capa de Presentación, la capa de Lógica de negocio, la capa de Datos y el modelo del estudiante. El CRUD permite registrar, consultar, actualizar y eliminar estudiantes con los campos `ID`, `Nombre` y `Edad`.

## Validaciones

| Campo | Regla |
| --- | --- |
| ID | Texto obligatorio de 1 a 10 letras o números, sin espacios ni símbolos (ejemplo: `L00001345`). Se guarda en mayúsculas y no se puede repetir. |
| Nombre | Obligatorio, solo letras y espacios. |
| Edad | Número entero entre 1 y 120. |
| Eliminar | Solo se elimina a estudiantes mayores de 18 años. |

## Estructura

```text
U2T1/
├── modelo/          Estudiante.java
├── datos/           RepositorioEstudiante.java
├── logica/          ControlEstudiante.java
├── presentacion/    CRUDEstudiantesGUI.java, PruebaCrudEstudiantes.java
├── diagrama_tres_capas_crud_estudiante.puml
└── diagrama_tres_capas_crud_estudiante.png
```

Cada carpeta tiene el archivo `.java` y su `.class` ya compilado.

## Productos verificables

| Producto | Estado | Evidencia |
| --- | --- | --- |
| Proyecto base organizado en tres capas | Cumplido | Carpetas `presentacion`, `logica`, `datos` y `modelo`. |
| Diagrama de arquitectura | Cumplido | `diagrama_tres_capas_crud_estudiante.puml` y su imagen `.png`. |
| Tabla de responsabilidades por capa | Cumplido | Sección "Responsabilidades por capa". |
| Matriz de trazabilidad | Cumplido | Sección "Matriz de trazabilidad". |
| Pruebas de registro, consulta, actualización y eliminación | Cumplido | Clase `presentacion.PruebaCrudEstudiantes` (consola) y formulario `CRUDEstudiantesGUI`. |

## Responsabilidades por capa

| Capa | Paquete | Responsabilidad | Clases |
| --- | --- | --- | --- |
| Presentación | `U2T1.presentacion` | Captura los datos del usuario, llama a la lógica y muestra los resultados. No accede a la capa de datos. | `CRUDEstudiantesGUI`, `PruebaCrudEstudiantes` |
| Lógica de negocio | `U2T1.logica` | Valida los datos, aplica la regla académica y coordina las operaciones del CRUD. | `ControlEstudiante` |
| Datos | `U2T1.datos` | Guarda y maneja la lista de estudiantes en memoria, sin reglas de negocio. | `RepositorioEstudiante` |
| Modelo | `U2T1.modelo` | Representa la entidad Estudiante con ID, Nombre y Edad. | `Estudiante` |

## Matriz de trazabilidad

Relaciona cada requisito funcional del CRUD con el caso de uso, la operación y los componentes implementados.

| Código | Requisito funcional | Caso de uso | Operación CRUD | Componentes implementados | Evidencia de prueba |
| --- | --- | --- | --- | --- | --- |
| RF-01 | El sistema debe permitir registrar un nuevo estudiante con ID, Nombre y Edad. | Agregar estudiante | Create | `CRUDEstudiantesGUI.onAgregar`, `ControlEstudiante.agregarEstudiante`, `RepositorioEstudiante.guardar`, `Estudiante` | `PruebaCrudEstudiantes`: bloque "RF-01 Registrar" |
| RF-02 | El sistema debe permitir actualizar los datos de un estudiante existente usando ID, Nombre y Edad. | Actualizar estudiante | Update | `CRUDEstudiantesGUI.onActualizar`, `ControlEstudiante.actualizarEstudiante`, `RepositorioEstudiante.actualizar` | `PruebaCrudEstudiantes`: bloque "RF-02 Actualizar" |
| RF-03 | El sistema debe permitir eliminar un estudiante cuando cumpla la regla académica (mayor de 18 años). | Eliminar estudiante | Delete | `CRUDEstudiantesGUI.onEliminar`, `ControlEstudiante.eliminarEstudiante`, `RepositorioEstudiante.eliminar` | `PruebaCrudEstudiantes`: bloque "RF-03 Eliminar" |
| RF-04 | El sistema debe permitir mostrar todos los estudiantes registrados con ID, Nombre y Edad. | Mostrar estudiantes | Read/List | `CRUDEstudiantesGUI.actualizarLista`, `ControlEstudiante.listarTodos`, `RepositorioEstudiante.listarTodos` | `PruebaCrudEstudiantes`: bloque "RF-04 Consultar" |
| RF-05 | El sistema debe validar los datos obligatorios antes de guardar o actualizar. | Validar datos del estudiante | Validación | `ControlEstudiante.validarDatos`, `ControlEstudiante.agregarEstudiante`, `ControlEstudiante.actualizarEstudiante` | `PruebaCrudEstudiantes`: bloque "RF-05 Validar" |

## Diagrama

El diagrama está en `diagrama_tres_capas_crud_estudiante.puml`.

![Diagrama de tres capas del CRUD Estudiante](diagrama_tres_capas_crud_estudiante.png)

*Figura 1. Arquitectura de tres capas del CRUD Estudiante, generada con PlantUML.*

Resumen del flujo:

```text
Presentacion -> Logica de negocio -> Datos -> Modelo
CRUDEstudiantesGUI -> ControlEstudiante -> RepositorioEstudiante -> Estudiante
```

## Criterios de aceptación

| Criterio | Cumplimiento |
| --- | --- |
| La capa de presentación no accede directamente a la capa de datos. | Cumplido. `CRUDEstudiantesGUI` solo usa `ControlEstudiante`. |
| Las validaciones del estudiante están en la lógica de negocio. | Cumplido. `validarDatos` está en `ControlEstudiante`. |
| Las operaciones del CRUD están vinculadas a requisitos. | Cumplido. Ver matriz RF-01 a RF-05. |
| El proyecto es comprensible, ejecutable y documentado. | Cumplido. README, PlantUML, prueba por consola y formulario. |

## Cómo ejecutar

Desde PowerShell, ubicarse en la carpeta padre de `U2T1`:

```powershell
cd "D:\6TO SEMESTRE\ANALISIS Y DISEÑO\GomezJoffre_36838_G7_ADSW\PROYECTO\2. DISEÑO\1.0 Patron de diseño"
```

Compilar:

```powershell
javac (Get-ChildItem "U2T1" -Recurse -Filter *.java | Select-Object -ExpandProperty FullName)
```

Ejecutar la prueba por consola:

```powershell
java U2T1.presentacion.PruebaCrudEstudiantes
```

Ejecutar el formulario:

```powershell
java U2T1.presentacion.CRUDEstudiantesGUI
```

## Evidencia de consola

```text
=== RF-01 Registrar ===
Agregado exitosamente: Ana Torres
Agregado exitosamente: Luis Perez

=== RF-05 Validar ===
Error: El ID es obligatorio y debe tener de 1 a 10 letras o numeros, sin espacios ni simbolos (ejemplo: L00001345).
Error: El ID es obligatorio y debe tener de 1 a 10 letras o numeros, sin espacios ni simbolos (ejemplo: L00001345).
Error: El Nombre es obligatorio y solo puede tener letras y espacios.
Error: La Edad debe estar entre 1 y 120.
Error: Ya existe un estudiante con el ID L00000001.

=== RF-04 Consultar ===
Estudiante [ID=L00000001, Nombre=Ana Torres, Edad=20]
Estudiante [ID=L00000002, Nombre=Luis Perez, Edad=17]

=== RF-02 Actualizar ===
Actualizado exitosamente: ID L00000001
Error: No existe un estudiante con el ID L00000009.

=== RF-03 Eliminar ===
Error: Regla academica, no se puede eliminar a 'Luis Perez' porque es menor de 18 anios (Edad: 17).
Eliminado exitosamente: Ana Torres Actualizada (ID L00000001)

=== Lista final ===
Estudiante [ID=L00000002, Nombre=Luis Perez, Edad=17]
```
