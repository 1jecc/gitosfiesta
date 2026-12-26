using gitosfiesta.Models;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;

namespace gitosfiesta;

public partial class UsuariosPage : ContentPage
{
    private readonly Supabase.Client _supabaseClient;

    public ObservableCollection<Usuario> UsuariosRegistradosList { get; set; } = new();
    public ObservableCollection<MiscItem> PaquetesList { get; set; } = new();
    public ObservableCollection<MiscItem> PromocionesList { get; set; } = new();
    public ObservableCollection<MiscItem> ExtrasList { get; set; } = new();

    private long? _editingPaqueteId;
    private long? _editingPromocionId;
    private long? _editingExtraId;

    public UsuariosPage(Supabase.Client supabaseClient)
    {
        InitializeComponent();
        _supabaseClient = supabaseClient;

        ColeccionUsuariosRegistrados.ItemsSource = UsuariosRegistradosList;
        ColeccionPaquetes.ItemsSource = PaquetesList;
        ColeccionPromociones.ItemsSource = PromocionesList;
        ColeccionExtras.ItemsSource = ExtrasList;

        SizeChanged += OnUsuariosPageSizeChanged;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        SizeChanged -= OnUsuariosPageSizeChanged;
    }

    private void OnUsuariosPageSizeChanged(object? sender, EventArgs e)
    {
        bool angosto = Width > 0 && Width < 800;

        ConfigurarGridDosColumnas(GridTabUsuarios, BorderListaUsuarios, PanelFormUsuarioContainer, angosto);
        ConfigurarGridDosColumnas(GridTabPaquetes, BorderListaPaquetes, BorderFormPaquete, angosto);
        ConfigurarGridDosColumnas(GridTabPromociones, BorderListaPromociones, BorderFormPromocion, angosto);
        ConfigurarGridDosColumnas(GridTabExtras, BorderListaExtras, BorderFormExtra, angosto);
    }

    private static void ConfigurarGridDosColumnas(Grid grid, BindableObject izq, BindableObject der, bool angosto)
    {
        grid.ColumnDefinitions = angosto
            ? new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star))
            : new ColumnDefinitionCollection(new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star));

        grid.RowDefinitions = angosto
            ? new RowDefinitionCollection(new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto))
            : new RowDefinitionCollection(new RowDefinition(GridLength.Auto));

        Grid.SetRow(izq, 0);
        Grid.SetColumn(izq, 0);
        Grid.SetRow(der, angosto ? 1 : 0);
        Grid.SetColumn(der, angosto ? 0 : 1);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        SizeChanged -= OnUsuariosPageSizeChanged;
        SizeChanged += OnUsuariosPageSizeChanged;
        OnUsuariosPageSizeChanged(this, EventArgs.Empty);

        string rolUsuario = SessionContext.Rol?.ToUpper() ?? "";

        if (rolUsuario != "ADMINISTRADOR" && rolUsuario != "DEV")
        {
            PanelCrearUsuario.IsVisible = false;
            GridTabUsuarios.IsVisible = false;
            GridTabPaquetes.IsVisible = false;
            GridTabPromociones.IsVisible = false;
            GridTabExtras.IsVisible = false;
            LblAccesoDenegado.IsVisible = true;
        }
        else
        {
            LblAccesoDenegado.IsVisible = false;
            PanelCrearUsuario.IsVisible = true;

            if (GridTabPaquetes.IsVisible)
                await CargarMiscAsync("PAQUETE", PaquetesList);
            else if (GridTabPromociones.IsVisible)
                await CargarMiscAsync("PROMOCIONES", PromocionesList);
            else if (GridTabExtras.IsVisible)
                await CargarMiscAsync("EXTRA", ExtrasList);
            else
            {
                GridTabUsuarios.IsVisible = true;
                await CargarUsuariosAsync();
            }
        }
    }

    // ==========================================
    // PESTAÑAS
    // ==========================================
    private void OnTabUsuariosClicked(object sender, EventArgs e) => SeleccionarTab(0);
    private void OnTabPaquetesClicked(object sender, EventArgs e) => SeleccionarTab(1);
    private void OnTabPromocionesClicked(object sender, EventArgs e) => SeleccionarTab(2);
    private void OnTabExtrasClicked(object sender, EventArgs e) => SeleccionarTab(3);

    private async void SeleccionarTab(int index)
    {
        string rolUsuario = SessionContext.Rol?.ToUpper() ?? "";
        if (rolUsuario != "ADMINISTRADOR" && rolUsuario != "DEV")
            return;

        GridTabUsuarios.IsVisible = index == 0;
        GridTabPaquetes.IsVisible = index == 1;
        GridTabPromociones.IsVisible = index == 2;
        GridTabExtras.IsVisible = index == 3;

        BtnTabUsuarios.BackgroundColor = index == 0 ? Color.FromArgb("#1E293B") : Color.FromArgb("#CBD5E1");
        BtnTabUsuarios.TextColor = index == 0 ? Colors.White : Color.FromArgb("#1E293B");

        BtnTabPaquetes.BackgroundColor = index == 1 ? Color.FromArgb("#1E293B") : Color.FromArgb("#CBD5E1");
        BtnTabPaquetes.TextColor = index == 1 ? Colors.White : Color.FromArgb("#1E293B");

        BtnTabPromociones.BackgroundColor = index == 2 ? Color.FromArgb("#1E293B") : Color.FromArgb("#CBD5E1");
        BtnTabPromociones.TextColor = index == 2 ? Colors.White : Color.FromArgb("#1E293B");

        BtnTabExtras.BackgroundColor = index == 3 ? Color.FromArgb("#1E293B") : Color.FromArgb("#CBD5E1");
        BtnTabExtras.TextColor = index == 3 ? Colors.White : Color.FromArgb("#1E293B");

        OnUsuariosPageSizeChanged(this, EventArgs.Empty);

        if (index == 0)
            await CargarUsuariosAsync();
        else if (index == 1)
            await CargarMiscAsync("PAQUETE", PaquetesList);
        else if (index == 2)
            await CargarMiscAsync("PROMOCIONES", PromocionesList);
        else if (index == 3)
            await CargarMiscAsync("EXTRA", ExtrasList);
    }

    // ==========================================
    // USUARIOS
    // ==========================================
    private void OnNombreOApellidoChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is Entry entry)
        {
            string textoActual = e.NewTextValue ?? "";
            string textoFiltrado = Regex.Replace(textoActual, @"[^a-zA-ZÁÉÍÓÚáéíóúÑñÜü\s]", "");
            textoFiltrado = Regex.Replace(textoFiltrado, @"\s+", " ");

            if (textoFiltrado != textoActual)
            {
                entry.Text = textoFiltrado;
                return;
            }
        }

        string nombreCompleto = TxtNuevoNombre.Text?.Trim() ?? "";
        string apellido = TxtNuevoApellido.Text?.Trim() ?? "";

        string primerNombre = nombreCompleto.Split(' ').FirstOrDefault() ?? "";
        string parteApellido = apellido.Length >= 3 ? apellido.Substring(0, 3) : apellido;

        TxtNuevoUsuario.Text = (primerNombre + parteApellido).ToUpper();
    }

    private async void OnCrearUsuarioClicked(object sender, EventArgs e)
    {
        string nombre = TxtNuevoNombre.Text?.Trim() ?? "";
        string apellido = TxtNuevoApellido.Text?.Trim() ?? "";
        string usuario = TxtNuevoUsuario.Text?.Trim() ?? "";
        string password = TxtNuevaPassword.Text?.Trim() ?? "";
        string rol = PickerRol.SelectedItem?.ToString() ?? "";

        if (string.IsNullOrEmpty(nombre) || string.IsNullOrEmpty(apellido) || string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(rol))
        {
            await DisplayAlert("Campos Vacíos", "Por favor, completa todos los campos.", "Aceptar");
            return;
        }

        try
        {
            var nuevoUsuario = new Usuario
            {
                Nombre = nombre,
                ApellidoPaterno = apellido,
                NombreUsuario = usuario,
                Password = password,
                AccessType = rol,
                FechaIngreso = DateTime.Now,
                Enable = true
            };

            await _supabaseClient.From<Usuario>().Insert(nuevoUsuario);
            await DisplayAlert("¡Éxito!", "Usuario creado correctamente.", "Aceptar");

            TxtNuevoNombre.Text = "";
            TxtNuevoApellido.Text = "";
            TxtNuevoUsuario.Text = "";
            TxtNuevaPassword.Text = "";
            PickerRol.SelectedIndex = -1;

            await CargarUsuariosAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo crear el usuario: {ex.Message}", "Aceptar");
        }
    }

    private async Task CargarUsuariosAsync()
    {
        try
        {
            var response = await _supabaseClient.From<Usuario>().Get();
            var todos = response.Models ?? new List<Usuario>();

            var usuariosFiltrados = todos
                .Where(u => string.IsNullOrEmpty(u.AccessType) || !u.AccessType.Equals("DEV", StringComparison.OrdinalIgnoreCase))
                .ToList();

            UsuariosRegistradosList.Clear();
            foreach (var u in usuariosFiltrados)
            {
                UsuariosRegistradosList.Add(u);
            }
        }
        catch { }
    }

    private async void OnEliminarUsuarioDirectoClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Usuario usuarioSeleccionado)
        {
            if (usuarioSeleccionado.Id == SessionContext.UsuarioId)
            {
                await DisplayAlert("No permitido", "No puedes eliminar tu propia cuenta mientras estás conectado.", "Aceptar");
                return;
            }

            bool confirmar = await DisplayAlert("Confirmar", $"¿Estás seguro de eliminar permanentemente a {usuarioSeleccionado.NombreUsuario}?", "Sí", "No");
            if (!confirmar) return;

            try
            {
                await _supabaseClient.From<Usuario>().Where(x => x.Id == usuarioSeleccionado.Id).Delete();
                await DisplayAlert("Eliminado", "Usuario borrado correctamente.", "Aceptar");
                await CargarUsuariosAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "Aceptar");
            }
        }
    }

    private async void OnResetearPasswordClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is Usuario usuarioSeleccionado)
        {
            string nuevaPassword = await DisplayPromptAsync("Resetear Contraseña", $"Ingresa la nueva contraseña para {usuarioSeleccionado.NombreUsuario}:", "Guardar", "Cancelar", keyboard: Keyboard.Plain);

            if (string.IsNullOrWhiteSpace(nuevaPassword)) return;

            try
            {
                await _supabaseClient
                    .From<Usuario>()
                    .Where(x => x.Id == usuarioSeleccionado.Id)
                    .Set(x => x.Password, nuevaPassword.Trim())
                    .Update();

                await DisplayAlert("¡Éxito!", $"La contraseña de {usuarioSeleccionado.NombreUsuario} ha sido actualizada.", "Aceptar");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"No se pudo actualizar la contraseña: {ex.Message}", "Aceptar");
            }
        }
    }

    // ==========================================
    // PAQUETES, PROMOCIONES Y EXTRAS (gitosfiesta_misc)
    // ==========================================
    private async Task CargarMiscAsync(string categoria, ObservableCollection<MiscItem> destino)
    {
        try
        {
            var response = await _supabaseClient
                .From<MiscItem>()
                .Where(x => x.Categoria == categoria)
                .Order(x => x.Id, Supabase.Postgrest.Constants.Ordering.Ascending)
                .Get();

            destino.Clear();
            foreach (var item in response.Models ?? new List<MiscItem>())
            {
                destino.Add(item);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo cargar {categoria}: {ex.Message}", "Aceptar");
        }
    }

    private async void OnGuardarPaqueteClicked(object sender, EventArgs e)
    {
        string nombre = TxtNombrePaquete.Text?.Trim() ?? "";
        string precioLimpio = new string((TxtPrecioPaquete.Text ?? "")
            .Where(c => char.IsDigit(c) || c == '.')
            .ToArray());

        if (string.IsNullOrWhiteSpace(nombre) || !decimal.TryParse(precioLimpio, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal precio))
        {
            await DisplayAlert("Datos incompletos", "Ingresa el nombre del paquete y un precio numérico válido.", "Aceptar");
            return;
        }

        string precioTexto = precio.ToString("0.##", CultureInfo.InvariantCulture);
        string value1Formateado = $"{nombre} - {precioTexto}";

        try
        {
            if (_editingPaqueteId.HasValue)
            {
                await _supabaseClient
                    .From<MiscItem>()
                    .Where(x => x.Id == _editingPaqueteId.Value)
                    .Set(x => x.Value1, value1Formateado)
                    .Set(x => x.Value2, precioTexto)
                    .Update();

                await DisplayAlert("¡Éxito!", "Paquete actualizado correctamente.", "Aceptar");
            }
            else
            {
                var nuevoPaquete = new MiscItem
                {
                    Categoria = "PAQUETE",
                    Value1 = value1Formateado,
                    Value2 = precioTexto,
                    Enable = true
                };

                await _supabaseClient.From<MiscItem>().Insert(nuevoPaquete);
                await DisplayAlert("¡Éxito!", "Paquete guardado correctamente.", "Aceptar");
            }

            LimpiarFormPaquete();
            await CargarMiscAsync("PAQUETE", PaquetesList);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo guardar el paquete: {ex.Message}", "Aceptar");
        }
    }

    private void OnEditarPaqueteClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MiscItem item }) return;

        _editingPaqueteId = item.Id;
        LblTituloFormPaquete.Text = $"Editando Paquete #{item.Id}";
        TxtPrecioPaquete.Text = item.Value2 ?? "";

        string sufijo = $" - {item.Value2}";
        TxtNombrePaquete.Text = !string.IsNullOrWhiteSpace(item.Value2) && item.Value1.EndsWith(sufijo)
            ? item.Value1[..^sufijo.Length]
            : item.Value1;
    }

    private void OnCancelarEdicionPaqueteClicked(object sender, EventArgs e) => LimpiarFormPaquete();

    private void LimpiarFormPaquete()
    {
        _editingPaqueteId = null;
        LblTituloFormPaquete.Text = "Nuevo Paquete";
        TxtNombrePaquete.Text = "";
        TxtPrecioPaquete.Text = "";
    }

    private async void OnGuardarPromocionClicked(object sender, EventArgs e)
    {
        string nombre = TxtNombrePromocion.Text?.Trim() ?? "";
        string monto = (TxtMontoPromocion.Text ?? "").Trim();

        if (string.IsNullOrWhiteSpace(nombre))
        {
            await DisplayAlert("Dato faltante", "Ingresa el nombre de la promoción.", "Aceptar");
            return;
        }

        string montoFinal = string.IsNullOrWhiteSpace(monto) ? "0" : monto;

        try
        {
            if (_editingPromocionId.HasValue)
            {
                await _supabaseClient
                    .From<MiscItem>()
                    .Where(x => x.Id == _editingPromocionId.Value)
                    .Set(x => x.Value1, nombre)
                    .Set(x => x.Value2, montoFinal)
                    .Update();

                await DisplayAlert("¡Éxito!", "Promoción actualizada correctamente.", "Aceptar");
            }
            else
            {
                var nuevaPromo = new MiscItem
                {
                    Categoria = "PROMOCIONES",
                    Value1 = nombre,
                    Value2 = montoFinal,
                    Enable = true
                };

                await _supabaseClient.From<MiscItem>().Insert(nuevaPromo);
                await DisplayAlert("¡Éxito!", "Promoción guardada correctamente.", "Aceptar");
            }

            LimpiarFormPromocion();
            await CargarMiscAsync("PROMOCIONES", PromocionesList);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo guardar la promoción: {ex.Message}", "Aceptar");
        }
    }

    private void OnEditarPromocionClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MiscItem item }) return;

        _editingPromocionId = item.Id;
        LblTituloFormPromocion.Text = $"Editando Promoción #{item.Id}";
        TxtNombrePromocion.Text = item.Value1;
        TxtMontoPromocion.Text = item.Value2 ?? "0";
    }

    private void OnCancelarEdicionPromocionClicked(object sender, EventArgs e) => LimpiarFormPromocion();

    private void LimpiarFormPromocion()
    {
        _editingPromocionId = null;
        LblTituloFormPromocion.Text = "Nueva Promoción";
        TxtNombrePromocion.Text = "";
        TxtMontoPromocion.Text = "";
    }

    private async void OnGuardarExtraClicked(object sender, EventArgs e)
    {
        string nombre = TxtNombreExtra.Text?.Trim() ?? "";
        string precioLimpio = new string((TxtPrecioExtra.Text ?? "")
            .Where(c => char.IsDigit(c) || c == '.')
            .ToArray());

        if (string.IsNullOrWhiteSpace(nombre) || !decimal.TryParse(precioLimpio, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal precio))
        {
            await DisplayAlert("Datos incompletos", "Ingresa el nombre del extra y un precio numérico válido.", "Aceptar");
            return;
        }

        string precioTexto = precio.ToString("0.##", CultureInfo.InvariantCulture);
        string value1Formateado = $"{nombre} - {precioTexto}";

        try
        {
            if (_editingExtraId.HasValue)
            {
                await _supabaseClient
                    .From<MiscItem>()
                    .Where(x => x.Id == _editingExtraId.Value)
                    .Set(x => x.Value1, value1Formateado)
                    .Set(x => x.Value2, precioTexto)
                    .Update();

                await DisplayAlert("¡Éxito!", "Extra actualizado correctamente.", "Aceptar");
            }
            else
            {
                var nuevoExtra = new MiscItem
                {
                    Categoria = "EXTRA",
                    Value1 = value1Formateado,
                    Value2 = precioTexto,
                    Enable = true
                };

                await _supabaseClient.From<MiscItem>().Insert(nuevoExtra);
                await DisplayAlert("¡Éxito!", "Extra guardado correctamente.", "Aceptar");
            }

            LimpiarFormExtra();
            await CargarMiscAsync("EXTRA", ExtrasList);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo guardar el extra: {ex.Message}", "Aceptar");
        }
    }

    private void OnEditarExtraClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MiscItem item }) return;

        _editingExtraId = item.Id;
        LblTituloFormExtra.Text = $"Editando Extra #{item.Id}";
        TxtPrecioExtra.Text = item.Value2 ?? "";

        string sufijo = $" - {item.Value2}";
        TxtNombreExtra.Text = !string.IsNullOrWhiteSpace(item.Value2) && item.Value1.EndsWith(sufijo)
            ? item.Value1[..^sufijo.Length]
            : item.Value1;
    }

    private void OnCancelarEdicionExtraClicked(object sender, EventArgs e) => LimpiarFormExtra();

    private void LimpiarFormExtra()
    {
        _editingExtraId = null;
        LblTituloFormExtra.Text = "Nuevo Extra";
        TxtNombreExtra.Text = "";
        TxtPrecioExtra.Text = "";
    }

    private async void OnToggleMiscEnableClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MiscItem item }) return;

        try
        {
            bool nuevoEstado = !item.Enable;
            await _supabaseClient
                .From<MiscItem>()
                .Where(x => x.Id == item.Id)
                .Set(x => x.Enable, nuevoEstado)
                .Update();

            if (item.Categoria == "PAQUETE")
                await CargarMiscAsync("PAQUETE", PaquetesList);
            else if (item.Categoria == "PROMOCIONES")
                await CargarMiscAsync("PROMOCIONES", PromocionesList);
            else
                await CargarMiscAsync("EXTRA", ExtrasList);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo cambiar el estado: {ex.Message}", "Aceptar");
        }
    }

    private async void OnEliminarMiscClicked(object sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MiscItem item }) return;

        bool confirmar = await DisplayAlert("Confirmar", $"¿Eliminar '{item.Value1}'?", "Sí", "No");
        if (!confirmar) return;

        try
        {
            await _supabaseClient.From<MiscItem>().Where(x => x.Id == item.Id).Delete();

            if (item.Categoria == "PAQUETE")
                await CargarMiscAsync("PAQUETE", PaquetesList);
            else if (item.Categoria == "PROMOCIONES")
                await CargarMiscAsync("PROMOCIONES", PromocionesList);
            else
                await CargarMiscAsync("EXTRA", ExtrasList);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo eliminar: {ex.Message}", "Aceptar");
        }
    }
}