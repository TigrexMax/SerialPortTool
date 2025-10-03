using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Check.SPort.ViewModel
{
    public class ReceiptPreviewViewModel
    {
        public ObservableCollection<string> Lines { get; } = [];

        public ReceiptPreviewViewModel()
        {
            // Mock: sumulazione dati
            var articoli = new[]
            {
                new { Nome = "Pane casereccio", Prezzo = 2.50m, Iva = "74" },
                new { Nome = "Latte intero", Prezzo = 1.20m, Iva = "74" },
                new { Nome = "Acqua naturale 1.5L", Prezzo = 0.40m, Iva = "74" },
                new { Nome = "Uova fresche 6pz", Prezzo = 1.80m, Iva = "74" },
                new { Nome = "Prosciutto crudo 100g", Prezzo = 3.50m, Iva = "10" },
                new { Nome = "Formaggio grana 200g", Prezzo = 4.00m, Iva = "10" },
                new { Nome = "Mele rosse 1kg", Prezzo = 2.00m, Iva = "10" },
                new { Nome = "Banane 1kg", Prezzo = 1.50m, Iva = "10" },
                new { Nome = "Detersivo liquido 1L", Prezzo = 3.00m, Iva = "22" },
                new { Nome = "Carta igienica 4 rotoli", Prezzo = 2.20m, Iva = "22" }
            };

            decimal totale = 0;
            Lines.Add("       SUPERMERCATO XYZ");
            Lines.Add("   Via Roma, 123 - Milano");
            Lines.Add(new string('-', 31));
            Lines.Add("DESCRIZIONE".PadRight(19) + "IVA".PadRight(6) + "PREZZO");
            foreach (var a in articoli)
            {
                totale += a.Prezzo;
                var nome = a.Nome.Length > 18 ? a.Nome[..18] : a.Nome;
                Lines.Add($"{nome,-19}{a.Iva,-6}{a.Prezzo,6:C2}");

                if (a.Nome.Length > 18)
                {
                    var resto = a.Nome[18..];
                    if (resto.Length > 18) resto = resto[..18];
                    Lines.Add(resto);
                }
            }

            Lines.Add(new string('-', 31));
            Lines.Add($"{"Totale:",-24}{totale,7:C2}");
            Lines.Add("Pagamento contanti");
            Lines.Add("Grazie e arrivederci!");
        }
    }
}
