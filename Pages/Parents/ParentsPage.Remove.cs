namespace CommIA;

// Quitar un picto y recuperarlo.
public partial class ParentsPage
{
    private Button CrearBotonQuitar(Pictogram tarjeta)
    {
        var quitar = CrearBoton(T("Quitar picto"), "#5F5F5F");
        ConConfirmacion(quitar, Hermanos(tarjeta).Count > 0
            ? T("Pulsa otra vez: se quita solo de esta pantalla") : T("Pulsa otra vez para quitarlo"), () =>
        {
            Quitar(tarjeta);
            return Task.CompletedTask;
        });
        return quitar;
    }

    // Lo último que se ha quitado, con su sitio en la lista. Se puede recuperar hasta que se guarda.
    private List<(int Indice, Pictogram Picto)> _quitados = new();

    private static string NombreVisible(Pictogram tarjeta) =>
        string.IsNullOrWhiteSpace(tarjeta.Palabra) ? T("(sin palabra)") : tarjeta.Palabra.Trim().ToUpperInvariant();

    private void Quitar(Pictogram tarjeta)
    {
        var nombre = NombreVisible(tarjeta);
        _quitados = _tarjetas.Select((picto, indice) => (indice, picto))
            .Where(q => q.picto == tarjeta || q.picto.Categoria == tarjeta.Id).ToList();
        foreach (var (_, picto) in _quitados)
            Soltar(picto);
        _tarjetas.RemoveAll(t => _quitados.Any(q => q.Picto == t));
        Atras();
        MostrarEstado(TF($"{nombre} quitado. Pulsa Guardar."), error: false);
    }

    /// <summary>Antes de quitar un sitio: si el picto sigue en otro, la barra y la versión corta pasan a usar ese.</summary>
    private void Soltar(Pictogram tarjeta)
    {
        var otro = Hermanos(tarjeta).FirstOrDefault(t => t.Categoria != tarjeta.Categoria);
        foreach (var ids in new[] { _tableros.Barra, _tableros.Corta })
        {
            var posicion = ids.IndexOf(tarjeta.Id);
            if (posicion >= 0 && otro is not null && !ids.Contains(otro.Id))
                ids[posicion] = otro.Id;
        }
    }

    private Button CrearBotonRecuperar()
    {
        var principal = _quitados.FirstOrDefault(q => _quitados.All(o => o.Picto.Id != q.Picto.Categoria)).Picto;
        var recuperar = CrearBoton(TF($"↩ Recuperar {NombreVisible(principal)}"), "#1F4E79");
        recuperar.Clicked += (_, _) =>
        {
            if (HayTareaEnMarcha())
                return;
            if (principal.X is { } x && principal.Y is { } y && _tarjetas.Any(t => t.Categoria == principal.Categoria &&
                    t.X < x + principal.Ancho && x < t.X + t.Ancho && t.Y < y + principal.Alto && y < t.Y + t.Alto))
            {
                MostrarEstado(T("Su sitio lo ocupa ahora otro picto. Mueve ese antes."), error: true);
                return;
            }
            foreach (var (indice, picto) in _quitados)
            {
                // Mientras no estaba, puede haber cambiado en los demás sitios.
                if (Hermanos(picto).FirstOrDefault() is { } otro)
                    PictogramLinker.CopiarContenido(otro, picto);
                _tarjetas.Insert(Math.Min(indice, _tarjetas.Count), picto);
            }
            _quitados.Clear();
            MostrarNivel(principal.Categoria, MostrarMenu); // Se ve que ha vuelto.
            MostrarEstado(T("Recuperado."), error: false);
        };
        return recuperar;
    }
}
