# Detyra 2 — Kërkimi i informuar, SAT, CSP, Local Search

```bash
dotnet run -c Release --project AI_Detyra2
```

Menu interaktive, ose direkt: `-- queens`, `-- sat`, `-- killer`, `-- torso [easy|medium] [sekonda]`, `-- all`.

| # | Problemi | Metoda | Kodi |
|---|----------|--------|------|
| 1 | Blocked N-Queens | A* + 3 heuristika + 1 e pranueshme | [BlockedQueensSolver.cs](AI_Detyra2/BlockedQueens/BlockedQueensSolver.cs) |
| 2 | Ulja e mysafirëve | Formula SAT (CNF) | [SeatingFormula.cs](AI_Detyra2/Seating/SeatingFormula.cs) |
| 3 | Killer Sudoku | CSP: backtracking + MRV + forward checking | [KillerSudokuSolver.cs](AI_Detyra2/KillerSudoku/KillerSudokuSolver.cs) |
| 4 | Torso Decompositions | Simulated Annealing | [TorsoSolver.cs](AI_Detyra2/Torso/TorsoSolver.cs) |

---

## 1. Blocked N-Queens (A*)

**Problemi.** Tabelë N × N ku disa qeliza janë të bllokuara. Vendos N mbretëresha në qeliza të lira ashtu që asnjë
nuk sulmon tjetrën (rresht, kolonë, diagonale).

**Formulimi si problem kërkimi.**
- Gjendja: mbretëreshat në rreshtat 0..k−1 (nga një për rresht).
- Veprimi: vendos mbretëreshën në rreshtin k, në një qelizë të lirë (jo e bllokuar, jo e sulmuar).
- Kostoja e veprimit: 1, pra g(n) = k.
- Qëllimi: k = N.

**A\*:** zgjerohet nyja me f(n) = g(n) + h(n) më të vogël. Kur f është e barabartë, preferohet nyja më e thellë.

**Heuristikat** (k = mbretëresha të vendosura, F = qeliza të lira në rreshtat e mbetur):

| | Përkufizimi | E pranueshme? |
|---|---|---|
| h1 | N − k (mbretëresha të mbetura) | Po: duhen saktësisht N − k veprime |
| h2 | qeliza të humbura = N·(N−k) − F | Jo: mund të jetë shumë më e madhe se N − k |
| h3 | N − k, ose ∞ nëse një rresht i mbetur nuk ka asnjë qelizë të lirë (forward checking) | Po |

**Rezultatet** (~15% qeliza të bllokuara, kufiri 100 000 nyje):

| N | h1 | h2 | h3 | hA |
|---|---|---|---|---|
| 8 | 51 | 23 | 25 | **8** |
| 12 | 313 | 411 | 152 | **23** |
| 16 | 3 333 | 3 031 | 1 370 | **290** |
| 20 | 20 789 | 52 100 | 8 787 | **214** |
| 30 | kufiri | kufiri | kufiri | **6 739** |

(numri i nyjeve të zgjeruara)

**Çfarë tregojnë rezultatet:**
- h1 e bën f konstante (f = N për çdo nyje), kështu A* sillet si DFS i verbër.
- h2 udhëzon drejt vendosjeve që lënë më shumë hapësirë, por meqë rritet shumë me thellësinë, A* hap shumë nyje të cekëta.
  Për më tepër, s'është e pranueshme.
- h3 ndihmon sepse i prish rrugët qorre herët (h = ∞), por zgjedh ende rastësisht midis vendosjeve të mira.

**Heuristika e propozuar e pranueshme (hA).** Kombinojmë pjesët e mira:
- hA = N − k, ose ∞ nëse (a) një rresht i mbetur nuk ka qelizë të lirë, ose (b) numri i kolonave që kanë ende qeliza
  të lira është më i vogël se N − k.
- Barazimet midis nyjeve me të njëjtën f zgjidhen me h2 (më pak qeliza të humbura = më mirë).

Pse është e pranueshme: kur hA është e fundme, ajo është saktësisht N − k = kostoja reale e mbetur. Vlera ∞ jepet
vetëm kur nga ajo gjendje vërtet nuk arrihet qëllimi (rreshti ose kolonat nuk mjaftojnë), pra nuk mbivlerësohet
asnjëherë h*(n). h2 përdoret vetëm për renditjen e barazimeve, ndaj nuk ndikon në pranueshmëri. Në tabelë shihet se
hA zgjeron më së paku nyje në çdo instancë.

---

## 2. SAT — ulja e mysafirëve

**Variablat:** x(g, t) = true nëse mysafiri g ulet në tavolinën t, për g = 1..100 dhe t = 1..10 (1000 variabla).

**Të dhënat:** P = çiftet që nuk mund të ulen bashkë, B = çiftet që duhet të ulen bashkë, M / F = meshkujt / femrat.

**Formula** (konjunksion i të gjitha klauzolave më poshtë):

1. Çdo mysafir ulet të paktën në një tavolinë:
   ∀g: x(g,1) ∨ x(g,2) ∨ … ∨ x(g,10)
2. Çdo mysafir ulet të shumtën në një tavolinë:
   ∀g, ∀t < t′: ¬x(g,t) ∨ ¬x(g,t′)
3. Asnjë tavolinë nuk ka më shumë se 10 mysafirë. Për çdo grup prej 11 mysafirësh, të paktën njëri nuk ulet te t:
   ∀t, ∀ grup {g1..g11}: ¬x(g1,t) ∨ ¬x(g2,t) ∨ … ∨ ¬x(g11,t)
4. Çiftet që nuk ulen bashkë:
   ∀(a,b) ∈ P, ∀t: ¬x(a,t) ∨ ¬x(b,t)
5. Çiftet që ulen bashkë, x(a,t) ↔ x(b,t):
   ∀(a,b) ∈ B, ∀t: (¬x(a,t) ∨ x(b,t)) ∧ (x(a,t) ∨ ¬x(b,t))
6. Gjinia: |M_t − F_t| ≤ 3. Meqë çdo tavolinë ka 10 veta, kjo do të thotë të shumtën 6 meshkuj dhe të shumtën
   6 femra. Për çdo grup prej 7 meshkujsh (ose 7 femrash), të paktën njëri nuk ulet te t:
   ∀t, ∀ grup {m1..m7} ⊆ M: ¬x(m1,t) ∨ … ∨ ¬x(m7,t)
   ∀t, ∀ grup {f1..f7} ⊆ F: ¬x(f1,t) ∨ … ∨ ¬x(f7,t)

**Pse mjaftojnë:**
- Nga (1) dhe (2), çdo mysafir ulet saktësisht në një tavolinë.
- Ka 100 mysafirë dhe 10 tavolina, dhe sipas (3) asnjë nuk ka më shumë se 10. Pra secila ka saktësisht 10.
- Me 10 veta, M ≤ 6 dhe F ≤ 6 japin 4 ≤ M ≤ 6, pra |M − F| ∈ {0, 2}, që është ≤ 3.

Formula është në CNF (konjunksion klauzolash), pra mund t'i jepet drejtpërdrejt një SAT solver-i: ai gjen një
vlerësim të variablave që i bën të gjitha klauzolat të vërteta, ose tregon që s'ka.

**Në kod** (`-- sat`). Për një instancë shembull (100 mysafirë: tek = mashkull, çift = femër; 5 çifte që s'ulen
bashkë, 3 që ulen bashkë), programi ndërton klauzolat e rregullave (1), (2), (4), (5) dhe shtyp sa janë dhe disa
shembuj:

| Rregulli | Klauzola |
|---|---|
| (1) | 100 |
| (2) | 4 500 |
| (4) | 50 |
| (5) | 60 |
| (3) | C(100, 11) × 10 ≈ 1.4 × 10^15 |
| (6) | (C(50, 7) + C(50, 7)) × 10 ≈ 2 × 10^9 |

Rregullat (3) dhe (6) janë shumë të mëdha për t'u gjeneruar, ndaj programi shtyp vetëm numrin dhe një klauzolë shembull.
Si përkufizim formula është e saktë. Për ta zgjidhur në praktikë, këto dy rregulla do të shkruheshin me variabla
numëruese që e bëjnë formulën të vogël.

---

## 3. Killer Sudoku (CSP)

**Formulimi si CSP:**
- Variablat: 81 qelizat.
- Domeni: {1..9}.
- Kufizimet: AllDiff për çdo rresht, kolonë dhe kuti 3 × 3. Për çdo kafaz: AllDiff, dhe shuma e qelizave = shuma e kafazit.

**Algoritmi:** backtracking search me:
- **MRV:** zgjidhet qeliza me më pak vlera të mbetura.
- **Forward checking:** pas çdo caktimi, vlera hiqet nga domenet e fqinjëve (rresht, kolonë, kuti, kafaz).
- **Konsistencë e kafazit:** për çdo kafaz llogariten paraprakisht bashkësitë e shifrave me madhësinë dhe shumën e
  duhur (p.sh. kafaz me 2 qeliza dhe shumë 4 → vetëm {1,3}). Nga domenet hiqen shifrat që s'shfaqen në asnjë
  kombinim që përputhet me gjendjen aktuale.

**Rezultati.** Puzzle me 34 kafaze dhe pa shifra të dhëna ([KillerPuzzle.cs](AI_Detyra2/KillerSudoku/KillerPuzzle.cs)).
Zgjidhet në ~6 500 nyje (~30 ms). Solver-i kërkon edhe një zgjidhje të dytë dhe nuk e gjen, pra zgjidhja është unike.

---

## 4. Torso Decompositions (metaheuristikë)

**Problemi** ([SpOC-3](https://github.com/esa/SpOC3/tree/main/Challenge%201%20Torso%20Decompositions)). Jepet një graf.
Zgjidhja është x = [p1..pn, t]: një permutacion i nyjeve dhe një prag t.
- Permutacioni orienton brinjët: u → v nëse u del para v.
- Nga e majta në të djathtë, fqinjët dalës të çdo nyjeje lidhen mes tyre (fill-in).
- Torso = n − t nyjet e fundit. Width = outdegree maksimal brenda torsos.
- Dy objektiva: torso sa më e madhe (t sa më i vogël) dhe width sa më e vogël. Vlerësimi bëhet me hypervolume, me
  deri në 20 zgjidhje.

**Algoritmi: Simulated Annealing** (kap. 4.1). Për disa madhësi të caktuara të torsos
(1357, 300, 200, 150, 100, 75, 50, 25, 10) bëjmë nga një kërkim të veçantë:
- **Llogaritja e width-it:** fill-in-i bëhet saktësisht si në përshkrim. Për çdo nyje, sipas radhës, fqinjët e saj
  dalës lidhen mes vete. Kjo kontrollohet me shembullin zyrtar (t = 6 → size 4, width 2).
- **Zgjidhja fillestare:** renditja *minimum degree* (eliminohet gjithmonë nyja me shkallën më të vogël).
- **Fqinji:** ndërrohen vendet e dy nyjeve, njëra nga torso dhe tjetra e rastësishme.
- **Kostoja:** width × n + (numri i nyjeve në torso që e kanë këtë width). Width vjen e para. Pjesa e dytë e ndan
  zgjidhjen me 3 nyje me width 20 nga ajo me 1 nyje me width 20, që ndryshe do të kishin kosto të njëjtë dhe SA
  nuk do të dinte nga të shkojë.
- **Pranimi:** përmirësimet pranohen gjithmonë. Përkeqësimet pranohen me probabilitet e^(−Δ/T), ku T ulet
  gjeometrikisht nga 2 në 0.05.
- **Në fund:** për çdo madhësi merret permutacioni më i mirë i gjetur. Një zgjidhje për një torso më të madhe vlen
  edhe për një më të vogël, sepse heqja e nyjeve nga torso nuk e rrit width-in. Zgjidhjet ruhen në
  `torso_<niveli>_submission.json`.

**Rezultati** (easy: n = 1357, m = 2280; 120 s gjithsej, ~24 000 iteracione):

| size | t | width (min-degree) | width (SA) |
|---|---|---|---|
| 1357 | 0 | 21 | 21 |
| 300 | 1057 | 21 | 21 |
| 200 | 1157 | 21 | 21 |
| 150 | 1207 | 21 | 21 |
| 100 | 1257 | 21 | 19 |
| 75 | 1282 | 21 | 15 |
| 50 | 1307 | 21 | 6 |
| 25 | 1332 | 21 | 3 |
| 10 | 1347 | 9 | 2 |

- **Torso të vogla (≤ 100):** SA e ul width-in shumë, p.sh. size 25: 21 → 3.
- **Torso të mëdha:** mbeten 21. Grafi ka një "bërthamë" të dendur dhe çdo torso e madhe e përfshin atë.
- **Rastësia:** rezultatet ndryshojnë pak nga një ekzekutim në tjetrin, sepse SA është algoritëm i rastësishëm.
  Me më shumë kohë (p.sh. `-- torso easy 300`) zakonisht dalin më të mira.
