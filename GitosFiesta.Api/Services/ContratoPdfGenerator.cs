using GitosFiesta.Api.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GitosFiesta.Api.Services;

public sealed class ContratoPdfGenerator
{
    public byte[] Generate(ContratoPdfRequest data)
    {
        byte[]? logo = Decode(data.LogoBase64);
        byte[]? watermark = Decode(data.WatermarkBase64 ?? data.LogoBase64);
        byte[]? firma = Decode(data.FirmaBase64);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.Letter);
                page.MarginTop(12);
                page.MarginBottom(10);
                page.MarginLeft(18);
                page.MarginRight(18);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style
                    .FontSize(10.2f)
                    .FontColor("#0F172A"));

                // Marca de agua centrada y suave detrás de todo
                if (watermark is not null)
                {
                    page.Background()
                        .AlignCenter()
                        .AlignMiddle()
                        .Width(360)
                        .Element(e => e.Layers(l =>
                        {
                            l.PrimaryLayer().Image(watermark).FitArea();
                            l.Layer().Background(Colors.White.WithAlpha(0.84f));
                        }));
                }

                // Encabezado: Logo grande a la izquierda + Folio a la derecha
                page.Header().PaddingBottom(0).Row(row =>
                {
                    row.RelativeItem().AlignLeft().AlignTop().Element(el =>
                    {
                        if (logo is not null)
                            el.Width(360f).Height(250f).Image(logo).FitArea();
                        else
                            el.Text("GITOS FIESTA").FontSize(24).Bold().FontColor("#A000A0");
                    });

                    row.AutoItem().PaddingLeft(8).AlignRight().AlignTop().Border(1.5f)
                        .BorderColor("#CBD5E1")
                        .CornerRadius(10)
                        .Background(Colors.White)
                        .PaddingHorizontal(12)
                        .PaddingVertical(5)
                        .Column(folio =>
                        {
                            folio.Item().Text("Folio:").FontSize(10).Bold().FontColor("#1E293B");
                            folio.Item().Text(data.Folio ?? $"#{data.EventoId}")
                                .FontSize(13.5f).Bold().FontColor("#EC4899");
                        });
                });

                // Cuerpo del contrato desplazado hacia arriba bajo el logo
                page.Content().TranslateY(-48).Column(col =>
                {
                    col.Spacing(3.5f);

                    // Fecha de contrato
                    SingleLine(col, "Fecha de contrato", data.FechaContrato.ToString("dd/MM/yyyy HH:mm"), labelWidth: 118);

                    // Nombre + Tel/Cel
                    TwoCols(col,
                        "Nombre", data.NombreCliente, 58, 1.7f,
                        "Tel/Cel", data.TelefonoCliente, 52, 1f);

                    // Evento + Fecha + Hora
                    ThreeCols(col,
                        "Evento", data.TipoEvento, 52, 1.25f,
                        "Fecha", data.FechaEvento.ToString("dd/MM/yyyy"), 46, 1f,
                        "Hora", data.HoraEvento.ToString(@"hh\:mm"), 38, 0.75f);

                    // No. personas + Menú
                    TwoCols(col,
                        "No. personas", data.NumeroPersonas.ToString(), 82, 0.8f,
                        "Menú", data.Menu, 44, 1.6f);

                    // Precio + Anticipo + Saldo
                    ThreeCols(col,
                        "Precio", $"${data.Precio:N2}", 48, 1f,
                        "Anticipo", $"${data.Anticipo:N2}", 56, 1f,
                        "Saldo", $"${data.Saldo:N2}", 44, 1f);

                    // Promoción
                    SingleLine(col, "Promoción", data.Promocion, labelWidth: 74);

                    // Observaciones con renglones
                    col.Item().PaddingTop(2).Column(obs =>
                    {
                        obs.Item().Text("OBSERVACIONES:").FontSize(10.2f).Bold();
                        obs.Item().PaddingTop(2).Border(1).BorderColor("#1E293B").Padding(5).Column(box =>
                        {
                            box.Item().MinHeight(24).Text(data.Observaciones ?? string.Empty).FontSize(9.8f);
                        });
                    });

                    // Términos y condiciones compactos
                    if (data.Terminos is { Count: > 0 })
                    {
                        col.Item().PaddingTop(2).Column(terms =>
                        {
                            terms.Spacing(1f);
                            foreach (var term in data.Terminos)
                            {
                                terms.Item().Text(term)
                                    .FontSize(7.9f)
                                    .LineHeight(1.04f)
                                    .FontColor("#0F172A");
                            }
                        });
                    }

                    // Firma alineada a la derecha
                    col.Item().PaddingTop(5).AlignRight().Width(210).Column(sig =>
                    {
                        sig.Item().Height(36).AlignCenter().AlignBottom().Element(el =>
                        {
                            if (firma is not null)
                                el.MaxHeight(34).MaxWidth(180).Image(firma).FitArea();
                        });
                        sig.Item().Height(1.5f).Background("#0F172A");
                        sig.Item().PaddingTop(2).AlignCenter().Text("FIRMA").FontSize(11.5f).Bold();
                    });
                });

                // Pie de página morado
                page.Footer().PaddingTop(4).Background("#A21CAF").PaddingVertical(5).PaddingHorizontal(10).Column(footer =>
                {
                    footer.Item().AlignCenter()
                        .Text("16 de Agosto No. 101-D, Col. Reserva de San Roque, Esquina con prolongación Pablo Livas, Juárez N.L.")
                        .FontSize(8.8f).FontColor("#0F172A");
                    footer.Item().AlignCenter()
                        .Text("Cel/Whatsapp 8119887387    facebook/GitosFiesta")
                        .FontSize(9.2f).Bold().FontColor("#0F172A");
                });
            });
        }).GeneratePdf();
    }
    private static void SingleLine(ColumnDescriptor col, string label, string? value, float labelWidth)
    {
        col.Item().Row(row =>
        {
            row.ConstantItem(labelWidth).AlignBottom().Text($"{label}:").Bold();
            row.RelativeItem().BorderBottom(1).BorderColor("#0F172A").PaddingHorizontal(4).PaddingBottom(1)
                .Text(value ?? string.Empty).FontSize(10f);
        });
    }

    private static void TwoCols(
        ColumnDescriptor col,
        string l1, string? v1, float w1, float f1,
        string l2, string? v2, float w2, float f2)
    {
        col.Item().Row(row =>
        {
            row.ConstantItem(w1).AlignBottom().Text($"{l1}:").Bold();
            row.RelativeItem(f1).BorderBottom(1).BorderColor("#0F172A").PaddingHorizontal(4).PaddingBottom(1)
                .Text(v1 ?? string.Empty).FontSize(10f);

            row.ConstantItem(w2 + 8).PaddingLeft(8).AlignBottom().Text($"{l2}:").Bold();
            row.RelativeItem(f2).BorderBottom(1).BorderColor("#0F172A").PaddingHorizontal(4).PaddingBottom(1)
                .Text(v2 ?? string.Empty).FontSize(10f);
        });
    }

    private static void ThreeCols(
        ColumnDescriptor col,
        string l1, string? v1, float w1, float f1,
        string l2, string? v2, float w2, float f2,
        string l3, string? v3, float w3, float f3)
    {
        col.Item().Row(row =>
        {
            row.ConstantItem(w1).AlignBottom().Text($"{l1}:").Bold();
            row.RelativeItem(f1).BorderBottom(1).BorderColor("#0F172A").PaddingHorizontal(4).PaddingBottom(1)
                .Text(v1 ?? string.Empty).FontSize(10f);

            row.ConstantItem(w2 + 8).PaddingLeft(8).AlignBottom().Text($"{l2}:").Bold();
            row.RelativeItem(f2).BorderBottom(1).BorderColor("#0F172A").PaddingHorizontal(4).PaddingBottom(1)
                .Text(v2 ?? string.Empty).FontSize(10f);

            row.ConstantItem(w3 + 8).PaddingLeft(8).AlignBottom().Text($"{l3}:").Bold();
            row.RelativeItem(f3).BorderBottom(1).BorderColor("#0F172A").PaddingHorizontal(4).PaddingBottom(1)
                .Text(v3 ?? string.Empty).FontSize(10f);
        });
    }

    private static byte[]? Decode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        try
        {
            var base64 = value.Contains(',') ? value[(value.IndexOf(',') + 1)..] : value;
            return Convert.FromBase64String(base64);
        }
        catch
        {
            return null;
        }
    }
}