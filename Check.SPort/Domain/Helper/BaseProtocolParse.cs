using Check.SPort.Domain.Enumerators;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Check.SPort.Domain.Helper
{
    public static class BaseProtocolParse
    {
        public static IEnumerable<string> SplitLines(string payload)
        {
            return (payload ?? string.Empty)
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .Split('\n');
        }

        public static IReadOnlyList<string> SplitTokens(string line)
        {
            return line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
        }

        public static bool IsSpacedCustomCommand(string line, IReadOnlyList<string> tokens)
        {
            return tokens.Count > 1
                && tokens[0].Length == 4
                && string.Equals(tokens[0], Read(line, 0, 4), StringComparison.Ordinal);
        }

        public static int FindLastAmountTokenIndex(IReadOnlyList<string> tokens)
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

        public static int FindFirstLengthTokenIndex(IReadOnlyList<string> tokens, int start)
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

        public static bool IsAmountToken(string token)
        {
            return !string.IsNullOrWhiteSpace(token)
                && token.Length >= 3
                && token.All(char.IsDigit);
        }

        public static string JoinTokens(IReadOnlyList<string> tokens, int start, int end)
        {
            if (tokens == null || start < 0 || end < start || start >= tokens.Count)
            {
                return string.Empty;
            }

            end = Math.Min(end, tokens.Count - 1);
            return string.Join(" ", tokens.Skip(start).Take(end - start + 1));
        }

        public static string Read(string text, int start, int length)
        {
            if (string.IsNullOrEmpty(text) || start < 0 || start >= text.Length || length <= 0)
            {
                return string.Empty;
            }

            return text.Substring(start, Math.Min(length, text.Length - start));
        }

        public static int ParseInt(string value)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
        }

        public static decimal? ParseImplicitAmount(string value)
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

        public static decimal ParseCustomQuantity(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.All(c => c == '0'))
            {
                return 1m;
            }

            return decimal.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var quantity)
                ? quantity / 1000m
                : 1m;
        }

        public static decimal? ParseDecimal(string value)
        {
            return decimal.TryParse(value?.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var result)
                ? result
                : null;
        }

        public static string FormatAmount(decimal amount)
        {
            return amount.ToString("0.00", CultureInfo.InvariantCulture);
        }

        public static string FormatQuantity(decimal amount)
        {
            return amount.ToString("0.###", CultureInfo.InvariantCulture);
        }

        public static string FormatCompactDate(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var normalized = value.Trim();
            if (normalized.Length == 6 && normalized.All(char.IsDigit))
            {
                return $"{normalized[..2]}/{normalized.Substring(2, 2)}/20{normalized.Substring(4, 2)}";
            }

            return normalized;
        }

        public static string CustomOperationLabel(string type)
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

        public static bool IsCustomPercentageType(string type)
        {
            return string.Equals(type, "B", StringComparison.OrdinalIgnoreCase)
                || string.Equals(type, "C", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsPositiveCustomType(string type)
        {
            return type switch
            {
                "1" or "2" or "5" or "B" => true,
                _ => false
            };
        }

        public static decimal ApplyCustomSign(string type, decimal amount)
        {
            return IsPositiveCustomType(type) ? amount : -amount;
        }

        public static string PaymentLabelForCustomCommand(string command)
        {
            return command switch
            {
                "3004" => "PAGAMENTO",
                "3005" => "NON RISCOSSO",
                "3006" => "PAGAMENTO EFT/POS",
                _ => "PAGAMENTO"
            };
        }

        public static string PaymentLabelForCode(string code)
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

        public static PaymentCategory PaymentCategoryForCode(string code)
        {
            return code switch
            {
                "5" or "05" or "6" or "06" or "7" or "07" or "50" or "51" or "52" or "53" => PaymentCategory.Unpaid,
                _ => PaymentCategory.Paid
            };
        }

        public static bool IsQuote(char value)
        {
            return value is '"' or '\'' or '\u201C' or '\u201D';
        }

        public static string ReadQuotedText(string text, ref int index)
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

        public static string ReadNumericToken(string text, ref int index)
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
