# Distribuire Quinta

## Creare una nuova versione

1. Assicurati che le modifiche siano su `main` (PR unita).
2. Su GitHub apri **Actions > Release > Run workflow**, lascia il branch `main`, scrivi la versione (es. `1.0.0`) e premi **Run workflow**.
3. Dopo qualche minuto in **Releases** trovi `Quinta v1.0.0` con:
   - `Quinta-v1.0.0-win-x64.zip` (contiene `Quinta.exe` e `LEGGIMI.txt`)
   - `SHA256SUMS.txt`

In alternativa, chi usa git può fare `git tag v1.0.0` e `git push origin v1.0.0`: il risultato è lo stesso.

Il numero del tag diventa anche la versione del file (Proprietà > Dettagli di `Quinta.exe`).

Su ogni PR lo stesso workflow crea lo ZIP di prova senza pubblicarlo: si scarica dalla pagina dell'esecuzione in *Actions*, sezione *Artifacts*.

## Compilare l'EXE portatile sul PC

```powershell
dotnet publish Quinta -c Release -p:PublishProfile=win-x64-portable
```

Risultato: `publish\win-x64\Quinta.exe` (un solo file, .NET incluso, nessuna installazione). Il profilo è in `Quinta/Properties/PublishProfiles/win-x64-portable.pubxml` ed è utilizzabile anche da Visual Studio (*Pubblica*).

Trimming e Native AOT restano spenti: Windows Forms non li supporta.

## Smart App Control e firma digitale

Cosa dice Microsoft: Smart App Control chiede prima al servizio cloud di Microsoft se l'app è affidabile. Se il cloud non sa decidere (caso tipico di un'app nuova e poco scaricata), lascia passare solo le app con una **firma digitale valida**. Un EXE non firmato viene bloccato, e non esiste un elenco di eccezioni per il singolo programma. Compilare in Release o in single-file **non** cambia questo: serve la firma.

Opzioni gratuite o economiche, verificate a dicembre 2026:

| Opzione | Costo | Portatile | Condizioni |
|---|---|---|---|
| **SignPath Foundation** | Gratis | Sì (EXE firmato in ZIP) | Licenza open source OSI per tutto il codice, progetto mantenuto e già rilasciato, build automatica dal repository (questo workflow), MFA, pagina "Code signing policy", approvazione manuale di ogni release |
| **Microsoft Store (MSIX)** | Gratis (account sviluppatore individuale gratuito) | No: si installa dallo Store | Lo Store firma il pacchetto; aggiornamenti automatici; serve la certificazione Store |
| **Azure Artifact Signing** (ex Trusted Signing) | circa 10 $/mese | Sì | Per persone fisiche solo USA e Canada: in Italia serve una società/organizzazione |
| Certificato OV (DigiCert, Sectigo…) | 150–300 $/anno | Sì | Token hardware o HSM obbligatorio |

Fonti: [SignPath Foundation – termini](https://signpath.org/terms), [Microsoft – opzioni di firma del codice](https://learn.microsoft.com/windows/apps/package-and-deploy/code-signing-options), [Smart App Control FAQ](https://support.microsoft.com/windows/smart-app-control-faq-285ea03d-fa88-4d56-882e-6698afdb7003).

## Test dopo ogni release

Su un PC senza .NET installato e con Smart App Control attivo:

1. Scarica lo ZIP dalla Release, verifica l'hash con `Get-FileHash`, estrai in una cartella utente.
2. Avvia `Quinta.exe`.
3. Se viene bloccato, in *Visualizzatore eventi > Registri applicazioni e servizi > Microsoft > Windows > CodeIntegrity > Operational* cerca gli eventi 3077 / 3033 / 3089 per l'ora del test.
4. Controlla la firma: `Get-AuthenticodeSignature .\Quinta.exe` (oggi risulta `NotSigned`).

## Percorso scelto: open source + SignPath Foundation

Decisione del 16/12/2026: Quinta è open source (licenza MIT, repository pubblico `albertochiarini/Quinta`) per ottenere la firma gratuita da SignPath Foundation.

Fatto:
- [x] `LICENSE` (MIT) e [`CODE_SIGNING_POLICY.md`](../CODE_SIGNING_POLICY.md) con la frase richiesta, i ruoli e l'informativa privacy.
- [x] Build automatica e riproducibile dal repository (workflow Release).

Da fare (Alberto):
1. Attivare l'autenticazione a due fattori (MFA) su GitHub, se non è già attiva: è obbligatoria per SignPath.
2. Pubblicare una prima Release non firmata (es. `1.0.0`): SignPath chiede un progetto già rilasciato.
3. Compilare la domanda su [signpath.org](https://signpath.org/) (sezione *Apply*) indicando il repository e la pagina della Release.
4. Quando SignPath approva, arrivano: organization ID, project slug, signing policy slug e un token API. Il token va salvato in GitHub come secret `SIGNPATH_API_TOKEN` (*Settings > Secrets and variables > Actions*), gli altri valori servono per aggiungere al workflow il passo di firma (lo prepara Claude).
5. Da lì ogni release richiede un'approvazione manuale su SignPath prima della pubblicazione.

Anche firmato, un programma nuovo può impiegare un po' di tempo a costruirsi la reputazione presso SmartScreen; Smart App Control invece lascia passare le app con firma valida quando il cloud Microsoft non ha ancora un giudizio.
