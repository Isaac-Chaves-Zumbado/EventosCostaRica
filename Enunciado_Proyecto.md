**Universidad Fidélitas**

**Ingeniería en Sistemas de Computación**

**Proyecto Final**

**Curso:** Programación Avanzada

**Prof:** Richard Arce Vargas

**Código curso:** SC-701

## Especificación

Proyecto programado grupal a desarrollar para su entrega y exposición en Semana 14/15.
Los grupos deben estar conformados por un mínimo de 3 estudiantes y un máximo de 4.
Los problemas entre compañeros del grupo deben solucionarse a lo interno de cada grupo.

## Código Fuente

El código debe entregarlo durante la primera hora de clase en la semana 14, después de esto no se recibirán proyectos, y perderá la calificación de esta evaluación. Bajo ninguna condición existen prórrogas.

Un sólo integrante por grupo subirá al campus virtual un único archivo .zip con su proyecto exportado de .NET.

Dentro de ese archivo Zip, agregue un archivo de texto con el nombre readme.txt (puede ser un readme.md) donde indique:

1. Integrantes finales del grupo. A los que se les asignará la nota del proyecto
2. Enlace del repositorio si lo subió en GitHub o en algún otro.
3. Especificación básica del proyecto:
   1. Arquitectura del proyecto (tipos de proyectos que utilizo y contiene el programa)
   2. Libraries o paquetes de nuget utilizados
   3. Principios de SOLID y patrones de diseño utilizados
4. &nbsp;

| Nota Final de Proyecto |
| :---: |
| **El proyecto será calificado según la rúbrica que se presenta en el programa del curso.** |

Consideraciones generales:

- EL primer avance del proyecto será para semana#9, deben llevar sus avances y dudas sobre el proyecto.
- Agregar al profesor al github al correo Richard.arce.vargas@gmail.com
- Se debe realizar las validaciones que se consideren necesarias como no repetir IDS.
- Debe utilizar de forma adecuada los tipos de variables, métodos o de arreglos según cada necesidad.
- Debe escribir el código respetando las convenciones de ***naming***, ***coding*** y de ***style*** para nombres de clases, atributos, métodos y con una correcta indentación.
- Debe contar con un menú que permita la selección de las opciones que vayan a ser presentadas, en el caso de los reportes, presenta un submenú.

## Enunciado

### Desarrollo de un sistema para compra de entradas de eventos “**Eventos Costa Rica**”

Una empresa dedicada a la creación de eventos a nivel de costa rica necesita crear un sistema en el cual pueda publicar sus eventos y vender entradas al público. El sistema contará con 2 tipos de usuario, los administradores que podrán administrar los eventos creados y los usuarios dentro del aplicativo, y los clientes quienes podrán ver los eventos y comprar las entradas. A continuación, se detalla los diferentes módulos que debe tener el sistema

#### Log In

Permite ingresar a los usuarios

#### Administración de usuarios

Usuarios con el rol administrador podrán ingresar a esta pantalla, en ella se permitirá crear, actualizar, borrar y mostrar los usuarios

#### Administración de eventos

Usuarios con el rol administrador podrán ingresar a esta pantalla, en ella se permitirá crear, actualizar, borrar y mostrar los eventos.

#### Página de inicio

Usuarios con el rol administrador y cliente podrán ingresar a esta pantalla, se mostrará una lista de los próximos eventos

#### Pantalla de Detalle de Evento

Si un usuario da click en un próximo evento deberá mostrar la información importante del evento, fecha del evento, lugar, banner y si esta o no vendido. En caso de que no este vendido los usuarios podrán avanzar a la pantalla de compra de boletos y mostrar los asientos disponibles. Los eventos serán para aproximadamente 100 personas por lo cual, se deberá buscar una distribución de asientos, por ejemplo 10 filas de 10 asientos

#### Compra de boletos

En esta pantalla los usuarios podrán escoger asientos y comprarlos (No se hará la parte del pago)

#### Ver mis boletos

Los usuarios con rol administrador y cliente podrán ver los asientos que han comprado, Nombre del evento, fecha y asientos.

## Presentación y demostración

La presentación y demostración debe realizarse en semana 14, según la asignación del profesor, deben presentarse en ambas semanas o de lo contrario no se aceptará la exposición.

Deberá durar 15-20 minutos en total. La exposición se hará según la asignación realizada en semana 13 en conjunto con el profesor.

Los estudiantes deberán presentar en forma oral, sin hacer uso de presentación:

1. Introducción:
   1. Presentar a todos los integrantes del grupo
   2. Presentar la temática del proyecto
2. Demostración del proyecto:
   1. Deberán presentar la demostración de la funcionalidad de cada uno de los elementos solicitados en el proyecto. El profesor puede solicitar realizar alguna funcionalidad específica con el fin de validar la completitud de los requerimientos antes diversos datos de entrada.
3. Retos y lecciones
   1. Comparta con la clase los retos y lecciones de realizar la visión de las funcionalidades de su proyecto en cuanto a decisiones de diseño, discusiones de implementación y apartado de seguridad, etc.

## Adicionales

- No se solicita trabajo escrito.
- Si tiene un problema con un compañero de grupo, comuníquemelo lo antes posible.
- La asistencia al día de la exposición es obligatoria. No se puede reponer la exposición, solo se puede justificar la ausencia.
- El estudiante deberá mostrar dominio completo de la aplicación desarrollada.
- No puede retirarse de la clase hasta que expongan todos los grupos.
- Debe respetar los temas desarrollados en las lecciones.
- Si se comprueba la intervención de personas ajenas al grupo en la programación del proyecto, éste será anulado y será causa para la pérdida del curso. Se aplicará la misma sanción en caso de que se compruebe que existe copia parcial o total de códigos de Internet.
