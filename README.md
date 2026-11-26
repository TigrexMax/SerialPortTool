# Protocol Connection

Protocol Connection e' un tool desktop WPF per sviluppo, test e diagnostica della comunicazione con casse RT e periferiche POS/fiscali.

Il tool permette di preparare, visualizzare, inviare e verificare comandi `XonXoff` e `Custom` verso dispositivi raggiungibili tramite porta seriale COM o connessione Ethernet/TCP. L'obiettivo e' offrire uno strumento operativo per collaudo, debug dei payload, verifica delle risposte e primo controllo visuale dei comandi prima dell'invio.

## Stato attuale

- Applicazione WPF per Windows su `.NET 8`.
- Target framework: `net8.0-windows10.0.22621.0`.
- Versione progetto: `2.1.2`.
- Assembly prodotto: `ProtocolConnection`.
- UI basata su `MaterialDesignThemes`.
- Avvio applicazione tramite `Microsoft.Extensions.Hosting`.
- Dependency Injection centralizzata in `Infrastructure/ServiceExtension.cs`.
- Configurazione di comunicazione centralizzata in `CommunicationSettings`.
- Client di comunicazione separati per protocollo e modalita'.
- Anteprima comandi integrata nella schermata `Connection`.
- Parser anteprima dedicati per protocolli `Custom` e `XonXoff`.
- DLL proprietaria inclusa per protocollo Custom:
  - `Check.SPort/Resources/DLL/CustomEngineering.CeFCom.dll`

## Protocolli supportati

Protocolli selezionabili:

- `XonXoff`
- `XonXoff NoEcho`
- `Custom`
- `Custom DLL`

Modalita' di connessione:

- Serial COM
- Ethernet/TCP

## Funzionalita'

### Home

La schermata Home mostra un riepilogo rapido della configurazione corrente:

- protocollo selezionato;
- modalita' di connessione;
- endpoint attuale;
- parametri seriali principali.

### Settings

La schermata Settings consente di configurare:

- protocollo di comunicazione;
- modalita' `Serial` o `Ethernet`;
- porta COM disponibile;
- baud rate;
- data bits;
- parity;
- stop bits;
- handshake;
- DTR/RTS;
- indirizzo IP;
- porta TCP.

Sono disponibili i comandi:

- ricerca porte COM;
- salvataggio impostazioni;
- ripristino impostazioni di default.

Valori di default attuali:

- protocollo: `Custom`;
- modalita': `Ethernet`;
- IP: `192.168.1.9`;
- porta TCP: `9100`;
- baud rate: `9600`;
- parity: `None`;
- stop bits: `One`;
- data bits: `8`;
- handshake: `None`;
- DTR: `false`;
- RTS: `true`.

### Connection

La schermata Connection e' il pannello operativo per il test comandi.

Permette di:

- aprire e chiudere la connessione;
- visualizzare protocollo, modalita' ed endpoint correnti;
- scrivere comandi manualmente;
- caricare comandi da file;
- visualizzare una preview testuale dei comandi;
- inviare comandi;
- leggere le risposte;
- pulire il log risposte.

Scorciatoia tastiera:

- `Ctrl + Enter`: invia il contenuto dell'editor comandi.

## Anteprima comandi

L'anteprima e' pensata come primo controllo visuale prima dell'invio al registratore. Non sostituisce il comportamento firmware della cassa, ma aiuta a capire se il payload produce righe, importi, pagamenti e chiusure coerenti.

Componenti principali:

- `ReceiptPreviewControl`
- `ReceiptPreviewViewModel`
- `IReceiptPreviewService`
- `ReceiptPreviewService`
- `ReceiptPreviewResult`
- parser in `Domain/Preview`

La preview attualmente gestisce:

- righe di vendita Custom e XonXoff;
- quantita' e importi espliciti;
- subtotali;
- pagamenti principali;
- pagamenti non riscossi/sospesi quando identificabili;
- modificatori XonXoff principali, incluso `16M` come `GIA' PAGATO`;
- sconti/maggiorazioni Custom e XonXoff quando la base di calcolo e' disponibile;
- documenti multipli nello stesso payload;
- apertura e chiusura documento;
- documenti di vendita;
- documenti di reso;
- documenti di annullo;
- fatture;
- note di credito;
- riferimenti documento quando presenti nel comando.

La preview non cerca di simulare:

- configurazione reale dei reparti;
- aliquote IVA;
- intestazione fiscale;
- descrizioni programmate;
- prezzi prefissati non presenti nel comando;
- regole firmware specifiche del modello.

I comandi non visualizzabili come riga scontrino vengono mostrati come azioni o inseriti nei diagnostics della preview.

## File comando supportati

Il filtro del file dialog dipende dal protocollo selezionato:

- `Custom` / `Custom DLL`: file `.dsf`;
- `XonXoff` / `XonXoff NoEcho`: file `.txt`;
- altri casi: tutti i file.

Il contenuto del file viene caricato nell'editor comandi e puo' essere inviato dopo conferma tramite snackbar.

## Architettura

La soluzione e' organizzata intorno a MVVM, servizi applicativi, client di comunicazione e dominio separato per configurazione/protocolli.

### Avvio applicazione

`App.xaml` non usa `StartupUri`.

L'app viene avviata da `App.xaml.cs` tramite `IHost`:

1. crea il Generic Host;
2. registra servizi e ViewModel;
3. risolve `MainWindow` dal container;
4. mostra la finestra principale;
5. ferma e dispone l'host in uscita.

### Dependency Injection

La registrazione dei servizi e' in:

`Check.SPort/Infrastructure/ServiceExtension.cs`

Registrazioni principali:

- `CommunicationSettings` come singleton;
- servizi applicativi come singleton;
- `NavigationViewModel` come singleton;
- ViewModel pagina come transient;
- factory `Func<TViewModel>` per creare le pagine dalla navigazione;
- `IReceiptPreviewService` come singleton.

### Navigazione

`NavigationViewModel` mantiene la ViewModel corrente ed espone i comandi:

- Home;
- Connection;
- Settings;
- chiusura app;
- minimizza;
- massimizza/ripristina.

Quando la view corrente implementa `IDisposable`, viene disposta al cambio pagina o alla chiusura.

### Configurazione centralizzata

`CommunicationSettings` contiene lo stato condiviso della configurazione:

- protocollo;
- tipo connessione;
- parametri seriali;
- parametri Ethernet.

I protocolli esposti in UI sono definiti tramite `ProtocolConstants` e `CommunicationSettings.SupportedProtocols`.

### Client di comunicazione

I client implementano `ICommunicationClient`:

- `OpenAsync()`;
- `CloseAsync()`;
- `SendAsync(...)`;
- `IsConnected`;
- evento `MessageReceived`;
- `Dispose()`.

Client attuali:

- `XonXoffSerialCommunicationClient`
- `XonXoffEthernetCommunicationClient`
- `CustomCommunicationClient`
- `NullCommunicationClient`

La selezione del client e' demandata a:

`CommunicationClientFactory`

### XonXoff seriale

Il client seriale apre una `SerialPort` con i parametri configurati.

In invio usa `WriteLine(...)` per ogni comando.

In chiusura, se la seriale e' aperta, invia `"Y"` prima di chiudere la porta.

Gli eventi seriali vengono inoltrati tramite `MessageReceived`.

### XonXoff Ethernet

Il client Ethernet apre un `TcpClient` verso IP/porta configurati.

Per ogni comando:

1. converte il comando in ASCII;
2. scrive sul `NetworkStream`;
3. legge una risposta;
4. interpreta i codici di controllo finali:
   - `14`: NAK;
   - `11`: XON.

In caso di NAK attende un secondo e ritenta l'invio dello stesso comando.

### Custom / Custom DLL

Il client Custom usa la DLL proprietaria `CustomEngineering.CeFCom.dll`.

In modalita' seriale chiama `CEFOpen(...)`.

In modalita' Ethernet chiama `CEFOpenEth(...)`.

L'invio comando passa da `CEFWriteRead(...)` tramite l'estensione `EseguiComando(...)`.

Se la risposta contiene `ERR99`, viene inviato il comando di recupero `"1015"`.

## Struttura progetto

```text
Check.SPort/
  App.xaml
  App.xaml.cs
  MainWindow.xaml
  MainWindow.xaml.cs
  Converters/
    IsGreaterThanConverter.cs
    IsLessThanConverter.cs
  Domain/
    Constants/
      ProtocolConstants.cs
    Enumerators/
      CommunicationConnectionType.cs
    Models/
      CommunicationSettings.cs
      EthernetParams.cs
      ReceiptPreviewResult.cs
      SerialPortParams.cs
    Preview/
      BaseProtocolParse.cs
      CustomPreviewParser.cs
      PaymentCategory.cs
      PendingDocumentReferenceTarget.cs
      ReceiptPreviewBuilder.cs
      XonXoffPendingFields.cs
      XonXoffPreviewParser.cs
  Infrastructure/
    Extensions/
      CeFComExtensions.cs
    Interfaces/
    Services/
    ServiceExtension.cs
  Shared/
    Mvvm/
      BaseViewModel.cs
  Utilities/
    AsyncRelayCommand.cs
    RelayCommand.cs
    SnackbarService.cs
  ValidationRules/
    IPAddressValidator.cs
  View/
    HomeView.xaml
    SettingsView.xaml
    ComunicazioneView.xaml
    ReceiptPreviewControl.xaml
  ViewModel/
    NavigationViewModel.cs
    HomeViewModel.cs
    SettingsViewModel.cs
    ComunicazioneViewModel.cs
    ReceiptPreviewViewModel.cs
  Styles/
  Resources/
    DLL/
    Image/
```

## Requisiti

- Windows 10 versione `10.0.22621.0` o successiva.
- .NET SDK compatibile con progetto `net8.0-windows10.0.22621.0`.
- Accesso alla DLL `CustomEngineering.CeFCom.dll`, gia' referenziata da:
  - `Check.SPort/Resources/DLL/CustomEngineering.CeFCom.dll`
- Per test seriali: porta COM disponibile.
- Per test Ethernet: dispositivo raggiungibile su rete.

## Build

Dalla root del repository:

```powershell
dotnet build .\Check.SPort\Check.SPort.sln
```

Se l'app e' aperta, Windows puo' bloccare `ProtocolConnection.exe` durante la copia dell'apphost. In quel caso chiudere il tool prima della build, oppure usare una build di sola verifica:

```powershell
dotnet build .\Check.SPort\Check.SPort.sln --no-restore /p:UseAppHost=false
```

## Pacchetti principali

- `MaterialDesignThemes`
- `Microsoft.Extensions.DependencyInjection`
- `Microsoft.Extensions.Hosting`
- `System.IO.Ports`

## Flusso di utilizzo consigliato

1. Aprire il tool.
2. Entrare in `Settings`.
3. Selezionare protocollo e modalita' di connessione.
4. Configurare parametri seriali o Ethernet.
5. Salvare le impostazioni.
6. Entrare in `Connection`.
7. Scrivere o caricare comandi da file.
8. Controllare la preview.
9. Aprire la connessione.
10. Inviare i comandi.
11. Verificare il response log.

## Estensione a nuovi protocolli

Per aggiungere un nuovo protocollo, ad esempio Epson:

1. aggiungere la costante o un tipo protocollo dedicato;
2. includerlo in `CommunicationSettings.SupportedProtocols`;
3. creare un nuovo client che implementa `ICommunicationClient`;
4. aggiornare `CommunicationClientFactory`;
5. aggiungere eventuale filtro file in `CommandFileService`;
6. aggiungere un parser preview se il protocollo deve essere visualizzato;
7. aggiornare `ReceiptPreviewService`;
8. se necessario, estendere la UI Settings con opzioni specifiche.

L'architettura attuale e' pensata per evitare modifiche dirette alla ViewModel principale quando si introduce un nuovo protocollo.

## Validazione e log di connessione

In Settings, per Ethernet servono un indirizzo IP valido e una porta TCP da 1 a 65535.
Per la connessione seriale, selezionare una porta COM rilevata. Il pulsante di ricerca
aggiorna l’elenco. Gli errori di configurazione impediscono l’apertura della connessione.

In Connection, il log mostra l’ora locale con millisecondi, il livello
(`INFO`, `WARN`, `ERROR`) e la direzione dei messaggi di protocollo
(`TX` per l’invio, `RX` per la ricezione). Il log raccoglie gli scambi
successivi fino alla cancellazione manuale o all’uscita dalla schermata.
Su XonXoff Ethernet l’apertura e ogni lettura hanno un timeout di 5 secondi.
Un timeout in lettura chiude la connessione per evitare di associare una
risposta tardiva al comando successivo.

## Note e limiti attuali

- La configurazione e' in memoria: non viene ancora persistita su file o registro.
- La preview e' volutamente operativa e non fiscale: visualizza cio' che si puo' ricostruire dal payload.
- Reparti, aliquote, descrizioni programmate, prezzi prefissati e regole firmware non vengono simulati.
- La gestione Epson e altri protocolli e' prevista come estensione futura.
