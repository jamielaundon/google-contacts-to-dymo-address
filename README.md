# Google Contacts To Dymo Address
Dymo Label Software is great for creating mailing labels, but keeping multiple addressbooks up to date is hard. Keep your contacts up to date in Google Contacts, and use this tool to convert them to a Dymo Addressbook suitable for opening in Dymo Label Software v8.5.1. This tool converts Google Contacts CSV files to Dymo Addressbook ABX files.

## Download and run

1. Open the [latest release](https://github.com/jamielaundon/google-contacts-to-dymo-address/releases/latest). Older versions are on the [releases page](https://github.com/jamielaundon/google-contacts-to-dymo-address/releases).
2. Under *Assets*, download `google-contacts-to-dymo-address.v<version>.zip`, for example `google-contacts-to-dymo-address.v1.1.0.zip`.
3. Extract the zip to a folder.
4. Put your exported `google.csv` in the same folder. The [step-by-step guide](#step-by-step-guide) explains how to export it.
5. Double-click `google-contacts-to-dymo-address.exe`. It creates `dymo.abx` in the same folder, ready to import into Dymo Label.

From v1.1.0, the program runs on 64-bit Windows with nothing else to install. v1.0.1 needs .NET Framework 4.5 or later, and its `CsvHelper.dll` must stay in the same folder as the program.

The program isn't code-signed, so Windows may show a warning the first time you run it. To continue, choose *More info* > *Run anyway*.

## Usage:

`google-contacts-to-dymo-address`

* Fixed input filename `google.csv`
* Fixed output filename `dymo.abx`

Both files are in the folder the tool is run from. An existing `dymo.abx` is overwritten.

The CSV must contain these columns: `Name`, `Given Name`, `Family Name` and `Address 1 - Formatted`. Exports that use other column names, such as `First Name` and `Last Name`, are not supported.

## Building from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet build src/google-contacts-to-dymo-address.sln
```

To run it against the sample input (this writes `dymo.abx` to `examples/`):

```
cd examples
dotnet run --project ../src/google-contacts-to-dymo-address
```

To create a standalone Windows program that doesn't need .NET installed:

```
dotnet publish src/google-contacts-to-dymo-address -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

The CSV is read with [CsvHelper](https://joshclose.github.io/CsvHelper/).

See `examples/` for a sample input and the output it produces.

## Builds and releases

GitHub Actions builds every push and pull request on Windows and checks the output against `examples/`. The standalone program can be downloaded from the *Artifacts* section of each run.

To publish a release, push a version tag:

```
git tag v1.1.0
git push origin v1.1.0
```

The tag sets the program's version, and a zip of the program is attached to the release. Tags with a suffix, such as `v1.1.0-beta.1`, are published as pre-releases.

## Step-by-step guide

* View your contacts at https://contacts.google.com
* Add your contacts to a group, for example *Newsletter*
* Choose *More* > *Export*
   ![More - Export](https://cdn.laundon.org/dymo1.png)
* Select the Group you wish to export
   ![Select The Group](https://cdn.laundon.org/dymo2.png)
* Select Google CSV format, and choose *Export*
* `google.csv` will be downloaded. Place this in the same folder as `google-contacts-to-dymo-address`, ensuring the file is called `google.csv`.
* Run `google-contacts-to-dymo-address`
   ![Run google-contacts-to-dymo-address](https://cdn.laundon.org/dymo3.png)
* Open Dymo Label, and choose *Address Book* > *Import*
   ![Address Book - Import](https://cdn.laundon.org/dymo4.png)
* Select the `dymo.abx` that has been generated
   ![Address Book Successfully Imported](https://cdn.laundon.org/dymo5.png)
* Print your labels
