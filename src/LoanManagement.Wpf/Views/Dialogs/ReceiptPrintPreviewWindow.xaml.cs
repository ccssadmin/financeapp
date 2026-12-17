using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using LoanManagement.Domain.Entities;

namespace LoanManagement.Wpf.Views.Dialogs;

public partial class ReceiptPrintPreviewWindow : Window
{
    private readonly FlowDocument _document;

    public ReceiptPrintPreviewWindow(Receipt receipt)
    {
        InitializeComponent();
        _document = BuildReceiptDocument(receipt);
        ReceiptViewer.Document = _document;
    }

    private static FlowDocument BuildReceiptDocument(Receipt receipt)
    {
        var doc = new FlowDocument
        {
            PageWidth = 520,
            PagePadding = new Thickness(28),
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 12,
            Foreground = Brushes.Black
        };

        var title = new Paragraph(new Run("LOAN PAYMENT RECEIPT"))
        {
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        };
        doc.Blocks.Add(title);

        var subTitle = new Paragraph(new Run($"Receipt No: {receipt.ReceiptNo}   |   Date: {receipt.PaymentDate:dd-MM-yyyy}"))
        {
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 16)
        };
        doc.Blocks.Add(subTitle);

        var table = new Table { CellSpacing = 0 };
        table.Columns.Add(new TableColumn { Width = new GridLength(190) });
        table.Columns.Add(new TableColumn { Width = new GridLength(270) });

        var group = new TableRowGroup();
        AddRow(group, "Customer ID", receipt.ReceiptCustomerId);
        AddRow(group, "Customer Name", receipt.ReceiptCustomerName);
        AddRow(group, "Mobile", string.IsNullOrWhiteSpace(receipt.ReceiptCustomerMobile) ? "-" : receipt.ReceiptCustomerMobile);
        AddRow(group, "Address", receipt.ReceiptCustomerAddress);
        AddRow(group, "Loan No", receipt.ReceiptLoanNo);
        AddRow(group, "Plan", receipt.ReceiptPlanName);
        AddRow(group, "Loan Amount", $"{receipt.ReceiptLoanAmount:N2}");
        AddRow(group, "Previous Paid Amount", $"{receipt.PreviousPaidAmount:N2}");
        AddRow(group, "Payment Mode", receipt.PaymentMode);
        AddRow(group, "CASH Paid", $"{receipt.CashAmount:N2}");
        AddRow(group, "GPAY Paid", $"{receipt.GpayAmount:N2}");
        AddRow(group, "BANK Paid", $"{receipt.BankAmount:N2}");
        AddRow(group, "Installment Paid", $"{receipt.InstallmentPaidAmount:N2}");
        AddRow(group, "Late Fee", $"{receipt.LateFee:N2}");
        AddRow(group, "Total Collected", $"{receipt.TotalAmount:N2}", bold: true);
        AddRow(group, "Pending Balance After Payment", $"{receipt.BalanceAfterPayment:N2}", bold: true);
        if (!string.IsNullOrWhiteSpace(receipt.Remarks))
        {
            AddRow(group, "Remarks", receipt.Remarks);
        }

        table.RowGroups.Add(group);
        doc.Blocks.Add(table);

        var footer = new Paragraph(new Run($"Generated on: {receipt.CreatedAt.ToLocalTime():dd-MM-yyyy HH:mm}"))
        {
            FontSize = 10,
            Foreground = Brushes.DimGray,
            Margin = new Thickness(0, 20, 0, 0),
            TextAlignment = TextAlignment.Right
        };
        doc.Blocks.Add(footer);

        return doc;
    }

    private static void AddRow(TableRowGroup group, string label, string value, bool bold = false)
    {
        var row = new TableRow();
        var borderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225));
        var thickness = new Thickness(0, 0, 0, 1);

        var leftCell = new TableCell(new Paragraph(new Run(label))
        {
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0)
        })
        {
            Padding = new Thickness(6),
            BorderBrush = borderBrush,
            BorderThickness = thickness
        };

        var rightCell = new TableCell(new Paragraph(new Run(value))
        {
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            Margin = new Thickness(0)
        })
        {
            Padding = new Thickness(6),
            BorderBrush = borderBrush,
            BorderThickness = thickness
        };

        row.Cells.Add(leftCell);
        row.Cells.Add(rightCell);
        group.Rows.Add(row);
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        var printDialog = new PrintDialog();
        if (printDialog.ShowDialog() == true)
        {
            _document.PageHeight = printDialog.PrintableAreaHeight;
            _document.PageWidth = printDialog.PrintableAreaWidth;
            var paginator = ((IDocumentPaginatorSource)_document).DocumentPaginator;
            printDialog.PrintDocument(paginator, "Loan Payment Receipt");
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
