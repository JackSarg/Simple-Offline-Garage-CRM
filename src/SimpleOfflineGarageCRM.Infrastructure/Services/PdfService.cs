using SimpleOfflineGarageCRM.Application.DTOs;
using SimpleOfflineGarageCRM.Application.Interfaces;
using SimpleOfflineGarageCRM.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace SimpleOfflineGarageCRM.Infrastructure.Services;

/// <summary>
/// Produces a deliberately low-ink, monochrome invoice based on the garage's
/// original spreadsheet layout. Unit prices and line totals are VAT-exclusive.
/// </summary>
public class PdfService : IPdfService
{
    private readonly ISettingsService _settingsService;
    private static readonly Color Black = Colors.Black;
    private static readonly Color MidGrey = Color.FromRGB(95, 95, 95);
    private static readonly Color LightGrey = Color.FromRGB(205, 205, 205);

    public PdfService(ISettingsService settingsService) => _settingsService = settingsService;

    public async Task<byte[]> GenerateInvoicePdfAsync(InvoiceDto invoice)
    {
        var settings = await _settingsService.GetSettingsAsync();
        byte[]? logoBytes = null;
        if (!string.IsNullOrWhiteSpace(settings.LogoPath) && File.Exists(settings.LogoPath))
        {
            try { logoBytes = await File.ReadAllBytesAsync(settings.LogoPath); }
            catch { logoBytes = null; }
        }

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.PageColor(Colors.White);
                page.Margin(14, Unit.Millimetre);
                page.DefaultTextStyle(t => t.FontFamily("Arial").FontSize(9).FontColor(Black));
                page.Header().Element(c => ComposeHeader(c, invoice, settings, logoBytes));
                page.Content().Element(c => ComposeContent(c, invoice, settings));
                page.Footer().Element(c => ComposeFooter(c, settings));
            });
        });

        return await Task.Run(doc.GeneratePdf);
    }

    private static void ComposeHeader(
        IContainer container,
        InvoiceDto invoice,
        BusinessSettingsDto settings,
        byte[]? logoBytes)
    {
        container.PaddingBottom(8).BorderBottom(1.2f).BorderColor(Black).Row(row =>
        {
            if (logoBytes is not null)
            {
                row.ConstantItem(18, Unit.Millimetre)
                   .PaddingRight(6)
                   .Height(12, Unit.Millimetre)
                   .Image(logoBytes)
                   .FitArea();
            }

            row.RelativeItem().Column(col =>
            {
                var title = string.IsNullOrWhiteSpace(settings.InvoiceHeaderTitle)
                    ? settings.GarageName
                    : settings.InvoiceHeaderTitle;
                var services = string.IsNullOrWhiteSpace(settings.ServiceOfferings)
                    ? "Servicing · Repairs · M.O.T.'s"
                    : settings.ServiceOfferings;
                col.Item().Text(title.ToUpperInvariant()).Bold().FontSize(20);
                col.Item().Text(services).FontSize(10);
                col.Item().PaddingTop(3).Text(BuildBusinessAddress(settings)).FontSize(8);
                col.Item().Text(BuildBusinessContact(settings)).FontSize(8);
            });

            row.ConstantItem(56, Unit.Millimetre).Column(col =>
            {
                col.Item().Text(t => { t.AlignRight(); t.Span("INVOICE").Bold().FontSize(22); });
                col.Item().Text(t => { t.AlignRight(); t.Span($"Date: {invoice.Date:dd MMMM yyyy}").FontSize(9); });
            });
        });
    }

    private static void ComposeContent(IContainer container, InvoiceDto invoice, BusinessSettingsDto settings)
    {
        container.PaddingTop(10).Column(col =>
        {
            col.Item().Element(c => DetailsSection(c, invoice));
            col.Item().PaddingTop(12).Element(c => LineItemsTable(c, invoice));
            col.Item().PaddingTop(10).Element(c => TotalsSection(c, invoice, settings));

            if (!string.IsNullOrWhiteSpace(invoice.WorkCarriedOut))
                col.Item().PaddingTop(10).Element(c => TextSection(c, "WORK CARRIED OUT", invoice.WorkCarriedOut!));

            if (!string.IsNullOrWhiteSpace(invoice.Notes))
                col.Item().PaddingTop(7).Element(c => TextSection(c, "NOTES", invoice.Notes!));
        });
    }

    private static void DetailsSection(IContainer container, InvoiceDto invoice)
    {
        container.Border(0.7f).BorderColor(Black).Padding(9).Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("CUSTOMER").Bold().FontSize(7);
                col.Item().PaddingTop(3).Text(invoice.CustomerName).Bold().FontSize(10);
                if (!string.IsNullOrWhiteSpace(invoice.CustomerAddress))
                    col.Item().Text(invoice.CustomerAddress).FontSize(8.5f);
                if (!string.IsNullOrWhiteSpace(invoice.CustomerPhone))
                    col.Item().Text($"Tel: {invoice.CustomerPhone}").FontSize(8.5f);
                if (!string.IsNullOrWhiteSpace(invoice.CustomerEmail))
                    col.Item().Text(invoice.CustomerEmail).FontSize(8.5f);
            });

            row.ConstantItem(1).Background(LightGrey);
            row.ConstantItem(8);

            row.RelativeItem().Column(col =>
            {
                col.Item().Text("VEHICLE").Bold().FontSize(7);
                col.Item().PaddingTop(3).Text(invoice.Registration).Bold().FontSize(13);
                if (!string.IsNullOrWhiteSpace(invoice.VehicleDescription))
                    col.Item().Text(invoice.VehicleDescription).FontSize(8.5f);
                if (invoice.MileageAtService is > 0)
                    col.Item().Text($"Mileage: {invoice.MileageAtService:N0} miles").FontSize(8.5f);
            });
        });
    }

    private static void LineItemsTable(IContainer container, InvoiceDto invoice)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.ConstantColumn(24, Unit.Millimetre);
                cols.RelativeColumn();
                cols.ConstantColumn(12, Unit.Millimetre);
                cols.ConstantColumn(23, Unit.Millimetre);
                cols.ConstantColumn(14, Unit.Millimetre);
                cols.ConstantColumn(23, Unit.Millimetre);
                cols.ConstantColumn(25, Unit.Millimetre);
            });

            table.Header(header =>
            {
                header.Cell().Element(c => HeaderCell(c, "TYPE"));
                header.Cell().Element(c => HeaderCell(c, "DESCRIPTION"));
                header.Cell().Element(c => HeaderCell(c, "QTY", right: true));
                header.Cell().Element(c => HeaderCell(c, "UNIT PRICE", right: true));
                header.Cell().Element(c => HeaderCell(c, "VAT %", right: true));
                header.Cell().Element(c => HeaderCell(c, "VAT", right: true));
                header.Cell().Element(c => HeaderCell(c, "TOTAL", right: true));
            });

            foreach (var item in invoice.Items)
            {
                var qty = item.Quantity % 1 == 0 ? item.Quantity.ToString("0") : item.Quantity.ToString("0.###");
                table.Cell().Element(c => DataCell(c, item.ItemType.ToString()));
                table.Cell().Element(c => DataCell(c, item.Description));
                table.Cell().Element(c => DataCell(c, qty, right: true));
                table.Cell().Element(c => DataCell(c, $"£{item.UnitPrice:N2}", right: true));
                table.Cell().Element(c => DataCell(c, $"{item.VatRate:0.##}%", right: true));
                table.Cell().Element(c => DataCell(c, $"£{item.VatAmount:N2}", right: true));
                table.Cell().Element(c => DataCell(c, $"£{item.TotalAmount:N2}", right: true));
            }
        });
    }

    private static void HeaderCell(IContainer cell, string text, bool right = false)
    {
        var c = cell.BorderBottom(1).BorderColor(Black).PaddingVertical(5).PaddingHorizontal(4);
        c.Text(t =>
        {
            if (right) t.AlignRight();
            t.Span(text).Bold().FontSize(7.5f);
        });
    }

    private static void DataCell(IContainer cell, string text, bool right = false)
    {
        var c = cell.BorderBottom(0.35f).BorderColor(LightGrey).PaddingVertical(5).PaddingHorizontal(4);
        c.Text(t =>
        {
            if (right) t.AlignRight();
            t.Span(text).FontSize(8);
        });
    }

    private static void TotalsSection(IContainer container, InvoiceDto invoice, BusinessSettingsDto settings)
    {
        container.Row(row =>
        {
            row.RelativeItem().PaddingRight(10).Column(col =>
            {
                if (invoice.PaymentMethod != PaymentMethod.Cash && HasPaymentDetails(settings))
                    col.Item().Border(0.7f).BorderColor(Black).Padding(8).Element(c => PaymentDetails(c, settings));
                col.Item().PaddingTop(5).Text(t =>
                {
                    t.Span("Payment status: ").Bold();
                    t.Span(FormatStatus(invoice.PaymentStatus));
                    if (invoice.PaymentMethod.HasValue)
                        t.Span($"  ·  {FormatMethod(invoice.PaymentMethod.Value)}");
                });
            });

            row.ConstantItem(70, Unit.Millimetre).Border(0.7f).BorderColor(Black).Padding(8).Column(col =>
            {
                var labourTotal = invoice.Items
                    .Where(item => item.ItemType == InvoiceItemType.Labour)
                    .Sum(item => item.LineTotal);
                var nonLabourSubTotal = invoice.Items
                    .Where(item => item.ItemType != InvoiceItemType.Labour)
                    .Sum(item => item.LineTotal);

                TotalsRow(col, "SUB TOTAL", nonLabourSubTotal, false);
                TotalsRow(col, "LABOUR", labourTotal, false);
                TotalsRow(col, "VAT", invoice.VatAmount, false);
                col.Item().PaddingVertical(4).LineHorizontal(0.8f).LineColor(Black);
                TotalsRow(col, "TOTAL DUE", invoice.TotalAmount, true);
            });
        });
    }

    private static bool HasPaymentDetails(BusinessSettingsDto settings) =>
        !string.IsNullOrWhiteSpace(settings.PaymentRecipientName) ||
        !string.IsNullOrWhiteSpace(settings.BacsName) ||
        !string.IsNullOrWhiteSpace(settings.BankAccountNumber) ||
        !string.IsNullOrWhiteSpace(settings.BankSortCode);

    private static void PaymentDetails(IContainer container, BusinessSettingsDto settings)
    {
        container.Column(col =>
        {
            col.Item().Text(t => { t.Span("MAKE PAYMENT TO: "); t.Span(settings.PaymentRecipientName ?? string.Empty).Bold(); });
            col.Item().Text(t => { t.Span("BACS: "); t.Span(settings.BacsName ?? string.Empty).Bold(); });
            col.Item().Text(t =>
            {
                t.Span("A/C: ");
                t.Span(settings.BankAccountNumber ?? string.Empty).Bold();
                t.Span("  SORT CODE: ");
                t.Span(settings.BankSortCode ?? string.Empty).Bold();
            });
        });
    }

    private static void TotalsRow(ColumnDescriptor col, string label, decimal value, bool bold)
    {
        col.Item().Row(row =>
        {
            row.RelativeItem().Text(t =>
            {
                var span = t.Span(label).FontSize(bold ? 10 : 8.5f);
                if (bold) span.Bold();
            });
            row.ConstantItem(28, Unit.Millimetre).Text(t =>
            {
                t.AlignRight();
                var span = t.Span($"£{value:N2}").FontSize(bold ? 10 : 8.5f);
                if (bold) span.Bold();
            });
        });
    }

    private static void TextSection(IContainer container, string heading, string text)
    {
        container.BorderTop(0.7f).BorderColor(Black).PaddingTop(5).Column(col =>
        {
            col.Item().Text(heading).Bold().FontSize(7);
            col.Item().PaddingTop(2).Text(text).FontSize(8.5f);
        });
    }

    private static void ComposeFooter(IContainer container, BusinessSettingsDto settings)
    {
        container.PaddingTop(6).BorderTop(0.7f).BorderColor(Black).PaddingTop(5).Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("PAYMENTS MUST BE PAID WITHIN 10 DAYS OF RECEIVING INVOICE.").Bold().FontSize(7.5f);
                col.Item().Text("Vehicles are left at the owner's risk.").FontSize(7.5f).FontColor(MidGrey);
                if (!string.IsNullOrWhiteSpace(settings.VatNumber))
                    col.Item().Text($"VAT Reg NO. {settings.VatNumber}").FontSize(7.5f).FontColor(MidGrey);
            });
            row.ConstantItem(35, Unit.Millimetre).AlignBottom().Text(t =>
            {
                t.AlignRight();
                t.Span("Page ").FontSize(7.5f);
                t.CurrentPageNumber().FontSize(7.5f);
                t.Span(" of ").FontSize(7.5f);
                t.TotalPages().FontSize(7.5f);
            });
        });
    }

    private static string FormatStatus(PaymentStatus status) => status switch
    {
        PaymentStatus.PartiallyPaid => "Part paid",
        _ => status.ToString()
    };

    private static string FormatMethod(PaymentMethod method) => method switch
    {
        PaymentMethod.BankTransfer => "Bank transfer",
        _ => method.ToString()
    };

    private static string BuildBusinessAddress(BusinessSettingsDto settings)
    {
        var address = string.Join(", ", new[]
        {
            settings.AddressLine1,
            settings.AddressLine2,
            settings.Town,
            settings.County,
            settings.Postcode
        }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return address;
    }

    private static string BuildBusinessContact(BusinessSettingsDto settings)
    {
        var contact = string.Join("    ", new[]
        {
            string.IsNullOrWhiteSpace(settings.PhoneNumber) ? null : $"Tel: {settings.PhoneNumber}",
            string.IsNullOrWhiteSpace(settings.MobileNumber) ? null : $"Mobile: {settings.MobileNumber}"
        }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return contact;
    }
}
