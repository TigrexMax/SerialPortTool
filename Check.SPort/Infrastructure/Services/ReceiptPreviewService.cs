using Check.SPort.Infrastructure.Interfaces;
using Check.SPort.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static Check.SPort.Models.ClasseBaseEstensione;

namespace Check.SPort.Infrastructure.Services
{
    public class ReceiptPreviewService : IReceiptPreviewService
    {
        public ReceiptPreviewResult BuildPreview(string protocol, string commandPayload)
        {
            if (string.IsNullOrWhiteSpace(commandPayload))
            {
                return new ReceiptPreviewResult(["Nessun comando da visualizzare."], []);
            }

            return protocol switch
            {
                Costanti.XonXoff or Costanti.XonXoff_NoEcho => new XonXoffPreviewParser().Parse(commandPayload),
                Costanti.Custom or Costanti.Custom_DLL => new CustomPreviewParser().Parse(commandPayload),
                _ => new ReceiptPreviewResult(["Protocollo non supportato per la preview."], [])
            };
        }

        private sealed class CustomPreviewParser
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
                            builder.CloseDocument();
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
                            builder.AddAction(ParseSpecialDocumentOpen(line, tokens));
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
                            builder.AddAction("Chiusura fattura");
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

            private static string ParseSpecialDocumentOpen(string line, IReadOnlyList<string> tokens)
            {
                var doc = IsSpacedCustomCommand(line, tokens) ? tokens[1] : Read(line, 4, 1);
                return doc switch
                {
                    "1" => "Apertura scontrino non fiscale",
                    "2" => "Apertura fattura",
                    "3" => "Apertura scontrino non fiscale senza intestazione",
                    "4" => "Apertura documento di cortesia",
                    _ => "Apertura documento speciale"
                };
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

        private sealed class XonXoffPreviewParser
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
                        pending.Description = ReadQuotedText(text, ref i);
                        continue;
                    }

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
                        builder.AddAction("Apertura fattura");
                        pending.Reset();
                        break;
                    case "104":
                        builder.BeginReturnDocument(pending.Description);
                        pending.Reset();
                        break;
                    case "105":
                        builder.AddAction("Documento di annullo RT");
                        pending.Reset();
                        break;
                    default:
                        builder.AddAction($"{prefix}M - modificatore non calcolato nella preview");
                        pending.Reset();
                        break;
                }
            }
        }

        private sealed class XonXoffPendingFields
        {
            public decimal? QuantityOrPercent { get; set; }
            public decimal? Value { get; set; }
            public string Description { get; set; }
            public bool ReverseNext { get; set; }

            public void Reset()
            {
                QuantityOrPercent = null;
                Value = null;
                Description = null;
                ReverseNext = false;
            }
        }

        private sealed class ReceiptPreviewBuilder
        {
            private const int ReceiptWidth = 42;
            private const string DefaultDocumentTitle = "DOCUMENTO COMMERCIALE";
            private readonly List<string> _lines = [];
            private readonly List<string> _diagnostics = [];
            private string _documentTitle = DefaultDocumentTitle;
            private string _documentReference;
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

            public void BeginReturnDocument(string reference)
            {
                if (_hasReceiptHeader)
                {
                    AddDiagnostic("Documento di reso: comando ricevuto a documento gia' iniziato.");
                    return;
                }

                _documentTitle = "DOCUMENTO DI RESO";
                _documentReference = string.IsNullOrWhiteSpace(reference) ? null : $"RIF. {reference.Trim()}";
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
                _lines.Add(Center("ANTEPRIMA"));
                if (!string.IsNullOrWhiteSpace(_documentReference))
                {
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
                _documentReference = null;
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

        private enum PaymentCategory
        {
            Paid,
            Unpaid
        }

        private static IEnumerable<string> SplitLines(string payload)
        {
            return (payload ?? string.Empty)
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .Split('\n');
        }

        private static IReadOnlyList<string> SplitTokens(string line)
        {
            return line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
        }

        private static bool IsSpacedCustomCommand(string line, IReadOnlyList<string> tokens)
        {
            return tokens.Count > 1
                && tokens[0].Length == 4
                && string.Equals(tokens[0], Read(line, 0, 4), StringComparison.Ordinal);
        }

        private static int FindLastAmountTokenIndex(IReadOnlyList<string> tokens)
        {
            for (var i = tokens.Count - 1; i >= 0; i--)
            {
                if (IsAmountToken(tokens[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        private static int FindFirstLengthTokenIndex(IReadOnlyList<string> tokens, int start)
        {
            for (var i = Math.Max(0, start); i < tokens.Count; i++)
            {
                if (tokens[i].Length is 1 or 2 && tokens[i].All(char.IsDigit))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool IsAmountToken(string token)
        {
            return !string.IsNullOrWhiteSpace(token)
                && token.Length >= 3
                && token.All(char.IsDigit);
        }

        private static string JoinTokens(IReadOnlyList<string> tokens, int start, int end)
        {
            if (tokens == null || start < 0 || end < start || start >= tokens.Count)
            {
                return string.Empty;
            }

            end = Math.Min(end, tokens.Count - 1);
            return string.Join(" ", tokens.Skip(start).Take(end - start + 1));
        }

        private static string Read(string text, int start, int length)
        {
            if (string.IsNullOrEmpty(text) || start < 0 || start >= text.Length || length <= 0)
            {
                return string.Empty;
            }

            return text.Substring(start, Math.Min(length, text.Length - start));
        }

        private static int ParseInt(string value)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
        }

        private static decimal? ParseImplicitAmount(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var normalized = value.Trim().Replace(',', '.');
            if (normalized.Contains('.'))
            {
                return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var decimalAmount)
                    ? decimalAmount
                    : null;
            }

            return decimal.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out var cents)
                ? cents / 100m
                : null;
        }

        private static decimal ParseCustomQuantity(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.All(c => c == '0'))
            {
                return 1m;
            }

            return decimal.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var quantity)
                ? quantity / 1000m
                : 1m;
        }

        private static decimal? ParseDecimal(string value)
        {
            return decimal.TryParse(value?.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)
                ? result
                : null;
        }

        private static string FormatAmount(decimal amount)
        {
            return amount.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string FormatQuantity(decimal amount)
        {
            return amount.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static string CustomOperationLabel(string type)
        {
            return type switch
            {
                "1" => "Vendita",
                "2" => "Maggiorazione",
                "3" => "Sconto",
                "4" => "Storno",
                "5" => "Annullo operazione prec.",
                "8" => "Annullo transazione",
                "9" => "Reso",
                "A" => "Cauzione",
                "B" => "Maggiorazione",
                "C" => "Sconto",
                "D" => "Annullo pagamento",
                "F" => "Acconto / saldo",
                "G" => "Omaggio",
                _ => "Operazione"
            };
        }

        private static bool IsCustomPercentageType(string type)
        {
            return string.Equals(type, "B", StringComparison.OrdinalIgnoreCase)
                || string.Equals(type, "C", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPositiveCustomType(string type)
        {
            return type switch
            {
                "1" or "2" or "5" or "B" => true,
                _ => false
            };
        }

        private static decimal ApplyCustomSign(string type, decimal amount)
        {
            return IsPositiveCustomType(type) ? amount : -amount;
        }

        private static string PaymentLabelForCustomCommand(string command)
        {
            return command switch
            {
                "3004" => "PAGAMENTO",
                "3005" => "NON RISCOSSO",
                "3006" => "PAGAMENTO EFT/POS",
                _ => "PAGAMENTO"
            };
        }

        private static string PaymentLabelForCode(string code)
        {
            return code switch
            {
                "1" or "01" => "PAGAMENTO CONTANTE",
                "2" or "02" => "PAGAMENTO ASSEGNO",
                "3" or "03" => "PAGAMENTO ELETTRONICO",
                "4" or "04" => "PAGAMENTO GENERICO",
                "5" or "05" => "BUONO PASTO",
                "6" or "06" => "SOSPESO",
                "7" or "07" => "NON RISCOSSO",
                "8" or "08" => "CARTA DI DEBITO",
                "50" => "NON RISCOSSO SERVIZI",
                "51" => "NON RISCOSSO FATTURA",
                "52" => "NON RISCOSSO DCR A SSN",
                "53" => "SCONTO A PAGARE",
                _ => $"PAGAMENTO {code}"
            };
        }

        private static PaymentCategory PaymentCategoryForCode(string code)
        {
            return code switch
            {
                "5" or "05" or "6" or "06" or "7" or "07" or "50" or "51" or "52" or "53" => PaymentCategory.Unpaid,
                _ => PaymentCategory.Paid
            };
        }

        private static bool IsQuote(char value)
        {
            return value == '"' || value == '\'' || value == '\u201C' || value == '\u201D';
        }

        private static string ReadQuotedText(string text, ref int index)
        {
            var opening = text[index++];
            var closing = opening switch
            {
                '\u201C' => '\u201D',
                _ => opening
            };

            var start = index;
            while (index < text.Length && text[index] != closing)
            {
                index++;
            }

            var result = text[start..Math.Min(index, text.Length)];
            if (index < text.Length)
            {
                index++;
            }

            return result;
        }

        private static string ReadNumericToken(string text, ref int index)
        {
            var start = index;

            while (index < text.Length && (char.IsDigit(text[index]) || text[index] == '.' || text[index] == ','))
            {
                index++;
            }

            return text[start..index];
        }
    }
}
