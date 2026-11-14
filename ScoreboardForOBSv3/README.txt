SCOREBOARD FOR OBS v3 BY POKOTO
================================

1. INTRODUZIONE
---------------
Scoreboard for OBS v3 è un'applicazione Windows per gestire i dati del tabellone e la grafica OBS durante partite di hockey.

L'applicazione gestisce:
- squadre Home e Visitor;
- nomi, colori e loghi delle squadre;
- punteggio e periodo corrente;
- roster delle squadre;
- Game Clock e Intermission;
- penalità;
- marcatori e assist;
- Function Fields;
- registro degli eventi della partita;
- file TXT e immagini utilizzati da OBS.

2. PRIMO AVVIO E CONFIGURAZIONE
-------------------------------
Aprire SETUP e procedere così:
1. Selezionare OBS Output Folder.
2. Inserire i nomi Home e Visitor.
3. Selezionare i colori delle squadre.
4. Caricare i loghi.
5. Inserire i roster oppure caricarli da TXT.
6. Impostare Regular Period, Overtime e Intermission.
7. Impostare le durate predefinite delle penalità.
8. Controllare le opzioni di SETTINGS.
9. Configurare in OBS le sorgenti TXT e immagine generate.

Quando viene selezionata una cartella output, l'applicazione crea i TXT previsti che non esistono. I file già presenti non vengono sovrascritti né svuotati durante questa inizializzazione.

3. SCHEDA MATCH
---------------
La scheda MATCH contiene:
- nomi Home e Visitor;
- colori e punteggio;
- Goal + e Goal -;
- selezione del marcatore e dell'assist;
- selezione del periodo;
- START/STOP del Game Clock;
- regolazione manuale di minuti e secondi;
- Reset del Game Clock;
- timer Intermission;
- quattro slot penalità, due Home e due Visitor;
- regolazione manuale dei timer penalità;
- Function Fields.

La selezione del periodo usa i valori presenti nell'applicazione, inclusi i periodi regolamentari e l'eventuale Overtime.

4. GAME CLOCK E INTERMISSION
----------------------------
Premere START per avviare il Game Clock e STOP per fermarlo. I pulsanti +1 e -1 regolano minuti e secondi. Reset riporta il tempo alla durata configurata. L'Overtime usa la durata impostata in SETUP.

Intermission è indipendente dal Game Clock e dispone di avvio, arresto e preset propri.

Le penalità attive diminuiscono insieme al Game Clock. Quando il Game Clock è fermo, anche le penalità si fermano. Dopo un riavvio dell'applicazione, le penalità recuperate restano in pausa fino alla pressione di START.

5. GOAL
-------
1. Premere GOAL per la squadra interessata.
2. Selezionare il marcatore dal roster.
3. Se necessario, selezionare l'assist.
4. Confermare.

Il punteggio viene aggiornato e il goal viene registrato nel log. Auto-write Goal può aggiornare automaticamente i Function Fields collegati al goal e all'assist; l'opzione deve essere abilitata nelle impostazioni e/o nel dialogo Goal.

6. PENALITÀ
-----------
Sono disponibili due slot Home e due slot Visitor.

Per aggiungere o modificare una penalità:
1. Premere pen nello slot.
2. Selezionare il giocatore dal roster.
3. Selezionare il tipo di penalità.
4. Controllare la durata proposta.
5. Modificare eventualmente minuti e secondi.
6. Premere Save.

I tipi disponibili sono NONE, Minor Penalty, Double Minor Penalty e Major Penalty. Le durate predefinite sono configurabili in SETUP. Cancel annulla l'operazione; Delete Penalty elimina la penalità. I pulsanti + e - nella scheda MATCH regolano direttamente il tempo.

Ogni slot usa due TXT distinti: uno per il giocatore e uno per il tempo residuo. Le penalità attive vengono recuperate dopo il riavvio leggendo questi file.

Quando una penalità viene eliminata o arriva a zero, l'interfaccia mostra Player 00 e Timer 00:00. I due TXT dello slot vengono svuotati.

Auto-write Penalty controlla l'aggiornamento automatico dei Function Fields collegati alla penalità, quando previsto dall'operazione.

7. FUNCTION FIELDS
------------------
I Function Fields sono campi destinati alle sorgenti OBS; ogni campo produce il proprio TXT. Possono contenere giocatori, marcatori, assist, descrizioni o informazioni di penalità.

Auto-write Goal e Auto-write Penalty possono aggiornare automaticamente i campi collegati agli eventi. Gli altri campi sono modificabili manualmente nella sezione Function Texts.

8. SCHEDA LOG
-------------
La scheda LOG mostra il registro completo e colonne separate Home e Visitor. Il log scorre automaticamente. Export Log salva una copia; Delete All cancella il log.

RESET MATCH richiede conferma e cancella log, punteggi, goal, assist e penalità della partita. Ferma il Game Clock e lo riporta alla durata regolamentare configurata; ferma anche Intermission se attivo, senza cambiarne il tempo residuo. Il periodo, i Function Fields, Setup, Settings e i file JSON restano invariati. I TXT della partita vengono aggiornati anche per OBS; le copie esportate manualmente non vengono modificate.

Gli eventi possono contenere periodo, Game Clock, squadra, tipo di evento, numero e nome del giocatore e assist. Le colonne Home e Visitor possono essere usate come due sorgenti Text indipendenti in OBS.

9. SCHEDA SETUP
---------------
Sono disponibili:
- OBS Output Folder;
- nomi Home e Visitor;
- colori e loghi;
- preset dimensione logo;
- roster e caricamento da TXT;
- Regular Period;
- Overtime;
- Intermission;
- durate Minor e Major delle penalità;
- pulsante README.

Formato consigliato del roster:
02 ROSSI EMILIO
08 VERDI CARLO
14 BIANCHI MARCO

I roster alimentano le selezioni dei giocatori per goal e penalità.

10. SCHEDA SETTINGS
-------------------
Le impostazioni disponibili sono:
- Always On Top;
- Auto-write Goal;
- Auto-write Penalty;
- Import Settings;
- Export Settings.

Le impostazioni sono salvate in setup.json. Export Settings salva una configurazione scelta dall'utente; Import Settings carica una configurazione precedentemente esportata.

11. CARTELLA OUTPUT OBS
-----------------------
La cartella selezionata contiene i TXT e le immagini usati da OBS.
- I TXT mancanti vengono creati automaticamente.
- I nuovi file sono vuoti.
- I file esistenti vengono preservati.
- L'applicazione aggiorna i file durante l'uso.
- I nomi non devono essere modificati.

L'applicazione inizializza l'insieme centralizzato completo di 39 TXT noti al programma.

12. FILES FOR OBS - MAPPA TXT COMPLETA
--------------------------------------
La lista seguente corrisponde ai 39 nomi centralizzati dal programma.

TEAMS
-----
team_left.txt
-> Nome squadra Home.
team_right.txt
-> Nome squadra Visitor.

SCORE
-----
score_left.txt
-> Punteggio Home.
score_right.txt
-> Punteggio Visitor.

PERIODO E GAME CLOCK
--------------------
period.txt
-> Periodo corrente.
clock.txt
-> Tempo residuo del Game Clock.

PENALITÀ HOME
-------------
playerpenhome.txt
-> Giocatore della prima penalità Home.
chronometerpenhome.txt
-> Tempo della prima penalità Home.
playerpenhome2.txt
-> Giocatore della seconda penalità Home.
chronometerpenhome2.txt
-> Tempo della seconda penalità Home.

PENALITÀ VISITOR
----------------
playerpenvisitors.txt
-> Giocatore della prima penalità Visitor.
chronometerpenvisitors.txt
-> Tempo della prima penalità Visitor.
playerpenvisitors2.txt
-> Giocatore della seconda penalità Visitor.
chronometerpenvisitors2.txt
-> Tempo della seconda penalità Visitor.

ROSTER DELLE SQUADRE
--------------------
roster_left.txt
-> Roster Home salvato o esportato.
roster_right.txt
-> Roster Visitor salvato o esportato.

FUNCTION FIELDS HOME
--------------------
fnchome1roster.txt
-> Giocatore del primo Function Field Home.
fnchome1descr.txt
-> Descrizione del primo Function Field Home.
fnchome2roster.txt
-> Giocatore del secondo Function Field Home.
fnchome2descr.txt
-> Descrizione del secondo Function Field Home.
fnchome3descr.txt
-> Descrizione del terzo Function Field Home.
fnchome4descr.txt
-> Descrizione del quarto Function Field Home.
fnchome5descr.txt
-> Descrizione del quinto Function Field Home.
fnchome6descr.txt
-> Descrizione del sesto Function Field Home.

FUNCTION FIELDS VISITOR
-----------------------
fncvisit1roster.txt
-> Giocatore del primo Function Field Visitor.
fncvisit1descr.txt
-> Descrizione del primo Function Field Visitor.
fncvisit2roster.txt
-> Giocatore del secondo Function Field Visitor.
fncvisit2descr.txt
-> Descrizione del secondo Function Field Visitor.
fncvisit3descr.txt
-> Descrizione del terzo Function Field Visitor.
fncvisit4descr.txt
-> Descrizione del quarto Function Field Visitor.
fncvisit5descr.txt
-> Descrizione del quinto Function Field Visitor.
fncvisit6descr.txt
-> Descrizione del sesto Function Field Visitor.

GOAL
----
lastgoalhome.txt
-> Dati dell'ultimo goal Home, quando disponibili.
lastgoalvisit.txt
-> Dati dell'ultimo goal Visitor, quando disponibili.

REGISTRO DELLA PARTITA
----------------------
txtLog.txt
-> Registro completo degli eventi.
txtLogLeft.txt
-> Eventi Home per una sorgente OBS separata.
txtLogRight.txt
-> Eventi Visitor per una sorgente OBS separata.

ALTRI FILE TXT
--------------
README.txt
-> Questa guida utente.
log.txt
-> File TXT disponibile per operazioni di log o esportazione.

13. FILE TXT DELLE PENALITÀ
---------------------------
Ogni slot usa due file distinti: uno per il giocatore e uno per il tempo MM:SS.

- Home 1: playerpenhome.txt e chronometerpenhome.txt;
- Home 2: playerpenhome2.txt e chronometerpenhome2.txt;
- Visitor 1: playerpenvisitors.txt e chronometerpenvisitors.txt;
- Visitor 2: playerpenvisitors2.txt e chronometerpenvisitors2.txt.

Questi file consentono il recupero dopo il riavvio. Il recupero non avvia il countdown: le penalità restano ferme fino all'avvio del Game Clock.

14. FILE IMMAGINE PER OBS
-------------------------
imglogohome.png
-> Logo squadra Home.

imglogovisit.png
-> Logo squadra Visitor.

imagehomecolor.jpg
-> Immagine del colore Home.

imagevisitcolor.jpg
-> Immagine del colore Visitor.

team_left_color.png
-> Immagine colore locale Home.

team_right_color.png
-> Immagine colore locale Visitor.

I loghi importati vengono ridimensionati secondo il preset scelto e salvati con i nomi fissi previsti da OBS. Non rinominare i file collegati alle sorgenti OBS.

15. UTILIZZO DEI FILE IN OBS
----------------------------
1. Usare in OBS la stessa cartella indicata in OBS Output Folder.
2. Creare una sorgente Text per ogni TXT necessario.
3. Indicare il percorso completo del file.
4. Usare sorgenti immagine per i loghi e le immagini indicate.
5. Non rinominare i file.
6. Controllare gli aggiornamenti durante la partita.

Per le penalità creare sorgenti separate per giocatore e timer di ogni slot.

16. NOTE OPERATIVE
------------------
- Un TXT vuoto indica che non c'è alcun valore da visualizzare.
- Una penalità inattiva lascia vuoti entrambi i propri TXT.
- Le impostazioni possono essere esportate per conservarne una copia.
- Il pulsante README in SETTINGS apre questa guida.
