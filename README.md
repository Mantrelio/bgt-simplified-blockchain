# Supaprastinta blokų grandinė – v0.1

C# konsolinė programa, imituojanti vietinę blokų grandinę viename procese.
Generuojami vartotojai ir transakcijos, sudaromi blokai, ieškomas darbo įrodymas
(Proof-of-Work, PoW), tikrinami duomenys ir atnaujinami balansai.
Naudojamas sąskaitų modelis, nuoseklus kasimas ir pirmojo darbo maišos funkcija.

## Kompiliavimas ir paleidimas

Reikia **.NET 10 SDK**. Papildomų NuGet paketų nėra.
Komandas vykdykite repozitorijos šakniniame kataloge (pavyzdžiai skirti PowerShell):

```powershell
dotnet --version
dotnet build -c Release
dotnet run -c Release --no-build
```

Išvestį galima išsaugoti:

```powershell
dotnet run -c Release --no-build | Tee-Object -FilePath simulation.log
```

## Nustatymai ir atkuriamumas

Numatytieji nustatymai pateikti [SimulationConfig.cs](Simulation/SimulationConfig.cs):

| Parametras | Reikšmė |
| --- | ---: |
| Vartotojų skaičius | 1 000 |
| Transakcijų skaičius | 10 000 |
| `RandomSeed` | 42 |
| Bloko formato versija | 1 |
| Sudėtingumas | 3 |
| Didžiausias kasimo bandymų skaičius vienam kandidatui | 100 000 |

Bloke gali būti iki 100 transakcijų. Vartotojo pradinis balansas generuojamas
nuo 100 iki 1 000 000, mokėjimo suma – nuo 1 iki 1 000 imtinai.
Siuntėjas ir gavėjas visada skirtingi. Bendras transakcijų `sequence` didėja nuo 1.

Vienas bendras `System.Random` objektas generuoja balansus, mokėjimus ir maišo
atrankos tvarką. Ta pati konfigūracija, seed ir vykdymo aplinka leidžia pakartoti
įvesties duomenis.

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

`TransactionRoot` yra pagal bloko tvarką be skirtukų sujungtų 64 ženklų
transakcijų ID teksto UTF-8 baitų maiša.
Bloko maiša apskaičiuojama iš šešių antraštės laukų:

```text
previousHash|timestamp|version|transactionRoot|nonce|difficulty
```

Čia taip pat naudojami UTF-8 baitai be eilutės pabaigos. Laiko žyma – UTC Unix
sekundės. Turinį su antrašte susieja `TransactionRoot`. Vienodi transakcijos
laukai duoda vienodą ID, o fiksuota antraštė – vienodą bloko maišą.

### Genesis

Pradinis blokas yra aukštyje 0: `PreviousHash` sudaro 64 nuliai,
`Timestamp = 0`, `Version = 1`, `Nonce = 0`, `Difficulty = 0`.
Transakcijų nėra, jų šaknis yra `SimpleHash` nuo tuščios baitų sekos.
**Genesis yra PoW išimtis**: jam neprivalomas prefiksas `000`.
Galutinėje suvestinėje jis neįskaičiuojamas į priimtų blokų skaičių.

## Atranka, kasimas ir priėmimas

1. Fondas sumaišomas ir be pasikartojimų tikrinamos transakcijos, kol atrenkama
   iki 100 vykdytinų mokėjimų arba baigiasi fondas. Mokėjimai iš eilės taikomi
   laikinai balansų kopijai; tikrieji balansai atrankos metu nesikeičia.
2. Netinkamos transakcijos atmetamos su priežastimi. Nepakankamo balanso arba
   gavėjo balanso perpildymo atvejai atidedami, paliekant mokėjimus fonde.
3. Kandidato `nonce` didinamas nuo nulio, nekeičiant kitų antraštės laukų.
   Kai sudėtingumas 3, perskaičiuota maiša turi prasidėti bent `000`.
4. Iškastas blokas tikrinamas iš naujo: ankstesnė maiša, versija, sudėtingumas,
   transakcijų skaičius, PoW, šaknis, transakcijų ID, pasikartojimai ir mokėjimų
   vykdymas iš eilės naujoje laikinoje balansų kopijoje.
5. Tik po sėkmingos patikros atnaujinami balansai, registruojami patvirtinti ID,
   pašalinami įtraukti mokėjimai ir blokas pridedamas prie grandinės.

Atmetimo priežastys apima nežinomus dalyvius, neteigiamą sumą, vienodus dalyvius,
neteisingą ID ir jau patvirtintą mokėjimą. Atranka taip pat aptinka pasikartojantį
ID. Dalį netinkamų laukų iš karto atmeta transakcijos konstruktorius.

Jei visas atrankos perėjimas nesurenka nė vieno mokėjimo, simuliacija sustoja.
Atmetimų ir atidėjimų istorija pateikiama prieš galutinę suvestinę. Tas pats
mokėjimas istorijoje gali būti atidėtas kelis kartus ir vėliau įtrauktas.
Išnaudojus 100 000 kasimo bandymų simuliacija taip pat sustoja, kandidato
nepriimdama. Bloko validavimo klaida sukelia išimtį prieš pritaikant jo pokyčius.

## Paleidimo rezultatai

Patikrintas visas rinkinys su numatytaisiais nustatymais.
Pirmojo priimto bloko išvestis:

```text
Created candidate block with 100 transactions.
Accepted block at height 1
Transactions: 100
Previous hash: f972c235ba60e9cf5ca5ea0efcdc10730a3fffba9bdfd8e49f9bfc3d703ed405
Transaction root: 3ebd4bc9dcb823fa92f5b986c495572edf3b5af86a2370b9ccc6f0f34c98d01c
Hash: 000ff6455336a00b719daceef38dc96385c9d7ac10511690c1aa7122261594ad
Difficulty: 3
Nonce: 483
Mining attempts: 484
Mining time: 7.330 ms
```

To paties paleidimo galutinė suvestinė:

```text
Simulation summary
Users: 1000
Transactions: 10000
Accepted blocks (excluding genesis): 100
Included payments: 9996
Rejected payments: 0
Remaining payments: 4
Initial funds: 488463869
Final funds: 488463869
Total runtime: 1.748 s
```

Keturi mokėjimai liko dėl nepakankamų siuntėjų balansų; visas atrankos perėjimas
nebesukūrė pažangos. Kasimo bandymų skaičius apima sėkmingą bandymą.
Kasimo laikas matuoja kasimo metodo vykdymą, bendras laikas apima duomenų
generavimą, įrašymą ir simuliaciją. Tai vieno paleidimo rezultatai, ne spartos tyrimas.

## Šaltiniai ir DI naudojimas

[Common/SimpleHash.cs](Common/SimpleHash.cs) paimtas iš ankstesnio darbo
[`Mantrelio/bgt-hash-generator`](https://github.com/Mantrelio/bgt-hash-generator).

2026-12-17 README rengti ir tikrinti naudotas OpenAI ChatGPT/Codex.
Užklausa: „parašyk readme failą, pagal v0.1 reikalavimus PDF faile“, vėliau
patvirtintas parengto plano įgyvendinimas. Įrankis peržiūrėjo užduotį ir kodą,
parengė dokumentaciją, paleido visą bei mažą simuliaciją laikinoje kopijoje ir
surinko šiame faile pateiktą išvestį. Programos kodas šio darbo metu nekeistas.
Šis įrašas apima šio README rengimą;

Įrankis taip pat naudotas užduoties reikalavimams sekti, bei C# sintaksės tikslinimui.
