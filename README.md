# Quinta

Timer da palco per eventi dal vivo: un **pannello di regia** per l'operatore e una **finestra di proiezione** per il relatore e il pubblico.

Applicazione desktop Windows (WinForms, .NET 10), completamente offline e senza dipendenze esterne.

## Funzioni

- **Rundown (scaletta)**: elenco degli interventi con titolo, relatore e durata. Aggiungi, modifica, elimina e riordina (pulsanti ↑/↓ o `Ctrl + ↑ / ↓`).
- **Selezione separata dall'intervento in onda**: cliccare una riga la seleziona soltanto. Ogni riga della scaletta ha il suo pulsante **GO**, a sinistra del nome: manda in onda quell'intervento, lo seleziona e avvia il timer; se un altro timer è in corso o in pausa chiede conferma. La riga in onda è marcata con la barra verde e l'etichetta *IN ONDA*.
- **Timer**: countdown con PLAY/PAUSE (un solo pulsante), RESET, aggiustamenti rapidi (da ±10 s a ±10 min) e overtime in rosso. Il countdown arrotonda per eccesso: 10:00 al via, 00:01 nell'ultimo secondo, -00:01 al primo secondo di overtime.
- **Auto-advance**: se attivo, alla fine di un intervento parte automaticamente il successivo di quello in onda (anche se il tempo è stato allungato dopo lo zero). Sull'ultimo intervento il timer va in overtime.
- **MENU EVENTO**: torna alla schermata iniziale per creare un nuovo evento o aprirne uno da file, senza chiudere l'app.
- **Finestra di proiezione**: titolo, relatore, tempo e barra di avanzamento, con scelta dello schermo e schermo intero (`Esc` per uscire).
- **Eventi in JSON**: SAVE JSON / OPEN JSON. I file vengono validati all'apertura (durate non valide, titoli mancanti, Id duplicati vengono corretti con un avviso).
- **Autosave**: ogni modifica alla scaletta viene salvata subito in `%LOCALAPPDATA%\Quinta\autosave.json`. Gli errori di salvataggio non bloccano il live: l'indicatore diventa rosso (*SAVE ERROR*) con i dettagli nel tooltip.
- **Ripristino dopo un crash**: lo stato del timer in onda è salvato in `%LOCALAPPDATA%\Quinta\live-state.json` a ogni cambio di stato. Con *Riprendi evento salvato* l'intervento in onda e il tempo residuo vengono ripristinati (se il timer era in corso, il residuo è ricalcolato con il tempo trascorso).
- **Conferme di sicurezza**: chiusura dell'app con timer attivo, eliminazione di un intervento, sostituzione del timer in onda, creazione di un nuovo evento sopra un autosave esistente.

## Requisiti

- Windows 10 o 11, x64
- Per eseguire: niente con l'EXE portatile delle Release; [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) se compili da sorgente
- .NET 10 SDK (oppure Visual Studio con il carico di lavoro *Sviluppo di applicazioni desktop .NET*) per compilare

## Compilare ed eseguire

Con Visual Studio: apri `Quinta.sln` e premi F5.

Da riga di comando:

```powershell
dotnet build Quinta.sln -c Release
dotnet run --project Quinta
```

Per un EXE portatile da distribuire (un solo file, .NET incluso):

```powershell
dotnet publish Quinta -c Release -p:PublishProfile=win-x64-portable
```

Release su GitHub, firma digitale e Smart App Control: vedi [docs/DISTRIBUZIONE.md](docs/DISTRIBUZIONE.md).

## Test automatici

I test (xUnit) sono nel progetto `Quinta.Tests` e coprono la parte senza interfaccia: motore del timer, formattazione del tempo, lettura e validazione dei file JSON, salvataggi, stato live e regole del live (GO, auto-advance, modifiche alla scaletta con un intervento in onda).

```powershell
dotnet test
```

In Visual Studio: menu *Test* → *Esplora test* → *Esegui tutti i test*.

Il motore riceve l'ora da un orologio iniettabile (`IClock`): nei test si usa un orologio finto che avanza a comando, quindi i test sono istantanei e sempre ripetibili. I test non dipendono da Windows Forms e girano anche su macOS o Linux.

## Struttura

| Percorso | Ruolo |
| --- | --- |
| `Quinta/Core/TimerEngine.cs` | Motore del timer indipendente dalla UI (countdown, cronometro, orario target) |
| `Quinta/Core/IClock.cs` | Orologio del motore: `SystemClock` (basato su `Stopwatch`) nell'app, uno finto nei test |
| `Quinta/Core/StageEvent.cs`, `RundownItem.cs` | Modello dell'evento e degli interventi, serializzato in JSON (`SchemaVersion` 1) |
| `Quinta/Core/StageEventFile.cs` | Lettura, validazione e scrittura atomica dei file evento |
| `Quinta/Core/LiveState.cs` | Stato del timer in onda per il ripristino dopo un crash |
| `Quinta/Core/ShowController.cs` | Regole del live senza interfaccia: intervento in onda, GO, play/pausa/reset, auto-advance, modifiche alla scaletta |
| `Quinta/Core/RundownRowLayout.cs` | Geometria di una riga della scaletta (pulsante GO, testi), usata sia per disegnare sia per riconoscere il clic su GO |
| `Quinta/Core/TextFit.cs` | Dimensione del font con cui il timer sta su una riga |
| `Quinta/Core/EventStorage.cs` | Autosave e stato live in `%LOCALAPPDATA%\Quinta` |
| `Quinta/Forms/MainForm.cs` | Pannello di regia (solo interfaccia: layout, dialoghi, conferme) |
| `Quinta/Forms/Theme.cs`, `Forms/Controls/` | Colori, font e controlli disegnati a mano (pulsanti arrotondati, interruttore, barra di avanzamento, scaletta, testo del timer che si adatta allo spazio), comuni al pannello e ai dialoghi |
| `Quinta/Forms/EventNameDialog.cs` | Dialogo per il nome dell'evento |
| `Quinta/Forms/ProjectionForm.cs` | Finestra di proiezione |
| `Quinta/Forms/TimerSettingsForm.cs`, `StartupEventDialog.cs` | Dialoghi |
| `Quinta.Tests/` | Test automatici |

## Licenza e firma del codice

Quinta è software libero con licenza [MIT](LICENSE).

**Code signing policy**: Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/). Ruoli del team e informativa sulla privacy: [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md).
