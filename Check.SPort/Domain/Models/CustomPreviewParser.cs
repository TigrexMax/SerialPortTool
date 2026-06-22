using Check.SPort.Domain.Enumerators;
using System;
using System.Collections.Generic;
using System.Linq;
using static Check.SPort.Domain.Helper.BaseProtocolParse;

namespace Check.SPort.Domain.Models
{
    public sealed class CustomPreviewParser
    {
        public ReceiptPreviewResult Parse(string payload)
        {
            var builder = new ReceiptPreviewBuilder();

            foreach (var rawLine in SplitLines(payload))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (line.Length < 4 || !line.Take(4).All(char.IsDigit))
                {
                    builder.AddDiagnostic($"Comando Custom non riconosciuto: {line}");
                    continue;
                }

                ParseCommand(line, builder);
            }

            return builder.Build();
        }

        private static void ParseCommand(string line, ReceiptPreviewBuilder builder)
        {
            var code = line[..4];
            var tokens = SplitTokens(line);

            try
            {
                switch (code)
                {
                    case "3001":
                        ParseOperation3001(line, tokens, builder);
                        break;
                    case "3101":
                        ParseOperation3101(line, tokens, builder);
                        break;
                    case "3301":
                        ParseOperation3301(line, tokens, builder);
                        break;
                    case "3002":
                        ParseTextLine(line, tokens, 4, "Riga aggiuntiva", builder);
                        break;
                    case "3003":
                        builder.AddSubtotal();
                        break;
                    case "3004":
                    case "3005":
                    case "3006":
                        ParsePayment3004(line, tokens, code, builder);
                        break;
                    case "3007":
                        ParsePayment3007(line, tokens, builder);
                        break;
                    case "3008":
                        ParseTextLine(line, tokens, 4, "Riga pagamento", builder);
                        break;
                    case "3010":
                        ParseTextLine(line, tokens, 4, "Riga fissa", builder);
                        break;
                    case "3011":
                        builder.CloseDocumentAndPrepareNext();
                        break;
                    case "3012":
                        ParseTextLine(line, tokens, 4, "Riga cortesia", builder);
                        break;
                    case "3013":
                    case "3014":
                    case "3015":
                        builder.AddAction("Taglio / espulsione scontrino");
                        break;
                    case "4001":
                        ParseSpecialDocumentOpen(line, tokens, builder);
                        break;
                    case "4002":
                        builder.AddAction("Stampa intestazione documento non fiscale");
                        break;
                    case "4003":
                        ParseNonFiscalTextLine(line, tokens, builder);
                        break;
                    case "4004":
                        builder.CloseNonFiscalDocument();
                        break;
                    case "4006":
                        if (builder.HasOpenDocument)
                        {
                            builder.CloseDocumentAndPrepareNext();
                        }
                        else
                        {
                            builder.AddAction("Chiusura fattura");
                        }

                        break;
                    case "4008":
                        builder.BeginInvoiceCancellationDocument();
                        builder.AddTextLine("ANNULLA FATTURA");
                        builder.CloseDocumentAndPrepareNext();
                        break;
                    case "7101":
                        ParseRtDocument7101(line, tokens, builder);
                        break;
                    case "7102":
                        ParseRtDocument7102(line, tokens, builder);
                        break;
                    default:
                        builder.AddAction($"{code} - comando non visualizzato come riga scontrino");
                        break;
                }
            }
            catch (Exception ex)
            {
                builder.AddDiagnostic($"{code}: impossibile interpretare il comando ({ex.Message}).");
            }
        }

        private static void ParseOperation3001(string line, IReadOnlyList<string> tokens, ReceiptPreviewBuilder builder)
        {
            if (IsSpacedCustomCommand(line, tokens))
            {
                var type = tokens.ElementAtOrDefault(1);
                var amountIndex = FindLastAmountTokenIndex(tokens);
                var description = JoinTokens(tokens, 3, amountIndex - 1);
                var amount = amountIndex > 0 ? ParseImplicitAmount(tokens[amountIndex]) : null;
                builder.AddCustomOperation("3001", type, description, amount);
                return;
            }

            var typeCompact = Read(line, 4, 1);
            if (!TryReadCompactLength(line, 5, "3001", builder, out var length))
            {
                return;
            }

            if (!HasCompactPayload(line, 7, length, "3001", builder))
            {
                return;
            }

            var descriptionCompact = Read(line, 7, length);
            var amountCompact = ParseImplicitAmount(Read(line, 7 + length, 9));
            builder.AddCustomOperation("3001", typeCompact, descriptionCompact, amountCompact);
        }

        private static void ParseOperation3101(string line, IReadOnlyList<string> tokens, ReceiptPreviewBuilder builder)
        {
            if (IsSpacedCustomCommand(line, tokens))
            {
                var type = tokens.ElementAtOrDefault(1);
                var amountIndex = FindLastAmountTokenIndex(tokens);
                var description = JoinTokens(tokens, 4, amountIndex - 1);
                var amount = amountIndex > 0 ? ParseImplicitAmount(tokens[amountIndex]) : null;
                builder.AddCustomOperation("3101", type, description, amount);
                return;
            }

            var typeCompact = Read(line, 4, 1);
            if (!TryReadCompactLength(line, 7, "3101", builder, out var length))
            {
                return;
            }

            if (!HasCompactPayload(line, 9, length, "3101", builder))
            {
                return;
            }

            var descriptionCompact = Read(line, 9, length);
            var amountCompact = ParseImplicitAmount(Read(line, 9 + length, 9));
            builder.AddCustomOperation("3101", typeCompact, descriptionCompact, amountCompact);
        }

        private static void ParseOperation3301(string line, IReadOnlyList<string> tokens, ReceiptPreviewBuilder builder)
        {
            if (IsSpacedCustomCommand(line, tokens))
            {
                var type = tokens.ElementAtOrDefault(1);
                var quantity = ParseCustomQuantity(tokens.ElementAtOrDefault(2));
                var amountIndex = FindLastAmountTokenIndex(tokens);
                var description = JoinTokens(tokens, 5, amountIndex - 1);
                var amount = amountIndex > 0 ? ParseImplicitAmount(tokens[amountIndex]) : null;
                builder.AddCustomOperation("3301", type, description, amount, quantity);
                return;
            }

            var typeCompact = Read(line, 4, 1);
            var quantityCompact = ParseCustomQuantity(Read(line, 5, 9));
            if (!TryReadCompactLength(line, 17, "3301", builder, out var length))
            {
                return;
            }

            if (!HasCompactPayload(line, 19, length, "3301", builder))
            {
                return;
            }

            var descriptionCompact = Read(line, 19, length);
            var amountCompact = ParseImplicitAmount(Read(line, 19 + length, 9));
            builder.AddCustomOperation("3301", typeCompact, descriptionCompact, amountCompact, quantityCompact);
        }

        private static void ParsePayment3004(string line, IReadOnlyList<string> tokens, string code, ReceiptPreviewBuilder builder)
        {
            if (IsSpacedCustomCommand(line, tokens))
            {
                var amountIndex = FindLastAmountTokenIndex(tokens);
                var description = JoinTokens(tokens, 2, amountIndex - 1);
                var amount = amountIndex > 0 ? ParseImplicitAmount(tokens[amountIndex]) : null;
                builder.AddPayment(string.IsNullOrWhiteSpace(description) ? PaymentLabelForCustomCommand(code) : description, amount, PaymentCategory.Paid);
                return;
            }

            if (!TryReadCompactLength(line, 4, code, builder, out var length))
            {
                return;
            }

            if (!HasCompactPayload(line, 6, length, code, builder))
            {
                return;
            }

            var descriptionCompact = Read(line, 6, length);
            var amountCompact = ParseImplicitAmount(Read(line, 6 + length, 9));
            builder.AddPayment(string.IsNullOrWhiteSpace(descriptionCompact) ? PaymentLabelForCustomCommand(code) : descriptionCompact, amountCompact, PaymentCategory.Paid);
        }

        private static void ParsePayment3007(string line, IReadOnlyList<string> tokens, ReceiptPreviewBuilder builder)
        {
            if (IsSpacedCustomCommand(line, tokens))
            {
                var paymentCode = tokens.ElementAtOrDefault(1);
                var amountIndex = FindLastAmountTokenIndex(tokens);
                var description = JoinTokens(tokens, 4, amountIndex - 1);
                var amount = amountIndex > 0 ? ParseImplicitAmount(tokens[amountIndex]) : null;
                builder.AddPayment(
                    string.IsNullOrWhiteSpace(description) ? PaymentLabelForCode(paymentCode) : description,
                    amount,
                    PaymentCategoryForCode(paymentCode));
                return;
            }

            var paymentCodeCompact = Read(line, 4, 2);
            if (!TryReadCompactLength(line, 8, "3007", builder, out var length))
            {
                return;
            }

            if (!HasCompactPayload(line, 10, length, "3007", builder))
            {
                return;
            }

            var descriptionCompact = Read(line, 10, length);
            var amountCompact = ParseImplicitAmount(Read(line, 10 + length, 9));
            builder.AddPayment(
                string.IsNullOrWhiteSpace(descriptionCompact) ? PaymentLabelForCode(paymentCodeCompact) : descriptionCompact,
                amountCompact,
                PaymentCategoryForCode(paymentCodeCompact));
        }

        private static void ParseTextLine(string line, IReadOnlyList<string> tokens, int codeLength, string fallback, ReceiptPreviewBuilder builder)
        {
            string text;

            if (IsSpacedCustomCommand(line, tokens))
            {
                var lengthIndex = FindFirstLengthTokenIndex(tokens, 2);
                text = lengthIndex >= 0 ? JoinTokens(tokens, lengthIndex + 1, tokens.Count - 1) : JoinTokens(tokens, 2, tokens.Count - 1);
            }
            else
            {
                var offset = codeLength + 1;
                if (line.Length > offset + 1 && !char.IsDigit(line[offset]))
                {
                    offset++;
                }

                var length = ParseInt(Read(line, offset, 2));
                text = Read(line, offset + 2, length);
            }

            builder.AddTextLine(string.IsNullOrWhiteSpace(text) ? fallback : text);
        }

        private static void ParseNonFiscalTextLine(string line, IReadOnlyList<string> tokens, ReceiptPreviewBuilder builder)
        {
            string text;
            decimal? amount = null;

            if (IsSpacedCustomCommand(line, tokens))
            {
                var amountIndex = FindLastAmountTokenIndex(tokens);
                var lengthIndex = FindFirstLengthTokenIndex(tokens, 2);
                var lastTextIndex = amountIndex > lengthIndex ? amountIndex - 1 : tokens.Count - 1;
                text = lengthIndex >= 0 ? JoinTokens(tokens, lengthIndex + 1, lastTextIndex) : JoinTokens(tokens, 2, lastTextIndex);
                if (amountIndex > 0 && string.Equals(tokens.ElementAtOrDefault(1), "F", StringComparison.OrdinalIgnoreCase))
                {
                    amount = ParseImplicitAmount(tokens[amountIndex]);
                }
            }
            else
            {
                var pitch = Read(line, 4, 1);
                var length = ParseInt(Read(line, 5, 2));
                text = Read(line, 7, length);
                if (string.Equals(pitch, "F", StringComparison.OrdinalIgnoreCase))
                {
                    amount = ParseImplicitAmount(Read(line, 7 + length, 9));
                }
            }

            if (amount.HasValue)
            {
                builder.AddOperation(string.IsNullOrWhiteSpace(text) ? "Riga non fiscale" : text, amount.Value);
            }
            else
            {
                builder.AddTextLine(string.IsNullOrWhiteSpace(text) ? "Riga non fiscale" : text);
            }
        }

        private static void ParseSpecialDocumentOpen(string line, IReadOnlyList<string> tokens, ReceiptPreviewBuilder builder)
        {
            var doc = IsSpacedCustomCommand(line, tokens) ? tokens[1] : Read(line, 4, 1);

            switch (doc)
            {
                case "1":
                    builder.AddAction("Apertura scontrino non fiscale");
                    break;
                case "2":
                    builder.BeginInvoiceDocument(null);
                    break;
                case "3":
                    builder.AddAction("Apertura scontrino non fiscale senza intestazione");
                    break;
                case "4":
                    builder.BeginSpecialDocument("DOCUMENTO DI CORTESIA");
                    break;
                default:
                    builder.AddAction("Apertura documento speciale");
                    break;
            }
        }

        private static void ParseRtDocument7101(string line, IReadOnlyList<string> tokens, ReceiptPreviewBuilder builder)
        {
            var doc = ReadCustomValue(line, tokens, 1, 4, 1).ToUpperInvariant();
            var reference = ReadRtReference(line, tokens);

            switch (doc)
            {
                case "0":
                    builder.AddAction("Reset documento attivo");
                    break;
                case "R":
                    builder.BeginReturnDocument(reference);
                    break;
                case "A":
                    builder.BeginCancellationDocument(reference);
                    break;
                default:
                    builder.AddAction($"7101 - tipo documento {doc}");
                    break;
            }
        }

        private static void ParseRtDocument7102(string line, IReadOnlyList<string> tokens, ReceiptPreviewBuilder builder)
        {
            var doc = ReadCustomValue(line, tokens, 1, 4, 1);
            var number = ReadCustomValue(line, tokens, 2, 5, 5);

            switch (doc)
            {
                case "0":
                    builder.AddAction("Reset documento attivo");
                    break;
                case "1":
                    builder.BeginSalesDocument();
                    break;
                case "3":
                case "9":
                    builder.BeginInvoiceDocument(number);
                    break;
                case "6":
                case "8":
                    builder.BeginCreditNoteDocument(number);
                    break;
                default:
                    builder.AddAction($"7102 - tipo documento {doc}");
                    break;
            }
        }

        private static string ReadRtReference(string line, IReadOnlyList<string> tokens)
        {
            var zNumber = ReadCustomValue(line, tokens, 2, 5, 4);
            var documentNumber = ReadCustomValue(line, tokens, 3, 9, 4);
            var date = ReadCustomValue(line, tokens, 4, 13, 6);

            if (string.IsNullOrWhiteSpace(zNumber) && string.IsNullOrWhiteSpace(documentNumber) && string.IsNullOrWhiteSpace(date))
            {
                return null;
            }

            var formattedDate = FormatCompactDate(date);
            return string.IsNullOrWhiteSpace(formattedDate)
                ? $"N. {zNumber}-{documentNumber}"
                : $"N. {zNumber}-{documentNumber} del {formattedDate}";
        }

        private static string ReadCustomValue(string line, IReadOnlyList<string> tokens, int tokenIndex, int compactOffset, int compactLength)
        {
            return IsSpacedCustomCommand(line, tokens)
                ? tokens.ElementAtOrDefault(tokenIndex)
                : Read(line, compactOffset, compactLength);
        }

        private static bool TryReadCompactLength(string line, int offset, string command, ReceiptPreviewBuilder builder, out int length)
        {
            var lengthToken = Read(line, offset, 2);
            if (lengthToken.Length == 2 && lengthToken.All(char.IsDigit))
            {
                length = ParseInt(lengthToken);
                return true;
            }

            length = 0;
            builder.AddDiagnostic($"{command}: campo LUN non valido alla posizione {offset}. Verifica gli zeri nei campi fissi.");
            return false;
        }

        private static bool HasCompactPayload(string line, int descriptionOffset, int descriptionLength, string command, ReceiptPreviewBuilder builder)
        {
            var minimumLength = descriptionOffset + descriptionLength + 9;
            if (line.Length >= minimumLength)
            {
                return true;
            }

            builder.AddDiagnostic($"{command}: comando troppo corto per descrizione/importo dichiarati.");
            return false;
        }
    }
}
