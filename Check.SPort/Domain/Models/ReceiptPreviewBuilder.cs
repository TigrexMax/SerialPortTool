using Check.SPort.Domain.Enumerators;
using System;
using System.Collections.Generic;
using System.Globalization;
using static Check.SPort.Domain.Helper.BaseProtocolParse;

namespace Check.SPort.Domain.Models
{
    public sealed class ReceiptPreviewBuilder
    {
        private const int ReceiptWidth = 42;
        private const string DefaultDocumentTitle = "DOCUMENTO COMMERCIALE";
        private readonly List<string> _lines = [];
        private readonly List<string> _diagnostics = [];
        private string _documentTitle = DefaultDocumentTitle;
        private string _documentReason;
        private string _documentReference;
        private int _documentReferenceInsertIndex = -1;
        private int _documentReferenceLineIndex = -1;
        private bool _hasReceiptHeader;
        private bool _hasAnyContent;
        private bool _totalPrinted;
        private bool _summaryPrinted;
        private bool _needsDocumentSeparator;
        private bool _hasUnknownAmount;
        private decimal _total;
        private decimal _paid;
        private decimal _unpaid;

        public decimal? LastItemAmount { get; private set; }
        public bool HasOpenDocument => _hasReceiptHeader;

        public void AddCustomOperation(string command, string type, string description, decimal? amount, decimal quantity = 1m)
        {
            var label = string.IsNullOrWhiteSpace(description) ? CustomOperationLabel(type) : description.Trim();

            if (amount.HasValue && command == "3301" && IsCustomPercentageType(type))
            {
                var percent = amount.Value;
                var baseAmount = LastItemAmount ?? _total;
                var adjustment = Math.Round(baseAmount * percent / 100m, 2);
                AddOperation($"{label} ({FormatQuantity(percent)}%)", IsPositiveCustomType(type) ? adjustment : -adjustment);
                return;
            }

            decimal? signedAmount = amount.HasValue ? ApplyCustomSign(type, amount.Value) : null;
            var detail = quantity == 1m || !amount.HasValue ? null : $"{FormatQuantity(quantity)} x {FormatAmount(amount.Value)}";
            AddOperation(label, signedAmount.HasValue ? signedAmount.Value * quantity : null, detail);
        }

        public void AddOperation(string label, decimal? amount, string detail = null)
        {
            EnsureReceiptHeader();
            _hasAnyContent = true;

            if (!string.IsNullOrWhiteSpace(detail))
            {
                _lines.Add(FitLine(label));
                _lines.Add(FormatLine(detail, amount));
            }
            else
            {
                _lines.Add(FormatLine(label, amount));
            }

            if (amount.HasValue)
            {
                _total += amount.Value;
                LastItemAmount = amount.Value;
            }
            else
            {
                _hasUnknownAmount = true;
                LastItemAmount = null;
            }
        }

        public bool AddPayment(string label, decimal? amount, PaymentCategory category)
        {
            EnsureReceiptHeader();
            PrintTotalIfNeeded();

            var paymentAmount = amount;
            if (!paymentAmount.HasValue || paymentAmount.Value == 0m)
            {
                paymentAmount = _hasUnknownAmount ? null : Math.Max(0m, _total - _paid - _unpaid);
            }

            _lines.Add(FormatLine(label, paymentAmount));

            if (paymentAmount.HasValue && category == PaymentCategory.Unpaid)
            {
                _unpaid += paymentAmount.Value;
            }
            else if (paymentAmount.HasValue)
            {
                _paid += paymentAmount.Value;
            }

            _hasAnyContent = true;
            return _hasUnknownAmount ? !paymentAmount.HasValue : _total - _paid - _unpaid <= 0m;
        }

        public void AddSubtotal()
        {
            EnsureReceiptHeader();
            _lines.Add(new string('-', ReceiptWidth));
            _lines.Add(FormatLine("SUBTOTALE", CurrentTotal));
            _hasAnyContent = true;
        }

        public void AddTextLine(string text)
        {
            EnsureReceiptHeader();
            _lines.Add(FitLine(text));
            _hasAnyContent = true;
        }

        public void AddPercentageAdjustment(string label, decimal? percent, bool positive, bool subtotal)
        {
            if (!percent.HasValue)
            {
                AddDiagnostic($"{label}: percentuale non trovata.");
                return;
            }

            var baseAmount = subtotal ? CurrentTotal : LastItemAmount;
            if (!baseAmount.HasValue)
            {
                AddOperation($"{label} {FormatQuantity(percent.Value)}%", null);
                AddDiagnostic($"{label}: base importo non disponibile nella preview.");
                return;
            }

            var amount = Math.Round(baseAmount.Value * percent.Value / 100m, 2);
            AddOperation($"{label} {FormatQuantity(percent.Value)}%", positive ? amount : -amount);
        }

        public void AddValueAdjustment(string label, decimal? amount, bool positive)
        {
            if (!amount.HasValue)
            {
                AddDiagnostic($"{label}: importo non trovato.");
                return;
            }

            AddOperation(label, positive ? amount.Value : -amount.Value);
        }

        public void BeginSalesDocument()
        {
            BeginDocument(DefaultDocumentTitle, null, null);
        }

        public void BeginInvoiceDocument(string number)
        {
            BeginDocument("FATTURA", null, FormatInvoiceNumber(number));
        }

        public void BeginCreditNoteDocument(string number)
        {
            BeginDocument("NOTA DI CREDITO", null, FormatCreditNoteNumber(number));
        }

        public void BeginInvoiceCancellationDocument()
        {
            BeginDocument("FATTURA", "ANNULLAMENTO", null);
        }

        public void BeginReturnDocument(string reference, bool special = false)
        {
            BeginDocument(DefaultDocumentTitle, special ? "EMESSO PER RESO SPECIALE" : "EMESSO PER RESO MERCE", FormatDocumentReference(reference));
        }

        public void BeginCancellationDocument(string reference, bool special = false)
        {
            BeginDocument(DefaultDocumentTitle, special ? "EMESSO PER ANNULLAMENTO SPECIALE" : "EMESSO PER ANNULLAMENTO", FormatDocumentReference(reference));
        }

        public void BeginSpecialDocument(string title)
        {
            BeginDocument(title, null, null);
        }

        public void SetInvoiceNumber(string number)
        {
            SetDocumentReferenceLine(FormatInvoiceNumber(number));
        }

        public void SetCreditNoteNumber(string number)
        {
            SetDocumentReferenceLine(FormatCreditNoteNumber(number));
        }

        private void BeginDocument(string title, string reason, string reference)
        {
            if (_hasReceiptHeader)
            {
                AddDiagnostic($"{title}: tipo documento ricevuto a documento gia' iniziato.");
                return;
            }

            _documentTitle = string.IsNullOrWhiteSpace(title) ? DefaultDocumentTitle : title;
            _documentReason = reason;
            _documentReference = reference;
            EnsureReceiptHeader();
            _hasAnyContent = true;
        }

        public void AddAction(string text)
        {
            if (!_hasAnyContent)
            {
                _lines.Add("COMANDI / AZIONI");
                _lines.Add(new string('-', ReceiptWidth));
            }

            _lines.Add(FitLine($"> {text}"));
            _hasAnyContent = true;
        }

        public void CloseDocument()
        {
            EnsureReceiptHeader();
            PrintTotalIfNeeded();
            PrintPaymentSummary();
            _lines.Add(string.Empty);
            _lines.Add(FitLine(DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)));
            _lines.Add(FitLine("<matricola fiscale>"));
            _hasAnyContent = true;
        }

        public void CloseDocumentAndPrepareNext()
        {
            CloseDocument();
            ResetOpenDocument();
        }

        public void CloseNonFiscalDocument()
        {
            AddTextLine("NON FISCALE");
            AddAction("Chiusura documento non fiscale");
        }

        public void AddDiagnostic(string diagnostic)
        {
            _diagnostics.Add(diagnostic);
        }

        public ReceiptPreviewResult Build()
        {
            if (!_hasAnyContent)
            {
                _lines.Add("Nessun comando visualizzabile.");
            }
            else if (_hasReceiptHeader && !_totalPrinted)
            {
                _lines.Add(new string('-', ReceiptWidth));
                _lines.Add(FormatLine("TOTALE PARZIALE", CurrentTotal));
            }
            else if (_hasReceiptHeader && !_summaryPrinted)
            {
                PrintPaymentSummary();
            }

            return new ReceiptPreviewResult(_lines, _diagnostics);
        }

        private void EnsureReceiptHeader()
        {
            if (_hasReceiptHeader)
            {
                return;
            }

            if (_needsDocumentSeparator && _lines.Count > 0)
            {
                _lines.Add(string.Empty);
                _needsDocumentSeparator = false;
            }

            _lines.Add(Center(_documentTitle));
            if (!string.IsNullOrWhiteSpace(_documentReason))
            {
                _lines.Add(Center(_documentReason));
            }

            _lines.Add(Center("ANTEPRIMA"));
            _documentReferenceInsertIndex = _lines.Count;
            if (!string.IsNullOrWhiteSpace(_documentReference))
            {
                _documentReferenceLineIndex = _lines.Count;
                _lines.Add(FitLine(_documentReference));
            }

            _lines.Add(string.Empty);
            _lines.Add(FormatLine("DESCRIZIONE", "IMPORTO"));
            _lines.Add(new string('-', ReceiptWidth));
            _hasReceiptHeader = true;
        }

        private void PrintTotalIfNeeded()
        {
            if (_totalPrinted)
            {
                return;
            }

            _lines.Add(new string('-', ReceiptWidth));
            _lines.Add(FormatLine("TOTALE COMPLESSIVO", CurrentTotal));
            _totalPrinted = true;
        }

        private void PrintPaymentSummary()
        {
            if (_summaryPrinted)
            {
                return;
            }

            var change = _hasUnknownAmount ? 0m : Math.Max(0m, _paid + _unpaid - _total);

            if (_unpaid > 0m)
            {
                _lines.Add(FormatLine("NON RISCOSSO", _unpaid));
            }

            if (change > 0m)
            {
                _lines.Add(FormatLine("RESTO", change));
            }

            _lines.Add(FormatLine("IMPORTO PAGATO", _hasUnknownAmount ? null : Math.Min(_total, _paid)));
            _summaryPrinted = true;
        }

        private void ResetOpenDocument()
        {
            _documentTitle = DefaultDocumentTitle;
            _documentReason = null;
            _documentReference = null;
            _documentReferenceInsertIndex = -1;
            _documentReferenceLineIndex = -1;
            _hasReceiptHeader = false;
            _totalPrinted = false;
            _summaryPrinted = false;
            _needsDocumentSeparator = true;
            _hasUnknownAmount = false;
            _total = 0m;
            _paid = 0m;
            _unpaid = 0m;
            LastItemAmount = null;
        }

        private decimal? CurrentTotal => _hasUnknownAmount ? null : _total;

        private void SetDocumentReferenceLine(string reference)
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                return;
            }

            _documentReference = reference;
            if (!_hasReceiptHeader)
            {
                return;
            }

            if (_documentReferenceLineIndex >= 0)
            {
                _lines[_documentReferenceLineIndex] = FitLine(_documentReference);
                return;
            }

            if (_documentReferenceInsertIndex >= 0)
            {
                _documentReferenceLineIndex = _documentReferenceInsertIndex;
                _lines.Insert(_documentReferenceInsertIndex, FitLine(_documentReference));
            }
        }

        private static string FormatDocumentReference(string reference)
        {
            return string.IsNullOrWhiteSpace(reference) ? null : $"RIF. {reference.Trim()}";
        }

        private static string FormatInvoiceNumber(string number)
        {
            return string.IsNullOrWhiteSpace(number) ? null : $"FATTURA N. {number.Trim()}";
        }

        private static string FormatCreditNoteNumber(string number)
        {
            return string.IsNullOrWhiteSpace(number) ? null : $"NOTA CREDITO N. {number.Trim()}";
        }

        private static string FormatLine(string left, decimal? amount)
        {
            return FormatLine(left, amount.HasValue ? FormatAmount(amount.Value) : "?");
        }

        private static string FormatLine(string left, string right)
        {
            left ??= string.Empty;
            right ??= string.Empty;

            var maxLeft = Math.Max(0, ReceiptWidth - right.Length - 1);
            var fittedLeft = left.Length > maxLeft ? left[..maxLeft] : left;
            return $"{fittedLeft.PadRight(maxLeft)} {right}";
        }

        private static string FitLine(string text)
        {
            text ??= string.Empty;
            return text.Length <= ReceiptWidth ? text : text[..ReceiptWidth];
        }

        private static string Center(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length >= ReceiptWidth)
            {
                return FitLine(text);
            }

            return text.PadLeft((ReceiptWidth + text.Length) / 2).PadRight(ReceiptWidth);
        }
    }
}
