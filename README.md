# Protocol Connection

Protocol Connection e' un tool desktop WPF per sviluppo, test e diagnostica della comunicazione con casse RT e periferiche POS/fiscali.

Il tool nasce per inviare e verificare comandi `XonXoff` e `Custom` verso dispositivi raggiungibili tramite porta seriale COM o connessione Ethernet/TCP. L'obiettivo e' fornire uno strumento operativo per provare payload, file comando, risposte e comportamento dei protocolli durante lo sviluppo o il collaudo.

## Stato attuale

- Applicazione WPF su `.NET 8` per Windows.
- UI basata su `MaterialDesignThemes`.
- Avvio applicazione tramite `Microsoft.Extensions.Hosting`.
- Dependency Injection centralizzata in `Infrastructure/ServiceExtension.cs`.
- Configurazione di comunicazione centralizzata in `CommunicationSettings`.
- Client di comunicazione separati per protocollo/modalita'.
- Supporto attuale a:
  - `XonXoff`
  - `XonXoff NoEcho`
  - `Custom`
  - `Custom DLL`
- Modalita' di connessione:
  - Serial COM
  - Ethernet/TCP
- DLL proprietaria inclusa per protocollo Custom:
  - `Check.SPort/Resources/DLL/CustomEngineering.CeFCom.dll`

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
- inviare comandi;
- caricare comandi da file;
- leggere le risposte;
- pulire il log risposte.

Scorciatoia tastiera:

- `Ctrl + Enter`: invia il contenuto dell'editor comandi.

## File comando supportati

Il filtro del file dialog dipende dal protocollo selezionato:

- `Custom` / `Custom DLL`: file `.dsf`;
- `XonXoff` / `XonXoff NoEcho`: file `.txt`;
- altri casi: tutti i file.

Il contenuto del file viene caricato nell'editor comandi e puo' essere inviato dopo conferma tramite snackbar.

## Architettura

La soluzione e' organizzata intorno a MVVM, servizi applicativi e client di comunicazione.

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
- factory `Func<TViewModel>` per creare le pagine dalla navigazione.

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

I protocolli esposti in UI sono definiti in `CommunicationSettings.SupportedProtocols`.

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
  Infrastructure/
    Interfaces/
    Services/
    ServiceExtension.cs
  Models/
    CommunicationSettings.cs
    CommunicationConnectionType.cs
    SerialPortParams.cs
    EthernetParams.cs
    ClasseBaseEstensione.cs
  Utilities/
    BaseViewModel.cs
    RelayCommand.cs
    AsyncRelayCommand.cs
    SnackbarService.cs
  ViewModel/
    NavigationViewModel.cs
    HomeViewModel.cs
    SettingsViewModel.cs
    ComunicazioneViewModel.cs
    ReceiptPreviewViewModel.cs
  View/
    HomeView.xaml
    SettingsView.xaml
    ComunicazioneView.xaml
    ReceiptPreviewControl.xaml
  Styles/
    Buttons.xaml
    ComboBoxs.xaml
    Pages.xaml
    TextBlock.xaml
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
7. Aprire la connessione.
8. Scrivere o caricare comandi da file.
9. Inviare i comandi.
10. Verificare il response log.

## Estensione a nuovi protocolli

Per aggiungere un nuovo protocollo, ad esempio Epson:

1. aggiungere la costante o un tipo protocollo dedicato;
2. includerlo in `CommunicationSettings.SupportedProtocols`;
3. creare un nuovo client che implementa `ICommunicationClient`;
4. aggiornare `CommunicationClientFactory`;
5. aggiungere eventuale filtro file in `CommandFileService`;
6. se necessario, estendere la UI Settings con opzioni specifiche.

L'architettura attuale e' pensata per evitare modifiche dirette alla ViewModel principale quando si introduce un nuovo protocollo.

## Note e limiti attuali

- La configurazione e' in memoria: non viene ancora persistita su file o registro.
- La validazione formale di IP, porta e porta COM e' ancora minimale.
- Il response log non include ancora timestamp o livelli log.
- La gestione Epson e altri protocolli e' prevista come estensione futura.
- `ReceiptPreviewControl` e `ReceiptPreviewViewModel` sono presenti ma non fanno ancora parte del flusso operativo principale di comunicazione.
