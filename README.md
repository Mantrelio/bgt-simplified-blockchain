# Supaprastinta blokų grandinė – v0.2

C# konsolinė programa, imituojanti vietinę blokų grandinę viename procese.
Generuojami vartotojai ir transakcijos, sudaromi blokai, ieškomas darbo įrodymas
(Proof-of-Work, PoW), tikrinami duomenys ir atnaujinami balansai.
Naudojamas sąskaitų modelis, nuoseklus kasimas ir pirmojo darbo maišos funkcija.
v0.2 transakcijas susieja Merkle medžiu, kiekvienam aukščiui sudaro penkis
kandidatus ir turi automatinius Merkle bei validavimo testus.

## Kompiliavimas ir paleidimas

Reikia **.NET 10 SDK**. Pati programa papildomų NuGet paketų nenaudoja;
testams automatiškai atkuriami `Microsoft.NET.Test.Sdk`, `xunit` ir
`xunit.runner.visualstudio` paketai.
Komandas vykdykite repozitorijos šakniniame kataloge (pavyzdžiai skirti PowerShell):

```powershell
dotnet --version
dotnet build -c Release
dotnet run -c Release --no-build
```

Visi teisingumo testai:

```powershell
dotnet test Tests/MerkleTreeTests.csproj -c Release
```

## Nustatymai ir atkuriamumas

Numatytieji nustatymai pateikti [SimulationConfig.cs](Simulation/SimulationConfig.cs):

| Parametras | Reikšmė |
| --- | ---: |
| Vartotojų skaičius | 1 000 |
| Transakcijų skaičius | 10 000 |
| `RandomSeed` | 42 |
| Bloko formato versija (ne projekto leidimo numeris) | 1 |
| Sudėtingumas | 3 |
| Kandidatų skaičius vienam aukščiui | 5 |
| Pradinis bandymų biudžetas vienam kandidatui per raundą | 100 000 |
| Bendras bandymų limitas vienam kandidatui | 1 000 000 |

Bloke gali būti iki 100 transakcijų. Vartotojo pradinis balansas generuojamas
nuo 100 iki 1 000 000, mokėjimo suma – nuo 1 iki 1 000 imtinai.
Siuntėjas ir gavėjas visada skirtingi. Bendras transakcijų `sequence` didėja nuo 1.

Vienas bendras `System.Random` objektas generuoja balansus, mokėjimus ir maišo
atrankos tvarką. Ta pati konfigūracija, seed ir vykdymo aplinka leidžia pakartoti
įvesties duomenis.
Generatorius praleidžia jau sugeneruotą ID; tokiu atveju `sequence` gali turėti
tarpų. Antraštės laikas imamas iš dabartinio UTC laiko, todėl seed neužfiksuoja
bloko maišos, rasto `nonce` ar kasimo trukmės.

Prieš vykdant mokėjimus įrašomi failai:

| Failas | Turinys |
| --- | --- |
| `output/initial-state.json` | Vartotojų vardai, identifikatoriai ir pradiniai balansai. |
| `output/transactions.json` | Visos sugeneruotos transakcijos pradine tvarka su jų ID. |

Kitas paleidimas šiuos failus perrašo. Programa jų nenuskaito kaip įvesties:
kiekvieną kartą generuoja duomenis iš naujo. Galutinė grandinė ir galutiniai
balansai į failus neišsaugomi.

## Duomenų modelis ir maiša

| Modelis | Laukai |
| --- | --- |
| `User` | `Name`, `PublicKey`, `InitialBalance`. |
| `Transaction` | `Sender`, `Receiver`, `Amount`, `Sequence`, `TransactionId`. |
| `Block` | `PreviousHash`, `Timestamp`, `Version`, `TransactionRoot`, `Nonce`, `Difficulty`, tvarkingas `Transactions` sąrašas. |

Vartotojų identifikatoriai yra unikalūs 32 ženklų šešioliktainiai numeriai,
imituojantys viešuosius raktus.
Sumoms ir balansams naudojamas `long`. Dabartiniai balansai saugomi atskirame
žodyne; `InitialBalance` lieka nepakeistas.

### Serializacija

`SimpleHash` grąžina 64 mažųjų šešioliktainių ženklų maišą su išsaugotais
pradiniais nuliais. Transakcijos ID skaičiuojamas iš teksto UTF-8 baitų:

```text
sender|receiver|amount|sequence
```

Laukų tvarka fiksuota, skirtukas `|` negali būti siuntėjo ar gavėjo reikšmėje.
Skaičiai rašomi dešimtaine forma be grupavimo ar papildomų pradinių nulių;
eilutės pabaiga nepridedama. Pats ID į įvestį neįtraukiamas. `sequence`
atskiria tos pačios sumos mokėjimus tarp tų pačių dalyvių.
Kūrimas ir patikra naudoja tą patį `CalculateTransactionId()` metodą.

Bloko maiša apskaičiuojama iš šešių antraštės laukų:

```text
previousHash|timestamp|version|transactionRoot|nonce|difficulty
```

Čia taip pat naudojami UTF-8 baitai be eilutės pabaigos. Laiko žyma – UTC Unix
sekundės. Turinį su antrašte susieja `TransactionRoot`. Vienodi transakcijos
laukai duoda vienodą ID, o fiksuota antraštė – vienodą bloko maišą.

### Merkle šaknis

`TransactionRoot` skaičiuojama [MerkleTree.cs](Common/MerkleTree.cs).
Lapai yra transakcijų ID jų tvarka bloke. Vidinis mazgas yra
`H(kairiojo baitai || dešiniojo baitai)`: abi hex reikšmės prieš maišą
dekoduojamos į baitus. Kiekviename lygyje neporinis paskutinis mazgas
poruojamas su savo kopija. Vienas lapas pats yra šaknis; tuščio sąrašo
šaknis – `H(tuščia baitų seka)`. Tai pakeičia v0.1 naudotą sujungtų ID teksto maišą.

### Genesis

Pradinis blokas yra aukštyje 0: `PreviousHash` sudaro 64 nuliai,
`Timestamp = 0`, `Version = 1`, `Nonce = 0`, `Difficulty = 0`.
Transakcijų nėra, jų šaknis yra `SimpleHash` nuo tuščios baitų sekos.
**Genesis yra PoW išimtis**: jam neprivalomas prefiksas `000`.
Galutinėje suvestinėje jis neįskaičiuojamas į priimtų blokų skaičių.

## Atranka, kasimas ir priėmimas

1. Tam pačiam aukščiui sudaromi penki kandidatai su tuo pačiu `PreviousHash`.
   Kiekvienam atskirai sumaišomas fondas ir atrenkama iki 100 mokėjimų.
   Jie iš eilės taikomi atskirai laikinai balansų kopijai, pradedant nuo tos
   pačios patvirtintos būsenos. Kandidatų mokėjimai gali persidengti;
   viename kandidate ID nesikartoja.
2. Netinkamos transakcijos atmetamos su priežastimi. Nepakankamo balanso arba
   gavėjo balanso perpildymo atvejai atidedami, paliekant mokėjimus fonde.
3. Kandidatai kasami nuosekliai, tvarka 1–5. `nonce` didinamas nuo nulio,
   nekeičiant kitų antraštės laukų. Kai sudėtingumas 3, perskaičiuota maiša
   turi prasidėti bent `000`. Užbaigus visą raundą laimi pirmas sėkmingas
   kandidatas šia tvarka. Jei nepavyko nė vienam, kito raundo bandymų biudžetas
   dvigubinamas ir tęsiama nuo dar netikrinto `nonce`, neviršijant bendro
   limito vienam kandidatui. Sudėtingumas nemažinamas.
4. Iškastas blokas tikrinamas iš naujo: ankstesnė maiša, versija, sudėtingumas,
   transakcijų skaičius, PoW, šaknis, transakcijų ID, pasikartojimai ir mokėjimų
   vykdymas iš eilės naujoje laikinoje balansų kopijoje.
5. Tik po sėkmingos patikros pritaikomi laimėtojo mokėjimai: atnaujinami balansai,
   registruojami patvirtinti ID, pašalinami įtraukti mokėjimai ir pridedamas blokas.
   Nelaimėję kandidatai balansų nekeičia, jų mokėjimai vien dėl pralaimėjimo
   nepašalinami. Kitam aukščiui kandidatai kuriami iš naujo.

Atmetimo priežastys apima nežinomus dalyvius, neteigiamą sumą, vienodus dalyvius,
neteisingą ID ir jau patvirtintą mokėjimą. Atranka taip pat aptinka pasikartojantį
ID. Dalį netinkamų laukų iš karto atmeta transakcijos konstruktorius.
**Apribojimas:** atskiro validavimo etapo prieš priimant į fondą dar nėra.
Generatorius užtikrina savo duomenų laukus ir ID unikalumą, o bendroji
transakcijų patikra vyksta atrenkant kandidatą ir tikrinant iškastą bloką.
ID patikra įrodo duomenų vientisumą, bet neatstoja siuntėjo parašo.

Jei visas atrankos perėjimas nesurenka nė vieno mokėjimo, simuliacija sustoja.
Atmetimų ir atidėjimų istorija pateikiama prieš galutinę suvestinę. Tas pats
mokėjimas istorijoje gali būti atidėtas kelis kartus ir vėliau įtrauktas.
Jei nė vienas kandidatas neranda sprendimo iki bendro bandymų limito,
simuliacija sustoja bloko nepriimdama. Bloko validavimo klaida sukelia išimtį
prieš pritaikant jo pokyčius.

Tai nėra P2P konsensusas: vienas procesas valdo bendrą fondą, būseną ir
laimėtojo pasirinkimą. Nėra nepriklausomų tinklo mazgų, blokų sklaidos ar
konkuruojančių grandinės šakų suderinimo.

## Paleidimo rezultatai

Patikrintas visas rinkinys su numatytaisiais nustatymais laikinoje
projekto kopijoje: Windows x64, .NET SDK 10.0.404, runtime 10.0.15, `Release`.
Pirmojo aukščio kandidatų varžybų ir priimto bloko konsolės išvestis:

```text
Candidate 1 at height 1: 100 transactions.
Candidate 2 at height 1: 100 transactions.
Candidate 3 at height 1: 100 transactions.
Candidate 4 at height 1: 100 transactions.
Candidate 5 at height 1: 100 transactions.
Round 1, candidate 1: 5146/100000 attempts, 87.806 ms, valid hash found. Total: 5146 attempts, 87.806 ms.
Round 1, candidate 2: 13813/100000 attempts, 224.698 ms, valid hash found. Total: 13813 attempts, 224.698 ms.
Round 1, candidate 3: 5581/100000 attempts, 89.684 ms, valid hash found. Total: 5581 attempts, 89.684 ms.
Round 1, candidate 4: 2958/100000 attempts, 46.652 ms, valid hash found. Total: 2958 attempts, 46.652 ms.
Round 1, candidate 5: 6116/100000 attempts, 95.733 ms, valid hash found. Total: 6116 attempts, 95.733 ms.
Winner: candidate 1 (first successful candidate in round 1).
Mining attempts: 5146
Mining time: 87.806 ms
Accepted block at height 1
Transactions: 100
Previous hash: f972c235ba60e9cf5ca5ea0efcdc10730a3fffba9bdfd8e49f9bfc3d703ed405
Transaction root: c545a3e58a897fcacab6efac7d13c6483ad068690ffb527c1204ee37f2aa3a47
Hash: 000ac7ff54e7de98e3ec6e912a435e560b750e02582bdeacf95b580aefe08bb9
Difficulty: 3
Nonce: 5145
```

To paties paleidimo galutinė suvestinė:

```text
Simulation summary
Users: 1000
Transactions: 10000
Accepted blocks (excluding genesis): 100
Included payments: 9995
Rejected payments: 0
Remaining payments: 5
Initial funds: 488463869
Final funds: 488463869
Total runtime: 5.017 s
```

Penki mokėjimai liko dėl nepakankamų siuntėjų balansų; visas atrankos perėjimas
nebesukūrė pažangos. Kasimo bandymų skaičius apima sėkmingą bandymą.
Kasimo laikas matuoja kasimo metodo vykdymą, bendras laikas apima duomenų
generavimą, įrašymą ir simuliaciją su konsolės išvestimi. Tai vieno paleidimo
rezultatai, ne spartos tyrimas. v0.3 palyginimas šiame etape dar neatliktas.

## Teisingumo testai

**21 iš 21 testo sėkmingas**, praleistų nėra. Mažas simuliacijos
pavyzdys papildomai paleistas atskirai ir taip pat sėkmingas.

| Scenarijai | Testų klasė | Rezultatas |
| --- | --- | --- |
| Merkle: 1, 2, 3, 5 lapai; pakeistas turinys ir tvarka | `MerkleTreeTests` | Praėjo; tikrintuose pakeitimuose kolizijų neaptikta. |
| Nulinė / neigiama suma, nežinomas gavėjas, pakeistas ID, patvirtintas mokėjimas | `TransactionValidationTests` | Praėjo; pateikiamos atmetimo priežastys. |
| Dubliuotas ID, bendrą balansą viršijantys mokėjimai, vykdymo tvarka | `BlockTransactionTests` | Praėjo; neleistinas rinkinys atmetamas. |
| Pakeistas turinys, netinkamas ankstesnis hash ar PoW, pakartotas mokėjimas | `BlockMerkleTests`, `BlockValidationTests` | Praėjo; patvirtinta būsena nepakinta. |
| Laikini balansai, penki persidengiantys kandidatai, mažesnis nei 100 mokėjimų blokas | `BlockCandidateTests` | Praėjo; pritaikomas tik laimėtojas, lėšų suma nekinta. |

## Šaltiniai ir DI naudojimas

[Common/SimpleHash.cs](Common/SimpleHash.cs) paimtas iš ankstesnio darbo
[`Mantrelio/bgt-hash-generator`](https://github.com/Mantrelio/bgt-hash-generator).

Atnaujinant v0.2 naudota užklausa: „I want you to update our readme for v0.2,
see the pdf for what should be included in the pdf, dont be redundant“, po jos –
„Implement the plan.“ Priimti dokumentacijos pataisymai patikrinti pagal PDF,
kodą, visą simuliaciją ir esamus testus. Aukščiau pateikti rezultatai pakeičia
ankstesnę v0.1 išvestį; programos kodas nekeistas.

Įrankis taip pat naudotas užduoties reikalavimams sekti bei C# sintaksei tikslinti.
Todėl v0.2 negalima laikyti versija, kurta be DI pagalbos.
