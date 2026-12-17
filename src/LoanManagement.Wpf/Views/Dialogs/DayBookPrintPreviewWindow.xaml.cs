using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Wpf.Views.Dialogs;

public partial class DayBookPrintPreviewWindow : Window
{
    private readonly FlowDocument _document;

    public DayBookPrintPreviewWindow(
        DateOnly fromDate,
        DateOnly toDate,
        string ledgerGroupName,
        string accountName,
        DayBookReportResult report)
    {
        InitializeComponent();
        _document = BuildDocument(fromDate, toDate, ledgerGroupName, accountName, report);
        ReportViewer.Document = _document;
    }

    private static FlowDocument BuildDocument(
        DateOnly fromDate,
        DateOnly toDate,
        string ledgerGroupName,
        string accountName,
        DayBookReportResult report)
    {
        var doc = new FlowDocument
        {
            PageWidth = 820,
            PagePadding = new Thickness(28),
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 11,
            Foreground = Brushes.Black
        };

        doc.Blocks.Add(new Paragraph(new Run("DAY BOOK REPORT"))
        {
            FontSize = 17,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        });

        doc.Blocks.Add(new Paragraph(new Run(
            $"From Date: {fromDate:dd-MM-yyyy}    To Date: {toDate:dd-MM-yyyy}    Ledger Group: {ledgerGroupName}    Account Name: {accountName}"))
        {
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 14)
        });

        var table = new Table { CellSpacing = 0 };
        table.Columns.Add(new TableColumn { Width = new GridLength(76) });
        table.Columns.Add(new TableColumn { Width = new GridLength(105) });
        table.Columns.Add(new TableColumn { Width = new GridLength(105) });
        table.Columns.Add(new TableColumn { Width = new GridLength(68) });
        table.Columns.Add(new TableColumn { Width = new GridLength(100) });
        table.Columns.Add(new TableColumn { Width = new GridLength(150) });
        table.Columns.Add(new TableColumn { Width = new GridLength(80) });
        table.Columns.Add(new TableColumn { Width = new GridLength(80) });

        var headerGroup = new TableRowGroup();
        var headerRow = new TableRow { Background = new SolidColorBrush(Color.FromRgb(226, 232, 240)) };
        AddCell(headerRow, "Date", bold: true);
        AddCell(headerRow, "From A/c", bold: true);
        AddCell(headerRow, "To A/c", bold: true);
        AddCell(headerRow, "Loan No", bold: true);
        AddCell(headerRow, "Customer", bold: true);
        AddCell(headerRow, "Description", bold: true);
        AddCell(headerRow, "Debit INR", bold: true, alignRight: true);
        AddCell(headerRow, "Credit INR", bold: true, alignRight: true);
        headerGroup.Rows.Add(headerRow);
        table.RowGroups.Add(headerGroup);

        var bodyGroup = new TableRowGroup();
        var openRow = new TableRow();
        AddCell(openRow, $"{fromDate:dd-MM-yyyy}");
        AddCell(openRow, "");
        AddCell(openRow, "");
        AddCell(openRow, "");
        AddCell(openRow, "");
        AddCell(openRow, "Opening Balance", bold: true);
        AddCell(openRow, "", alignRight: true);
        AddCell(openRow, $"{report.OpeningBalance:N2}", bold: true, alignRight: true);
        bodyGroup.Rows.Add(openRow);

        foreach (var item in report.Rows)
        {
            var row = new TableRow();
            AddCell(row, $"{item.Date:dd-MM-yyyy}");
            AddCell(row, item.FromAccount);
            AddCell(row, item.ToAccount);
            AddCell(row, item.LoanNo);
            AddCell(row, item.CustomerName);
            AddCell(row, item.Description);
            AddCell(row, item.DebitAmount > 0 ? $"{item.DebitAmount:N2}" : "", alignRight: true);
            AddCell(row, item.CreditAmount > 0 ? $"{item.CreditAmount:N2}" : "", alignRight: true);
            bodyGroup.Rows.Add(row);
        }

        var closeRow = new TableRow { Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)) };
        AddCell(closeRow, "");
        AddCell(closeRow, "");
        AddCell(closeRow, "");
        AddCell(closeRow, "");
        AddCell(closeRow, "Closing Balance:", bold: true);
        AddCell(closeRow, "");
        AddCell(closeRow, $"{report.TotalDebit:N2}", bold: true, alignRight: true);
        AddCell(closeRow, $"{report.ClosingBalance:N2}", bold: true, alignRight: true);
        bodyGroup.Rows.Add(closeRow);

        table.RowGroups.Add(bodyGroup);
        doc.Blocks.Add(table);
        return doc;
    }

    private static void AddCell(TableRow row, string text, bool bold = false, bool alignRight = false)
    {
        var cell = new TableCell(new Paragraph(new Run(text))
        {
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            TextAlignment = alignRight ? TextAlignment.Right : TextAlignment.Left,
            Margin = new Thickness(0)
        })
        {
            Padding = new Thickness(4),
            BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
            BorderThickness = new Thickness(0.5)
        };
        row.Cells.Add(cell);
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() == true)
        {
            _document.PageHeight = dialog.PrintableAreaHeight;
            _document.PageWidth = dialog.PrintableAreaWidth;
            var paginator = ((IDocumentPaginatorSource)_document).DocumentPaginator;
            dialog.PrintDocument(paginator, "Day Book Report");
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
