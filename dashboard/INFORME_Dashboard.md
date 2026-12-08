# Dashboard Power BI – Análisis de Opiniones de Clientes

Archivo: `Dashboard_OpinionesClientes.pbix`. El reporte completo está exportado en `Dashboard_OpinionesClientes.pdf` y las capturas de las 6 páginas están en `capturas/`. La versión anterior quedó como `Dashboard_OpinionesClientes_backup.pbix`.

## Conexión

- Servidor `CESAR-DIAZ`, base de datos `OpinionesClientesDW`.
- Autenticación de Windows en modo Importar.
- Power BI pidió aceptar una conexión sin cifrar y se aceptó. Es el mismo caso que "confiar en el certificado".
- Tablas importadas: DimCanal, DimClasificacion, DimCliente, DimEvento, DimPalabraClave, DimProducto, DimTiempo, FactOpinion y FactOpinionPalabra.
- No se importaron las tablas `Staging.*` ni la función `fn_GetDateKey`.

## Nombres reales de tablas y columnas usados

| Tabla | Columnas |
|---|---|
| DimTiempo | TiempoKey, Fecha, Anio, Semestre, Trimestre, Mes, NombreMes, AnioMes, SemanaAnio, Dia, DiaSemana, NombreDia, EsFinDeSemana, AnioTrimestre (creada en Power Query) |
| DimProducto | ProductoKey, IdProductoOrigen, Nombre, Categoria, EsInferido |
| DimCliente | ClienteKey, IdClienteOrigen, Nombre, Email, Pais, RangoEdad, TipoCliente, EsInferido |
| DimCanal | CanalKey, Canal, Plataforma, TipoOrigen |
| DimClasificacion | ClasificacionKey, Nombre, ValorSentimiento |
| DimEvento | EventoKey, Nombre, TipoEvento, FechaInicio, FechaFin |
| DimPalabraClave | PalabraKey, Palabra |
| FactOpinion | OpinionKey, TiempoKey, ProductoKey, ClienteKey, CanalKey, ClasificacionKey, EventoKey, IdOpinionOrigen, Comentario, Cantidad, Puntaje, EsSatisfecho, FechaCarga |
| FactOpinionPalabra | OpinionKey, PalabraKey, Frecuencia |

## Modelo

- **Relaciones 1:* de una sola dirección:**
  - Cada dimensión → FactOpinion, por TiempoKey, ProductoKey, ClienteKey, CanalKey, ClasificacionKey y EventoKey.
  - FactOpinion → FactOpinionPalabra, por OpinionKey.
  - DimPalabraClave → FactOpinionPalabra, por PalabraKey.
- **DimTiempo** está marcada como tabla de fechas, con `Fecha` como clave.
- Se desactivó la fecha/hora automática, así que no hay tablas `LocalDateTable` ocultas.
- **Columnas de ordenación:**
  - NombreMes se ordena por Mes.
  - NombreDia se ordena por DiaSemana (1 = lunes).
- Las columnas *Key están ocultas y ninguna columna numérica se resume sola.
- **Tabla `_Medidas`**, con carpetas Volumen, Satisfacción, Clientes, Eventos, Palabras, Ranking y Formato:
  - Volumen:
    - Total Comentarios
    - Positivas, Neutras, Negativas, Sin Clasificar
    - Clasificadas
    - Comentarios con Puntaje
    - Productos con Opiniones
    - Menciones Palabra
  - Clientes: Clientes Únicos y % Comentarios Anónimos.
  - Eventos: Comentarios con Evento, % Satisfacción con Evento y Comentarios sin Evento.
  - Palabras: Menciones Positivas y Menciones Negativas.
  - Satisfacción:
    - % Satisfacción y % Insatisfacción
    - Puntaje Promedio
    - % Satisfacción Último Mes y % Satisfacción Mes Anterior
    - Variación Satisfacción
  - Ranking:
    - Rank Top/Bottom Producto
    - % Satisfacción Top 10 y Bottom 10
    - Rank Palabra
    - Menciones Top 15
    - Rank Palabra Positiva / Negativa y Menciones Positivas / Negativas Top 10
    - Rank Producto Comentarios / Puntaje / Negativas y sus medidas Top 10
    - Rank Cliente y Comentarios Top 10 Cliente
  - Formato: Color Clasificación, Color Satisfacción, Color Variación.

## Páginas

Todas las páginas comparten la misma cabecera y 5 segmentadores sincronizados:
- Rango de fechas (Entre)
- Canal
- Categoría
- Producto
- Origen del producto (Catálogo / Inferido)

La cabecera de cada página incluye una nota que explica la fórmula del % de satisfacción y que las opiniones de redes sociales se clasifican por el texto del comentario.

1. **Resumen ejecutivo:**
   - tarjetas: Comentarios, % Satisfacción, Var. mensual, Puntaje prom., Positivas, Neutras, Negativas y Sin clasificar;
   - anillo por clasificación;
   - línea de % satisfacción por mes;
   - barras de comentarios por canal;
   - columnas de % satisfacción por trimestre (nuevo).
2. **Satisfacción por producto:**
   - matriz Categoría → Producto con escala de color en % Satisfacción;
   - barras 100 % apiladas con la mezcla de clasificación por categoría;
   - Top 10 y Bottom 10 de productos (mínimo 3 opiniones);
   - tendencia mensual;
   - columnas por categoría.
3. **Ranking de productos (nueva):**
   - Top 10 productos por cantidad de comentarios (azul);
   - Top 10 productos por puntaje promedio, solo con 3 o más opiniones con puntaje (verde);
   - Top 10 productos con más opiniones negativas (rojo);
   - tabla con Producto, Categoría, Comentarios, Positivas, Negativas, % Satisfacción y Puntaje promedio, ordenada por comentarios y con total.
4. **Clientes (nueva):**
   - tarjetas: Clientes únicos y % Comentarios anónimos;
   - Top 10 clientes por comentarios, sin "Anónimo" ni clientes inferidos;
   - tabla con Cliente, Comentarios, % Satisfacción y Puntaje promedio;
   - cuadro de texto sobre la segmentación por país, edad y tipo de cliente (ver "Datos de clientes").
5. **Clasificación y canales:**
   - barras 100 % apiladas por Canal y por Plataforma;
   - % satisfacción por día de la semana;
   - combinado "Comentarios y satisfacción por evento" (nuevo): columnas azul oscuro con los comentarios, línea verde con el % de satisfacción en el eje secundario, ordenado por comentarios;
   - Top 10 palabras en opiniones positivas, en verde (nuevo);
   - Top 10 palabras en opiniones negativas, en rojo (nuevo).
6. **Detalle de opiniones:**
   - tabla con Fecha, Id, Producto, Categoría, Cliente, Canal, Plataforma, Clasificación, Puntaje y Comentario;
   - la clasificación se colorea así: Positiva verde, Neutra gris, Negativa rojo y Sin clasificar gris claro.

Colores fijos de clasificación: Positiva #2E9E5B, Neutra #9AA0A6, Negativa #D64545, Sin clasificar #D0D3D8.

## Cambios respecto al README

- **Nombres en español:** las tablas y columnas reales están en español, por ejemplo Anio, NombreMes, AnioMes, DiaSemana, NombreDia, Categoria, Nombre y Puntaje. Las medidas se adaptaron a esos nombres.
- **% Satisfacción:**
  - se calcula como Positivas / Clasificadas;
  - Clasificadas = Positivas + Neutras + Negativas;
  - "Sin clasificar" se excluye del denominador porque esas opiniones no tienen puntaje.
- **Variación de satisfacción:**
  - En lugar de `DATEADD(-1 MONTH)` sobre todo el rango, compara el último mes que tiene opiniones clasificadas con el mes anterior.
  - Con el filtro de fechas abierto, el `DATEADD` sobre todo el rango daba siempre una variación de 0.
  - En un gráfico por mes, la medida compara ese mes con el anterior.
- **Escala de color de la matriz:** se hizo con una medida que devuelve un color hexadecimal, en un degradado de rojo a amarillo a verde suave, para que el texto siga siendo legible.
- **Top/Bottom 10:**
  - se hizo con medidas de ranking (RANKX) en vez del filtro Top N, para poder excluir los productos con menos de 3 opiniones;
  - los empates se rompen por el número de opiniones clasificadas.
- **Fecha automática:** se desactivó la fecha/hora automática y se usa solo DimTiempo.
- **% Negativas:** no se creó porque es la misma medida que la ya existente % Insatisfacción (Negativas / Clasificadas).
- **Top 10 de las páginas nuevas:** se hicieron con medidas de ranking (RANKX) en vez del filtro Top N del visual, igual que en la página 2, para aplicar los mínimos (3 opiniones con puntaje) y excluir a "Anónimo" y a los clientes inferidos.
- **Jerarquía de fechas en la línea del Resumen:** se usó la alternativa del README, un gráfico pequeño de % satisfacción por trimestre, con la columna AnioTrimestre (por ejemplo 2024-T3).
- **"Sin evento" en el gráfico de eventos:** se dejó fuera del gráfico, porque con 627 comentarios aplastaría las demás columnas. El subtítulo del visual lo indica.
- **Color de la cabecera:** se mantuvo #1F3A5F, que ya usaba todo el reporte, en lugar de #1F3864.

## Datos de clientes

En DimCliente, las columnas Pais, RangoEdad y TipoCliente valen "Desconocido" en los 965 clientes (500 de la fuente y 465 inferidos). Solo el cliente "Anónimo" tiene TipoCliente = "Anónimo". Como no hay valores reales, no se hicieron gráficos de segmentación: la página Clientes muestra un cuadro de texto que lo explica. No se inventaron ni completaron datos.

## Resultados principales

| Pregunta | Resultado |
|---|---|
| Producto con más comentarios | Producto_5 (33 comentarios) |
| Mejor puntaje promedio (mín. 3 con puntaje) | Producto_274, Producto_703 y Producto_864, empatados con 4,33 |
| Producto con más opiniones negativas | Producto_3 (15) |
| Cliente con más comentarios (sin Anónimo ni inferidos) | Cliente_8 (14) |
| Clientes únicos / % comentarios anónimos | 531 / 9,8 % (88 de 900) |
| Evento con más comentarios | Rebajas de verano 2025 (129 comentarios, 47,3 % de satisfacción) |
| Evento con mayor satisfacción | Black Friday 2024 (55,6 %, 9 comentarios) |
| Top 3 palabras en opiniones positivas | producto (118), calidad (104), rápido (76) |
| Top 3 palabras en opiniones negativas | producto (116), calidad (61), dañado (58) |

"producto" y "calidad" aparecen en las dos listas porque son palabras generales. Desde el tercer lugar las listas cambian: en las positivas aparecen rápido, satisfecho, recomendable y encanta; en las negativas, dañado, cumplió, prometido y mala.

## Valores de control

| Control | SQL | Power BI |
|---|---|---|
| Total de comentarios (`SELECT COUNT(*) FROM dbo.FactOpinion`) | 900 | 900 |
| Positivas / Neutras / Negativas / Sin clasificar | 339 / 263 / 298 / 0 | 339 / 263 / 298 / 0 (suman 900) |
| % Satisfacción global (339 / 900) | 37,67 % | 37,7 % |
| Puntaje promedio (solo encuestas y reseñas, que traen puntaje) | 3,04 | 3,04 |

Antes de clasificar las redes sociales por texto, los valores eran 255 / 205 / 240 / 200 y un 36,4 % de satisfacción, calculado sobre 700 opiniones clasificadas.

- La tabla de Ranking de productos suma 900 comentarios, 339 positivas y 298 negativas.
- El Top 10 de clientes no incluye "Anónimo"; en la tabla de clientes sí aparece, con 88 comentarios.
- Black Friday 2024 muestra 55,6 % de satisfacción, igual que antes.

**Prueba de filtros:**
- Con Categoría = Juguetes, todas las páginas muestran 123 comentarios, incluidas Ranking de productos y Clientes.
- Con Origen del producto = Catálogo, muestran 493 comentarios (900 − 407 de productos inferidos), igual que en SQL.

 Los segmentadores se sincronizan entre las páginas y ningún visual queda con error.

## Problemas encontrados y qué se hizo en Power BI

- **Comentarios de redes sociales sin clasificar:** los 200 comentarios de Facebook, Instagram y Twitter no tienen puntaje ni etiqueta, así que están como "Sin clasificar". En la página 3, Red social aparece 100 % gris. Es un dato de origen, no un error del modelo.
  - **En Power BI:** se agregó la tarjeta "Sin clasificar" y una nota en la cabecera de cada página.
  - **En el ETL (resuelto):**
    - Cuando una opinión no trae etiqueta ni puntaje, el ETL la clasifica por el texto del comentario con `CommentSentimentClassifier`.
    - El clasificador primero busca frases negativas ("no cumple", "no volvería") y frases neutras ("nada excepcional", "sin mayor novedad"), y después cuenta palabras positivas y negativas.
    - Las 15 frases distintas de redes sociales quedaron bien clasificadas: 84 Positivas, 58 Neutras y 58 Negativas.
    - Se borraron del DW las 200 opiniones de redes sociales con sus palabras clave y se volvió a ejecutar la etapa Facts, que reinsertó solo esas 200 (700 ya estaban cargadas).
    - Estas opiniones siguen sin puntaje, así que no cuentan en el puntaje promedio.
- **Productos sin categoría:** 302 productos son inferidos y tienen la categoría "Sin categoría", que concentra 407 de los 900 comentarios. Además, TipoCliente es "Desconocido" en todos los clientes, por lo que esa columna no se usó.
  - **En Power BI:** se agregó la columna OrigenProducto (Catálogo / Inferido), creada en Power Query a partir de EsInferido, con su segmentador sincronizado. TipoCliente quedó oculta en el modelo. La solución de fondo es completar el catálogo de productos en el origen y volver a correr la carga de dimensiones.
- **Rango del filtro de fechas:** DimTiempo cubre de 2024 a 2027, por eso el filtro de fechas abre en 01/01/2024 – 31/12/2027. Los datos van del 13/09/2024 al 14/09/2025.
  - **En Power BI:** DimTiempo se filtra en Power Query desde el primer día del mes de la primera opinión hasta el fin del mes de la última. El filtro ahora abre en 01/09/2024 – 30/09/2025, y se recalcula solo en cada actualización. La tabla de la base de datos no se tocó.
- **Cifrado de la conexión:** SQL Server no aceptó la conexión cifrada y se aceptó la conexión sin cifrar, que es la que se usa en un servidor local.
- **Primera versión de la tabla de detalle:** dio error porque dos columnas se llamaban igual ("Nombre" de Producto y de Cliente). Se corrigió con nombres visibles distintos.
- **% Satisfacción en blanco con 0 positivas:** durante la revisión se vio que un mes con opiniones clasificadas pero sin ninguna positiva mostraba el % en blanco en vez de 0 %. Por ejemplo, septiembre de 2025 con productos de catálogo: 3 clasificadas, 0 positivas. Se corrigió con COALESCE en % Satisfacción y % Insatisfacción.
- **Top/Bottom 10 incluían productos con menos de 3 opiniones:** en DAX, `BLANK() <= 10` da verdadero, así que los productos excluidos del ranking también pasaban el filtro. Se corrigió comprobando que la posición no esté en blanco (lo mismo en el Top 15 de palabras). Ahora solo aparecen 2 productos con 100 %, igual que en SQL.

## Ajustes de diseño

- El título y la nota de la cabecera tienen margen interno: el tema base dejaba el cuadro de texto sin padding y el título quedaba pegado al borde.
- La línea de % satisfacción es recta en lugar de suavizada, para que no dibuje picos que no existen. En la tendencia pequeña de la página 2 se quitaron las etiquetas de datos para que no se amontonen.
- Las barras 100 % muestran porcentajes sin decimales, y el anillo, con un decimal.
- En la página 2, la matriz ya no se corta y el espacio libre de abajo lo ocupa la mezcla de clasificación por categoría. Las barras Top/Bottom 10 son más altas, para que se vean los 10 productos sin barra de desplazamiento.
- Los encabezados de los segmentadores usan el mismo tamaño de letra.
- En Clasificación y canales, la fila de abajo tiene más alto para que las dos listas de palabras muestren las 10 sin barra de desplazamiento.
