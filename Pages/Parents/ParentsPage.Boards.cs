using Microsoft.Maui.Controls.Shapes;

namespace CommIA;

// Las cuadrículas de pictos: tocar para editar, mover y añadir.
public partial class ParentsPage
{
    private void MostrarNivel(string? nivel, Action atras)
    {
        if (HayTareaEnMarcha())
            return;
        if (nivel == BoardSettings.InicioCorto)
            MostrarCorta(null);
        else if (_tableros.Buscar(nivel) is { } tablero)
            MostrarTablero(tablero, atras);
        else
            MostrarPantallas(); // Ya no existe.
    }

    private static string Instrucciones(bool moviendo, Pictogram? elegida) =>
        !moviendo ? T("Toca un picto para cambiarlo, o ＋ para añadir uno.")
        : elegida is null ? T("Toca el picto que quieras mover.")
        : TF($"Ahora toca el sitio donde quieres {elegida.Palabra.ToUpperInvariant()}.");

    /// <summary>Crea un picto y lo edita. Si se vuelve sin haber puesto nada, no se queda.</summary>
    private void AnadirPicto(Pictogram nueva, Action volver)
    {
        _tarjetas.Add(nueva);
        _nueva = nueva;
        MostrarPicto(nueva, () =>
        {
            _nueva = null;
            if (string.IsNullOrWhiteSpace(nueva.Palabra) && nueva.Foto is null && nueva.Grabacion is null)
                _tarjetas.Remove(nueva);
            volver();
        });
    }

    /// <summary>El recuadro de una página del móvil. Deja pasar los toques a los pictos.</summary>
    private static Grid CrearMarcoPagina(int numero) => new()
    {
        InputTransparent = true,
        Margin = -3, // La línea cae entre los pictos, sin taparlos.
        Children =
        {
            new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 8 },
                Stroke = new SolidColorBrush(Color.FromArgb("#1565C0")),
                StrokeThickness = 3,
                BackgroundColor = Colors.Transparent
            },
            new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 8 },
                StrokeThickness = 0,
                BackgroundColor = Color.FromArgb("#1565C0"),
                Padding = new Thickness(5, 0),
                Margin = new Thickness(0, -7, 0, 0), // Asoma por arriba, para tapar menos el dibujo.
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Start,
                Content = new Label { Text = numero.ToString(), FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Colors.White }
            }
        }
    };

    /// <summary>Un tablero importado, con cada picto en su celda: se toca para editarlo o para moverlo.</summary>
    private void MostrarTablero(Board tablero, Action atras)
    {
        void Aqui() => MostrarTablero(tablero, atras);

        Pictogram? elegida = null;
        var moviendo = false;
        var aviso = CrearTitulo("");
        var avisoPaginas = new Label
        {
            Text = T("Cada recuadro azul es una página en este móvil, con su número. En la tableta se ven todos juntos."),
            TextColor = Color.FromArgb("#1F4E79"),
            IsVisible = false
        };
        var grid = new Grid();
        var altoCelda = Math.Clamp((Width - 32) / tablero.Columnas, 56, 130);

        void Tocar(Pictogram tarjeta)
        {
            if (!moviendo)
            {
                MostrarPicto(tarjeta, Aqui);
                return;
            }

            if (elegida is null || elegida == tarjeta)
            {
                elegida = elegida is null ? tarjeta : null;
            }
            else if (elegida.Ancho == tarjeta.Ancho && elegida.Alto == tarjeta.Alto)
            {
                (elegida.X, tarjeta.X) = (tarjeta.X, elegida.X);
                (elegida.Y, tarjeta.Y) = (tarjeta.Y, elegida.Y);
                elegida = null;
            }
            else
            {
                elegida = tarjeta; // De distinto tamaño no se pueden intercambiar.
            }
            Dibujar();
        }

        void TocarHueco(int x, int y)
        {
            if (!moviendo)
            {
                MostrarAnadir(tablero, x, y, Aqui);
            }
            else if (elegida is { Ancho: 1, Alto: 1 })
            {
                (elegida.X, elegida.Y) = (x, y);
                elegida = null;
                Dibujar();
            }
        }

        void Dibujar()
        {
            var ocupados = PictosDe(tablero.Id);
            var lleno = ocupados.Sum(p => p.Ancho * p.Alto) >= tablero.Filas * tablero.Columnas;
            aviso.Text = lleno && !moviendo
                ? T("Toca un picto para cambiarlo. No quedan huecos: para añadir uno, pulsa «Añadir una fila».")
                : Instrucciones(moviendo, elegida);

            grid.Children.Clear();
            MainPage.PrepararCuadricula(grid, tablero.Columnas, tablero.Filas, tablero.Columnas > 12 ? 1 : 4);
            grid.HeightRequest = altoCelda * tablero.Filas;

            var ocupadas = new HashSet<(int, int)>();
            foreach (var picto in PictosDe(tablero.Id))
            {
                int x = picto.X ?? 0, y = picto.Y ?? 0;
                for (var dx = 0; dx < picto.Ancho; dx++)
                    for (var dy = 0; dy < picto.Alto; dy++)
                        ocupadas.Add((x + dx, y + dy));

                var miniatura = CrearMiniatura(picto, altoCelda, picto == elegida, llenarCelda: true,
                    ancho: (Width - 32) / tablero.Columnas * picto.Ancho);
                AlTocar(miniatura, () => Tocar(picto));
                // Con Add ocuparía siempre una sola celda, aunque antes se le ponga otro tamaño.
                grid.AddWithSpan(miniatura, y, x, Math.Max(1, Math.Min(picto.Alto, tablero.Filas - y)),
                    Math.Max(1, Math.Min(picto.Ancho, tablero.Columnas - x)));
            }

            if (tablero.Columnas > 12)
                return; // Los teclados tienen celdas demasiado pequeñas para añadir pictos.
            var paginas = MainPage.PaginasDelMovil(tablero, PictosDe(tablero.Id), _tableros);
            avisoPaginas.IsVisible = paginas.Count > 0;
            for (var y = 0; y < tablero.Filas; y++)
            {
                for (var x = 0; x < tablero.Columnas; x++)
                {
                    if (ocupadas.Contains((x, y)))
                        continue;
                    int cx = x, cy = y;
                    var hueco = CrearHueco();
                    AlTocar(hueco, () => TocarHueco(cx, cy));
                    grid.Add(hueco, column: x, row: y);
                }
            }

            // Encima de todo, para que se vea la línea.
            for (var i = 0; i < paginas.Count; i++)
            {
                var pagina = paginas[i];
                grid.AddWithSpan(CrearMarcoPagina(i + 1), pagina.Y, pagina.X, pagina.Filas, pagina.Columnas);
            }
        }

        var lista = NuevaLista();
        lista.Add(aviso);
        lista.Add(avisoPaginas);
        lista.Add(CrearInterruptor(T("Mover pictos"), false, activo =>
        {
            moviendo = activo;
            elegida = null;
            Dibujar();
        }));
        lista.Add(grid);

        // Una fila nueva da sitio para más pictos sin mover los que ya están.
        if (tablero.Columnas <= 12)
        {
            var anadirFila = CrearBoton(T("＋ Añadir una fila"), "#1F4E79");
            anadirFila.IsVisible = tablero.Filas < 10;
            anadirFila.Clicked += (_, _) =>
            {
                tablero.Filas++;
                Aqui();
            };
            var quitarFila = CrearBoton(T("Quitar la última fila"), "#5F5F5F");
            quitarFila.IsVisible = tablero.Filas > 1 &&
                PictosDe(tablero.Id).All(p => (p.Y ?? 0) + p.Alto < tablero.Filas);
            quitarFila.Clicked += (_, _) =>
            {
                // Puede haberse puesto algún picto ahí después de pintar la pantalla.
                if (PictosDe(tablero.Id).All(p => (p.Y ?? 0) + p.Alto < tablero.Filas))
                    tablero.Filas--;
                Aqui();
            };
            lista.Add(CrearFila(anadirFila, quitarFila));
        }

        lista.Add(new Label { Text = T("Los pictos ocultos se ven más claros."), TextColor = Color.FromArgb("#555555") });

        AgregarOpcionesPantalla(tablero, lista, Aqui);
        if (tablero.Id != _tableros.Inicio && !tablero.EsTeclado)
        {
            lista.Add(CrearInterruptor(T("📌 Fijar esta pantalla"), tablero.Fijada, activo => tablero.Fijada = activo));
            lista.Add(new Label
            {
                Text = _tableros.VolverSolo
                    ? T("Fijada, se pueden tocar varios pictos seguidos. Sin fijar, al tocar uno vuelve sola a la principal.")
                    : T("Ahora ninguna pantalla vuelve sola a la principal. Para que lo hagan las que no estén fijadas, actívalo en Ajustes."),
                TextColor = Color.FromArgb("#555555")
            });
        }

        var nombre = CrearCampo(tablero.Nombre);
        nombre.TextChanged += (_, _) =>
        {
            // Mientras esté vacío se conserva el último, para que ninguna pantalla se quede sin nombre.
            if (string.IsNullOrWhiteSpace(nombre.Text))
                return;
            tablero.Nombre = nombre.Text.Trim();
            Title = tablero.Nombre;
        };
        lista.Add(CrearTitulo(T("Nombre de la pantalla")));
        lista.Add(nombre);
        lista.Add(new Label
        {
            Text = T("Solo cambia el título. La carpeta que la abre tiene su propia palabra: se cambia en su ficha."),
            TextColor = Color.FromArgb("#555555")
        });

        if (tablero.EsPropio && _tableros.Lista.Count > 1)
            lista.Add(CrearBotonEliminarPantalla(tablero, atras));

        Dibujar();
        Mostrar(tablero.Nombre, atras, lista);
    }
}
