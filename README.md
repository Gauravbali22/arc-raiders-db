# Arc Raiders DB

Banca dati di Arc Raiders in italiano (armi, progetti, materiali, mappe, missioni) come app per **Windows** e **Android**. Funziona anche offline.

## Scarica

- **Android:** [ArcRaidersDB.apk](https://github.com/Gauravbali22/arc-raiders-db/releases/latest/download/ArcRaidersDB.apk)
- **Windows:** [ArcRaidersDB-Setup.exe](https://github.com/Gauravbali22/arc-raiders-db/releases/latest/download/ArcRaidersDB-Setup.exe)

### Installare su Android
1. Apri il link qui sopra dal telefono e scarica il file.
2. Aprilo dalle notifiche o da «File/Download». Se il telefono chiede di **consentire l'installazione da questa fonte**, attivala (per Chrome o per l'app File) e torna indietro.
3. Premi **Installa**. Se compare un avviso di Play Protect, scegli «Installa comunque».

### Installare su Windows
1. Scarica il file e aprilo.
2. Se compare «Windows ha protetto il PC», premi **Ulteriori informazioni** e poi **Esegui comunque** (succede con tutte le app nuove non firmate).
3. Avanti, Fine: trovi l'icona sul desktop.

### iPhone
Apri il sito nel browser Safari, tasto Condividi, «Aggiungi alla schermata Home».

## Aggiornamenti
All'apertura l'app controlla `version.json` in questo repository. Se `contenuti` è più alto, mostra «Aggiornamento disponibile» e scarica i file elencati in `file` dalla cartella `www/`. Se `app` è più alto, invita a scaricare il nuovo APK o installer dalle Release.

Per pubblicare un aggiornamento dei dati: copia i nuovi file in `www/`, aumenta `contenuti` di 1 in `version.json` (e aggiorna `file` e `note`), poi fai il commit.

Sorgenti delle app in `sorgenti/` (Android: WebView, compilato con aapt/dx; Windows: Electron + NSIS).

Dati: [RaidTheory/arcraiders-data](https://github.com/RaidTheory/arcraiders-data) e altre fonti della community. Progetto non ufficiale, non affiliato a Embark Studios.
