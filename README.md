# TeTe · Comunicador con pictogramas

[English](README.en.md)

**Un comunicador con pictogramas que se adapta a la persona, y no al revés.**

TeTe es una aplicación de comunicación aumentativa y alternativa (CAA) para Android. La empezó un padre
para su hijo, que no habla, y se comparte por si puede ayudar a otras familias.

## Qué hace

- **Listo para usar**: empieza con un vocabulario básico de 40 pictogramas de ARASAAC, en el idioma del dispositivo y sin necesidad de internet.
- **Tableros de pictogramas** que hablan al tocarlos, con la voz del dispositivo o con grabaciones propias.
- **Barra de frase** para juntar pictogramas, escucharlos seguidos y enviarlos como imagen.
- **Vuelta automática a la pantalla principal**, opcional, después de elegir un pictograma.
- **Volumen automático** según el ruido que haya alrededor.
- **Fotos propias**, con la opción de quitar el fondo en el mismo dispositivo.
- **Buscador de pictogramas de ARASAAC**.
- **Importar y exportar** tableros de AsTeRICS Grid (`.grd`).
- **Tableta y móvil**, con una versión corta para llevar encima.
- **Varios idiomas**: menús en español, catalán, gallego, euskera e inglés, y voz y búsqueda de pictogramas en nueve lenguas.
- **Modo padres** protegido, con manual incluido.
- **Botón «Me he perdido»**, opcional: pide ayuda en voz alta, enseña los teléfonos de la familia y, con SIM, manda un SMS con la ubicación.
- **Copias de seguridad** y sincronización entre dispositivos por el Google Drive del usuario.

## Cómo se ve

<p align="center">
  <img src="docs/screenshots/es/comunicador.png" width="30%" alt="Comunicador en el móvil, con pictogramas de colores según el tipo de palabra">
  <img src="docs/screenshots/es/juguetes.png" width="30%" alt="Carpeta de juguetes con la frase YO QUIERO COCHE">
  <img src="docs/screenshots/es/frase.png" width="30%" alt="La frase en grande mientras se escucha">
</p>

En la tableta se ven todos los pictogramas a la vez:

<p align="center">
  <img src="docs/screenshots/es/tableta.png" width="80%" alt="Comunicador en la tableta, con 24 pictogramas">
</p>
<p align="center">
  <img src="docs/screenshots/es/tableta-juguetes.png" width="80%" alt="Carpeta de juguetes en la tableta, con la barra de frase">
</p>

Los adultos lo preparan todo desde el modo padres:

<p align="center">
  <img src="docs/screenshots/es/modo-padres.png" width="30%" alt="Menú del modo padres">
  <img src="docs/screenshots/es/editar.png" width="30%" alt="Editar la pantalla principal, con las páginas del móvil marcadas">
  <img src="docs/screenshots/es/me-he-perdido.png" width="30%" alt="Pantalla «Me he perdido» con los teléfonos de la familia">
</p>

<sub>Los nombres y los teléfonos de las capturas son inventados. Pictogramas: Sergio Palao, ARASAAC, CC BY-NC-SA.</sub>

## Privacidad

TeTe no tiene servidores, cuentas, publicidad ni estadísticas. Las fotos, las voces y los tableros se guardan
en el dispositivo. Solo salen de él si un adulto los comparte, los exporta o activa la sincronización con su Drive.
El micrófono solo se usa para grabar la voz de un pictograma y, si se activa, para medir el ruido, sin guardar nada.
La ubicación solo se usa si un adulto lo activa, al pulsar «Me he perdido», y se manda por SMS a los teléfonos que haya puesto.
Al buscar en ARASAAC se envía únicamente la palabra buscada y el idioma.

Todos los detalles están en la [política de privacidad](PRIVACY.md).

## Compilar

Hace falta Visual Studio con la carga de trabajo **.NET MAUI** y .NET 10.

1. Abre `CommIA.csproj`.
2. Elige un dispositivo o emulador con Android 7 o posterior.
3. Pulsa Iniciar. Para obtener el APK: configuración **Release**, botón derecho en el proyecto y **Publicar**.

### Versión para Google Play

`scripts/build-play.ps1` genera el archivo `.aab` para la tienda. Es la misma aplicación, pero sin el SMS ni la ubicación
de «Me he perdido»: allí ese permiso necesita una autorización especial. El resto del botón funciona igual.

## Cómo está organizado el código

El proyecto y el espacio de nombres se llaman `CommIA`, que fue el primer nombre de la aplicación.
Las carpetas, los archivos y las clases están en inglés; el interior del código y los comentarios, en español.

| Carpeta | Qué hay |
|---|---|
| `Pages/Communicator` | La pantalla de pictogramas: dibujo, navegación y barra de frase |
| `Pages/Parents` | El modo padres, un archivo por tema |
| `Models` | Pictograma, tablero y colores |
| `Data` | Guardar, copias de seguridad y sincronización |
| `Interop` | AsTeRICS Grid y ARASAAC |
| `Imaging` | Quitar el fondo, recortar márgenes e imagen de la frase |
| `Audio` | Voz, grabaciones y volumen |
| `Device` | Opciones del dispositivo, fijar la aplicación, idiomas y aviso «Me he perdido» |
| `Platforms/Android` | Lo que solo existe en Android |

## Añadir un idioma a los menús

1. Copia `Resources/Raw/strings_en.json` con el código del idioma nuevo, por ejemplo `strings_fr.json`.
2. Traduce solo la parte de la derecha de cada línea. Deja igual los huecos como `{0}` y los emojis.
3. Añade el código a `DeLaApp`, en `Device/Localization.cs`.

Lo que falte por traducir se ve en español.

Las traducciones al inglés, catalán, gallego y euskera se hicieron con ayuda de inteligencia artificial
y **necesitan la revisión de personas que hablen cada lengua**. Las correcciones son muy bienvenidas.

## Colaborar

Las ideas y los avisos de errores son bienvenidos en *Issues*.

**No subas nunca fotos, voces, nombres ni copias de tableros de una persona real**, y menos de un menor.
Para enseñar un error, usa pictogramas de prueba.

## Licencia

TeTe es **gratuita para usos no comerciales**. El código está disponible para verlo, usarlo, modificarlo y compartirlo
con la licencia [PolyForm Noncommercial 1.0.0](LICENSE.md).

Un [permiso adicional](ADDITIONAL-PERMISSION.md) deja claro que **logopedas, colegios, hospitales, asociaciones y otros
profesionales y centros, públicos o privados, pueden usarla gratis** con las personas a las que atienden.
Lo que no se permite es vender la aplicación ni cobrar por usarla.

Los pictogramas y las bibliotecas de terceros tienen sus propias licencias: [CREDITS.md](CREDITS.md).

TeTe no es un producto sanitario ni sustituye el trabajo de un profesional.
