using System.Net.Http.Json;
using gitosfiesta.Models;

namespace gitosfiesta.Services;

public sealed class ContratoPdfRequest
{
    public long EventoId { get; set; }
    public string? Folio { get; set; }
    public DateTime FechaContrato { get; set; }
    public string? NombreCliente { get; set; }
    public string? TelefonoCliente { get; set; }
    public string? TipoEvento { get; set; }
    public DateTime FechaEvento { get; set; }
    public TimeSpan HoraEvento { get; set; }
    public int NumeroPersonas { get; set; }
    public string? Menu { get; set; }
    public decimal Precio { get; set; }
    public decimal Anticipo { get; set; }
    public decimal Saldo { get; set; }
    public string? Promocion { get; set; }
    public string? Observaciones { get; set; }
    public string? FirmaBase64 { get; set; }
    public string? LogoBase64 { get; set; }
    public string? WatermarkBase64 { get; set; }
    public List<string> Terminos { get; set; } = new();
}

public sealed class ContratoApiService
{
    private readonly HttpClient _httpClient;

    public ContratoApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<byte[]> GenerarPdfAsync(EventoModel evento, IEnumerable<MiscModel> terminos, string? firmaBase64)
    {
        var logoBase64 = await LeerRecursoBase64Async("imagen3.png");

        var request = new ContratoPdfRequest
        {
            EventoId = evento.Id,
            Folio = evento.folio,
            FechaContrato = evento.fecha_contrato,
            NombreCliente = evento.nombre_cliente,
            TelefonoCliente = evento.telefono_cliente,
            TipoEvento = evento.tipo_evento,
            FechaEvento = evento.fecha_evento,
            HoraEvento = evento.hora_evento,
            NumeroPersonas = evento.numero_personas,
            Menu = evento.menu,
            Precio = evento.precio,
            Anticipo = evento.anticipo,
            Saldo = evento.Saldo,
            Promocion = evento.promocion,
            Observaciones = evento.observaciones,
            FirmaBase64 = firmaBase64,
            LogoBase64 = logoBase64,
            WatermarkBase64 = logoBase64,
            Terminos = terminos.Select(x => $"{x.value1}.- {x.value2}").ToList()
        };

        using var response = await _httpClient.PostAsJsonAsync($"api/contratos/{evento.Id}/pdf", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync();
    }

    private static async Task<string?> LeerRecursoBase64Async(string nombre)
    {
        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync(nombre);
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            return Convert.ToBase64String(memory.ToArray());
        }
        catch
        {
            return null;
        }
    }

    public async Task<byte[]> GenerarAbonoPdfAsync(
        EventoModel evento,
        AbonoModel abono,
        decimal saldoAnterior)
    {
        var logoBase64 = await LeerRecursoBase64Async("imagen3.png");

        var request = new
        {
            EventoId = evento.Id,
            AbonoId = abono.Id,
            FolioEvento = evento.folio,
            NombreCliente = evento.nombre_cliente,
            TelefonoCliente = evento.telefono_cliente,
            TipoEvento = evento.tipo_evento,
            FechaEvento = evento.fecha_evento,
            FechaPago = abono.FechaPago,
            Monto = abono.Monto,
            SaldoAnterior = saldoAnterior,
            MetodoPago = abono.MetodoPago,
            LogoBase64 = logoBase64
        };

        using var response = await _httpClient.PostAsJsonAsync(
            $"api/abonos/{abono.Id}/pdf",
            request);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync();
    }
}