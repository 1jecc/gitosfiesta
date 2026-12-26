using System.Globalization;
using GitosFiesta.Api.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GitosFiesta.Api.Services;

public sealed class AbonoPdfGenerator
{
    private const string TealAccent = "#24A89B";
    private const string CardBorder = "#CFE9E6";
    private const string SectionHeaderBg = "#E5F5F3";
    private const string HighlightRowBg = "#D5F0EC";
    private const string TextPrimary = "#1F2937";
    private const string TextMuted = "#4B5563";
    private const string DangerRed = "#C62828";

    public byte[] Generate(AbonoPdfRequest data)
    {
        var saldoActual = Math.Max(0m, data.SaldoAnterior - data.Monto);
        var culture = new CultureInfo("es-MX");
        byte[]? logo = Decode(data.LogoBase64);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.Letter);
                page.MarginTop(26);
                page.MarginBottom(24);
                page.MarginLeft(28);
                page.MarginRight(28);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style
                    .FontSize(10.5f)
                    .FontColor(TextPrimary));

                page.Header().PaddingBottom(14).Row(row =>
                {
                    row.RelativeItem().AlignLeft().AlignMiddle().Column(left =>
                    {
                        if (logo is not null)
                            left.Item().MaxHeight(72).MaxWidth(210).Image(logo).FitArea();
                        else
                            left.Item().Text("GITOS FIESTA")
                                .FontSize(22)
                                .ExtraBold()
                                .FontColor(TealAccent);

                        left.Item().PaddingTop(4).Text($"Evento: {data.TipoEvento ?? "-"}")
                            .FontSize(9.5f)
                            .FontColor(TextMuted);
                    });

                    row.AutoItem().PaddingLeft(12).AlignRight().Column(right =>
                    {
                        right.Item().AlignRight().Text("COMPROBANTE DE ABONO")
                            .FontSize(15)
                            .Bold()
                            .FontColor(TealAccent);

                        right.Item().PaddingTop(6).AlignRight()
                            .Background(SectionHeaderBg)
                            .Border(1)
                            .BorderColor(CardBorder)
                            .CornerRadius(6)
                            .PaddingHorizontal(12)
                            .PaddingVertical(5)
                            .Text($"Folio: {data.FolioEvento ?? "-"}")
                            .FontSize(10.5f)
                            .Bold()
                            .FontColor("#0F766E");

                        right.Item().PaddingTop(6).AlignRight().Text("Fecha de emisión:")
                            .FontSize(8.5f)
                            .FontColor(TextMuted);
                        right.Item().AlignRight()
                            .Text(data.FechaPago.ToString("dd MMM yyyy HH:mm", culture))
                            .FontSize(9f)
                            .FontColor(TextMuted);
                    });
                });

                page.Content().Column(col =>
                {
                    col.Spacing(14);

                    // Tarjeta 1: Datos del cliente
                    SectionCard(col, "Datos del cliente", card =>
                    {
                        KeyValueRow(card, "Nombre:", data.NombreCliente ?? string.Empty);
                        KeyValueRow(card, "Teléfono:", data.TelefonoCliente ?? string.Empty);
                    });

                    // Tarjeta 2: Datos del evento
                    SectionCard(col, "Datos del evento", card =>
                    {
                        KeyValueRow(card, "Folio evento:", data.FolioEvento ?? string.Empty);
                        KeyValueRow(card, "Evento:", data.TipoEvento ?? string.Empty);
                        KeyValueRow(card, "Fecha:", data.FechaEvento.ToString("dd MMM yyyy", culture));
                    });

                    // Tarjeta 3: Detalle de abono
                    SectionCard(col, "Detalle de abono", card =>
                    {
                        AmountRow(card, "Saldo anterior:", FormatMoney(data.SaldoAnterior, culture), TextPrimary, isBold: false);

                        card.Item().PaddingVertical(4)
                            .Background(HighlightRowBg)
                            .CornerRadius(6)
                            .PaddingHorizontal(10)
                            .PaddingVertical(7)
                            .Row(r =>
                            {
                                r.RelativeItem().Text("Monto del abono:")
                                    .FontSize(11)
                                    .Bold()
                                    .FontColor("#0F766E");
                                r.AutoItem().Text(FormatMoney(data.Monto, culture))
                                    .FontSize(11.5f)
                                    .Bold()
                                    .FontColor("#0F766E");
                            });

                        AmountRow(card, "Saldo pendiente:", FormatMoney(saldoActual, culture), DangerRed, isBold: true);
                    });

                    // Tarjeta 4: Método de pago
                    SectionCard(col, "Método de pago", card =>
                    {
                        KeyValueRow(card, "Método:", data.MetodoPago ?? string.Empty);
                        KeyValueRow(card, "Fecha de pago:", data.FechaPago.ToString("dd/MM/yyyy HH:mm", culture));
                    });
                });

                page.Footer().PaddingTop(10).Column(footer =>
                {
                    footer.Item().Height(1).Background(CardBorder);
                    footer.Item().PaddingTop(8).Row(r =>
                    {
                        r.RelativeItem().AlignLeft().Text("Gitos Fiestas").FontSize(9f).FontColor(TextMuted);
                        r.RelativeItem().AlignCenter().Text("811 198 7387").FontSize(9f).FontColor(TextMuted);
                        r.RelativeItem().AlignRight().Text("Documento generado por Gitos Fiesta").FontSize(9f).FontColor(TextMuted);
                    });
                });
            });
        }).GeneratePdf();
    }

    private static void SectionCard(ColumnDescriptor parent, string title, Action<ColumnDescriptor> buildBody)
    {
        parent.Item()
            .Border(1)
            .BorderColor(CardBorder)
            .CornerRadius(10)
            .Background(Colors.White)
            .Padding(12)
            .Column(card =>
            {
                card.Spacing(6);

                card.Item()
                    .Background(SectionHeaderBg)
                    .CornerRadius(5)
                    .PaddingHorizontal(10)
                    .PaddingVertical(5)
                    .Text(title)
                    .FontSize(10.5f)
                    .Bold()
                    .FontColor("#0F766E");

                card.Item().PaddingTop(4).PaddingHorizontal(6).Column(buildBody);
            });
    }

    private static void KeyValueRow(ColumnDescriptor col, string label, string value)
    {
        col.Item().PaddingVertical(2).Row(row =>
        {
            row.ConstantItem(130).Text(label).FontSize(10f).FontColor(TextMuted);
            row.RelativeItem().Text(value).FontSize(10f).FontColor(TextPrimary);
        });
    }

    private static void AmountRow(ColumnDescriptor col, string label, string amount, string colorHex, bool isBold)
    {
        col.Item().PaddingVertical(3).PaddingHorizontal(10).Row(row =>
        {
            var labelText = row.RelativeItem().Text(label).FontSize(10.5f).FontColor(TextPrimary);
            var valueText = row.AutoItem().Text(amount).FontSize(10.5f).FontColor(colorHex);

            if (isBold)
            {
                labelText.Bold();
                valueText.Bold();
            }
        });
    }

    private static string FormatMoney(decimal amount, CultureInfo culture) =>
        amount.ToString("C2", culture);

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