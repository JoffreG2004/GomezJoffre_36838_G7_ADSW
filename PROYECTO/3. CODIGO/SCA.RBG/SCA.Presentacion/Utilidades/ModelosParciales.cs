using SCA.Logica.Controles;

namespace SCA.Presentacion.Utilidades;

// Datos que reciben las partes de formulario que se repiten en varias pantallas (Pages/Shared).
// Manejador es la acción del formulario; Actual, los valores que se muestran al abrirlo.
public record FormPersona(PaginaBase Pagina, string Manejador, DatosPersona Actual);
public record FormObra(PaginaBase Pagina, string Manejador, DatosObra Actual);

/// <summary>Un horario del formulario de obra. Indice es su posición en la lista d.Horarios.</summary>
public record FormHorario(string Indice, DatosHorario Horario, string Operacion);
