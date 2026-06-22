using Check.SPort.Domain.Enumerators;
using static Check.SPort.Domain.Helper.BaseProtocolParse;

namespace Check.SPort.Domain.Models
{
    public sealed class XonXoffPreviewParser
    {
        public ReceiptPreviewResult Parse(string payload)
        {
            var builder = new ReceiptPreviewBuilder();
            var pending = new XonXoffPendingFields();
            var text = payload.Replace("\r\n", "\n").Replace('\r', '\n');
            var i = 0;

            while (i < text.Length)
            {
                var current = text[i];

                if (char.IsWhiteSpace(current))
                {
                    i++;
                    continue;
                }

                if (IsQuote(current))
                {
                    var quotedText = ReadQuotedText(text, ref i);
                    if (pending.DocumentReferenceTarget == PendingDocumentReferenceTarget.Invoice)
                    {
                        builder.SetInvoiceNumber(quotedText);
                        pending.DocumentReferenceTarget = PendingDocumentReferenceTarget.None;
                        continue;
                    }

                    if (pending.DocumentReferenceTarget == PendingDocumentReferenceTarget.CreditNote)
                    {
                        builder.SetCreditNoteNumber(quotedText);
                        pending.DocumentReferenceTarget = PendingDocumentReferenceTarget.None;
                        continue;
                    }

                    pending.Description = quotedText;
                    continue;
                }

                pending.DocumentReferenceTarget = PendingDocumentReferenceTarget.None;

                if (char.IsDigit(current))
                {
                    var numeric = ReadNumericToken(text, ref i);

                    if (i < text.Length && text[i] == '*')
                    {
                        pending.QuantityOrPercent = ParseDecimal(numeric);
                        i++;
                        continue;
                    }

                    if (i < text.Length && text[i] == 'H')
                    {
                        pending.Value = ParseImplicitAmount(numeric);
                        i++;
                        continue;
                    }

                    if (i < text.Length && text[i] == '%')
                    {
                        var lineNumber = numeric == "2" ? "seconda" : "prima";
                        builder.AddAction($"Messaggio display cliente ({lineNumber} riga)");
                        pending.Reset();
                        i++;
                        continue;
                    }

                    if (i < text.Length && char.IsLetter(text[i]))
                    {
                        var terminator = text[i++];
                        ProcessTerminator(terminator, numeric, pending, builder);
                        continue;
                    }

                    builder.AddDiagnostic($"Dato XON/XOFF non usato: {numeric}");
                    continue;
                }

                if (current == '=')
                {
                    builder.AddSubtotal();
                    pending.Reset();
                    i++;
                    continue;
                }

                if (current == '#')
                {
                    builder.AddAction("Codice numerico non sommante");
                    pending.Reset();
                    i++;
                    continue;
                }

                if (current == '@')
                {
                    builder.AddTextLine(string.IsNullOrWhiteSpace(pending.Description) ? "Messaggio alfanumerico" : pending.Description);
                    pending.Reset();
                    i++;
                    continue;
                }

                if (current == 'H')
                {
                    i++;
                    continue;
                }

                if (char.IsLetter(current))
                {
                    i++;
                    ProcessTerminator(current, string.Empty, pending, builder);
                    continue;
                }

                builder.AddDiagnostic($"Carattere XON/XOFF ignorato: {current}");
                i++;
            }

            return builder.Build();
        }

        private static void ProcessTerminator(char terminator, string prefix, XonXoffPendingFields pending, ReceiptPreviewBuilder builder)
        {
            switch (terminator)
            {
                case 'R':
                    AddSale("REPARTO", prefix, pending, builder);
                    break;
                case 'P':
                    AddSale("PLU", prefix, pending, builder);
                    break;
                case 'T':
                    AddXonXoffPayment(prefix, pending, builder);
                    break;
                case 'M':
                    AddModifier(prefix, pending, builder);
                    break;
                case 'a':
                    builder.AddAction("Apertura cassetto");
                    pending.Reset();
                    break;
                case 'j':
                    builder.AddAction("Apertura scontrino non fiscale");
                    pending.Reset();
                    break;
                case 'k':
                    builder.AddAction("Annullo scontrino");
                    pending.Reset();
                    break;
                case 'J':
                    builder.CloseNonFiscalDocument();
                    pending.Reset();
                    break;
                case 'K':
                    builder.AddAction("Cancella / annulla comando");
                    pending.Reset();
                    break;
                case 'Y':
                    builder.AddAction("Controllo transazione alla tastiera");
                    pending.Reset();
                    break;
                case 'O':
                    builder.AddAction(string.IsNullOrWhiteSpace(prefix) ? "Selezione operatore" : $"Selezione operatore {prefix}");
                    pending.Reset();
                    break;
                case 'C':
                    builder.AddAction("Richiamo cliente");
                    pending.Reset();
                    break;
                case 'D':
                    builder.AddAction("Imposta data/ora");
                    pending.Reset();
                    break;
                case 'F':
                case 'f':
                    builder.AddAction($"{prefix}{terminator} - report / azzeramento");
                    pending.Reset();
                    break;
                case 'w':
                    builder.AddAction($"{prefix}w - dump memoria");
                    pending.Reset();
                    break;
                case 'Z':
                    builder.AddAction($"{prefix}Z - barcode / QR code");
                    pending.Reset();
                    break;
                default:
                    builder.AddAction($"{prefix}{terminator} - comando XON/XOFF non visualizzato come riga scontrino");
                    pending.Reset();
                    break;
            }
        }

        private static void AddSale(string kind, string prefix, XonXoffPendingFields pending, ReceiptPreviewBuilder builder)
        {
            var id = string.IsNullOrWhiteSpace(prefix) ? "01" : prefix.PadLeft(2, '0');
            var label = string.IsNullOrWhiteSpace(pending.Description) ? $"{kind} {id}" : pending.Description;
            var quantity = pending.QuantityOrPercent ?? 1m;

            if (!pending.Value.HasValue)
            {
                builder.AddOperation(label, null);
                builder.AddDiagnostic($"{label}: prezzo prefissato non disponibile nella preview.");
                pending.Reset();
                return;
            }

            var amount = pending.Value.Value * quantity;
            if (pending.ReverseNext)
            {
                builder.AddTextLine("STORNO");
                amount *= -1m;
            }

            builder.AddOperation(label, amount, quantity == 1m ? null : $"{FormatQuantity(quantity)} x {FormatAmount(pending.Value.Value)}");
            pending.Reset();
        }

        private static void AddXonXoffPayment(string prefix, XonXoffPendingFields pending, ReceiptPreviewBuilder builder)
        {
            var code = string.IsNullOrWhiteSpace(prefix) ? "1" : prefix;
            var amount = pending.Value;
            if (builder.AddPayment(PaymentLabelForCode(code), amount, PaymentCategoryForCode(code)))
            {
                builder.CloseDocumentAndPrepareNext();
            }

            pending.Reset();
        }

        private static void AddModifier(string prefix, XonXoffPendingFields pending, ReceiptPreviewBuilder builder)
        {
            switch (prefix)
            {
                case "0":
                    builder.AddAction("Storno prossima vendita");
                    pending.ReverseNext = true;
                    break;
                case "1":
                    builder.AddPercentageAdjustment("Sconto articolo", pending.QuantityOrPercent, false, false);
                    pending.Reset();
                    break;
                case "2":
                    builder.AddPercentageAdjustment("Sconto subtotale", pending.QuantityOrPercent, false, true);
                    pending.Reset();
                    break;
                case "3":
                    builder.AddValueAdjustment("Sconto articolo", pending.Value, false);
                    pending.Reset();
                    break;
                case "4":
                    builder.AddValueAdjustment("Sconto subtotale", pending.Value, false);
                    pending.Reset();
                    break;
                case "5":
                    builder.AddPercentageAdjustment("Maggiorazione articolo", pending.QuantityOrPercent, true, false);
                    pending.Reset();
                    break;
                case "6":
                    builder.AddPercentageAdjustment("Maggiorazione subtotale", pending.QuantityOrPercent, true, true);
                    pending.Reset();
                    break;
                case "7":
                    builder.AddValueAdjustment("Maggiorazione articolo", pending.Value, true);
                    pending.Reset();
                    break;
                case "8":
                    builder.AddValueAdjustment("Maggiorazione subtotale", pending.Value, true);
                    pending.Reset();
                    break;
                case "10":
                    builder.AddValueAdjustment("Cauzione", pending.Value, false);
                    pending.Reset();
                    break;
                case "16":
                    builder.AddValueAdjustment("GIA' PAGATO", pending.Value, false);
                    pending.Reset();
                    break;
                case "101":
                    var invoiceNumber = pending.Description;
                    builder.BeginInvoiceDocument(invoiceNumber);
                    pending.Reset();
                    if (string.IsNullOrWhiteSpace(invoiceNumber))
                    {
                        pending.DocumentReferenceTarget = PendingDocumentReferenceTarget.Invoice;
                    }

                    break;
                case "102":
                    var creditNoteNumber = pending.Description;
                    builder.BeginCreditNoteDocument(creditNoteNumber);
                    pending.Reset();
                    if (string.IsNullOrWhiteSpace(creditNoteNumber))
                    {
                        pending.DocumentReferenceTarget = PendingDocumentReferenceTarget.CreditNote;
                    }

                    break;
                case "104":
                    builder.BeginReturnDocument(pending.Description);
                    pending.Reset();
                    break;
                case "105":
                    builder.BeginCancellationDocument(pending.Description);
                    pending.Reset();
                    break;
                case "106":
                    builder.BeginReturnDocument(pending.Description, true);
                    pending.Reset();
                    break;
                case "107":
                    builder.BeginCancellationDocument(pending.Description, true);
                    pending.Reset();
                    break;
                default:
                    builder.AddAction($"{prefix}M - modificatore non calcolato nella preview");
                    pending.Reset();
                    break;
            }
        }
    }
}
